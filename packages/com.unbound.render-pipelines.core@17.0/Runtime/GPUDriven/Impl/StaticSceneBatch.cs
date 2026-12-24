using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using UnityEngine.SceneManagement;

namespace UnityEngine.Rendering
{
    public partial class GPUResidentDrawer
    {
        static StaticSceneBatch s_Scene;
        static bool s_SceneDirty;

        static void TrackScene(bool enabled)
        {
            RenderPipelineManager.beginCameraRendering -= PrepareScene;
            SceneManager.sceneLoaded -= Loaded;
            SceneManager.sceneUnloaded -= Unloaded;
            Application.quitting -= StopTracking;
            RenderPipelineManager.activeRenderPipelineTypeChanged -= StopTracking;
            s_Scene?.Dispose();
            s_Scene = null;
            s_SceneDirty = enabled;
            if (!enabled) return;
            RenderPipelineManager.beginCameraRendering += PrepareScene;
            SceneManager.sceneLoaded += Loaded;
            SceneManager.sceneUnloaded += Unloaded;
            Application.quitting += StopTracking;
            RenderPipelineManager.activeRenderPipelineTypeChanged += StopTracking;
        }

        static void Loaded(Scene scene, LoadSceneMode mode) => s_SceneDirty = true;
        static void Unloaded(Scene scene) => s_SceneDirty = true;
        static void StopTracking()
        {
            TrackScene(false);
            s_Enabled = false;
            s_PipelineId = 0;
        }

        static void PrepareScene(ScriptableRenderContext context, Camera camera)
        {
            if (!s_Enabled || !Application.isPlaying) return;
            // A reflection or preview view can run before the next game
            // camera. Relinquish stale ownership ahead of any view.
            if (s_SceneDirty && camera.cameraType != CameraType.Game)
            {
                s_Scene?.Dispose();
                s_Scene = null;
                return;
            }
            if (s_SceneDirty)
            {
                s_Scene?.Dispose();
                s_Scene = null;
                s_SceneDirty = false;
                s_Scene = StaticSceneBatch.Create();
            }
            else if (s_Scene != null)
            {
                s_Scene.ApplyChanges();
                // Dispose only after the native dispatcher has returned.
                if (s_Scene.Count == 0)
                {
                    s_Scene.Dispose();
                    s_Scene = null;
                }
            }
        }
    }

    // Immutable, non-lightmapped, single-submesh draws only. Native rendering
    // retains ownership of dynamic meshes, LOD selection and per-renderer state.
    // A changed draw is handed back to the ordinary renderer before culling.
    internal sealed class StaticSceneBatch : IDisposable
    {
        const int ZeroWords = 16;
        const int MatrixWords = 12;
        const int VisibilityCapacity = 4096;
        static readonly int[] MatrixProperties =
        {
            Shader.PropertyToID("unity_ObjectToWorld"), Shader.PropertyToID("unity_WorldToObject"),
            Shader.PropertyToID("unity_MatrixPreviousM"), Shader.PropertyToID("unity_MatrixPreviousMI")
        };

        readonly GPUDrivenProcessor processor = new GPUDrivenProcessor();
        readonly Dictionary<int, List<int>> dependencies = new Dictionary<int, List<int>>();
        readonly Action<TypeDispatchData> changed;
        readonly Action<TransformDispatchData> moved;
        ObjectDispatcher dispatcher;
        BatchRendererGroup group;
        GraphicsBuffer storage;
        BatchDrawCommand[] commands;
        BatchDrawRange[] ranges;
        int[][] owners;
        int[] indices;
        int[] candidates;
        Dictionary<int, MeshRenderer> renderers;
        internal int Count { get; private set; }

        StaticSceneBatch()
        {
            changed = Changes;
            moved = Moves;
        }

        internal static StaticSceneBatch Create()
        {
            if (BatchRendererGroup.BufferTarget != BatchBufferTarget.RawBuffer) return null;
            var objects = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            var eligible = new Dictionary<int, MeshRenderer>();
            foreach (var renderer in objects)
            {
                if (!renderer.gameObject.isStatic || !renderer.enabled || renderer.forceRenderingOff ||
                    renderer.isPartOfStaticBatch || renderer.HasPropertyBlock() || renderer.lightmapIndex >= 0 ||
                    renderer.GetComponent<DisallowGPUDrivenRendering>()) continue;
                var material = renderer.sharedMaterial;
                if (!material || material.renderQueue > (int)RenderQueue.GeometryLast) continue;
                bool excluded = false;
                for (var parent = renderer.transform.parent; parent; parent = parent.parent)
                {
                    var exclusion = parent.GetComponent<DisallowGPUDrivenRendering>();
                    if (exclusion && exclusion.m_applyToChildrenRecursively)
                    {
                        excluded = true;
                        break;
                    }
                }
                if (excluded) continue;
                eligible.Add(renderer.GetInstanceID(), renderer);
            }
            if (eligible.Count == 0) return null;

            var batch = new StaticSceneBatch { renderers = eligible, candidates = new int[eligible.Count] };
            try
            {
                eligible.Keys.CopyTo(batch.candidates, 0);
                batch.processor.EnableGPUDrivenRenderingAndDispatchRendererData(batch.candidates, batch.Register);
                batch.renderers = null;
                if (batch.Count == 0)
                {
                    batch.Dispose();
                    return null;
                }
                batch.dispatcher = new ObjectDispatcher();
                batch.dispatcher.EnableTypeTracking<MeshRenderer>();
                batch.dispatcher.EnableTypeTracking<MeshFilter>();
                batch.dispatcher.EnableTypeTracking<Mesh>();
                batch.dispatcher.EnableTypeTracking<Material>();
                batch.dispatcher.EnableTransformTracking<MeshRenderer>(ObjectDispatcher.TransformTrackingType.GlobalTRS);
                // Enabling tracking reports the current objects. Their state
                // is already represented in the snapshot just registered.
                batch.Drain(_ => { }, _ => { });
                batch.candidates = null;
                return batch;
            }
            catch
            {
                batch.Dispose();
                throw;
            }
        }

        void Register(in GPUDrivenRendererGroupData data, IList<Mesh> meshes, IList<Material> materials)
        {
            var rejected = new List<int>();
            var buckets = new Dictionary<(int mesh, int material, bool mirrored, int layer, uint mask,
                ShadowCastingMode shadows, bool receive, MotionVectorGenerationMode motion), List<int>>();
            var bounds = new Bounds();
            for (int i = 0; i < data.rendererGroupID.Length; ++i)
            {
                int id = data.rendererGroupID[i];
                var renderer = renderers[id];
                var mesh = meshes[data.meshIndex[i]];
                float det = data.localToWorldMatrix[i].determinant;
                if (data.lodGroupID[i] != 0 || data.lightmapIndex[i] != ushort.MaxValue ||
                    data.materialsCount[i] != 1 || data.subMeshStartIndex[i] != 0 || mesh.subMeshCount != 1 ||
                    !float.IsFinite(det) || det == 0 || !renderer.GetComponent<MeshFilter>())
                {
                    rejected.Add(id);
                    continue;
                }
                var key = ((int)data.meshIndex[i], (int)data.materialIndex[data.materialsOffset[i]], det < 0,
                    renderer.gameObject.layer, renderer.renderingLayerMask, renderer.shadowCastingMode,
                    renderer.receiveShadows, renderer.motionVectorGenerationMode);
                if (!buckets.TryGetValue(key, out var list)) buckets.Add(key, list = new List<int>());
                list.Add(i);
                if (Count++ == 0) bounds = renderer.bounds;
                else bounds.Encapsulate(renderer.bounds);
            }
            if (rejected.Count > 0) processor.DisableGPUDrivenRendering(rejected.ToArray());
            if (Count == 0) return;

            group = new BatchRendererGroup(Cull, IntPtr.Zero);
            group.SetGlobalBounds(bounds);
            var words = new float[checked(ZeroWords + 2 * MatrixWords * Count)];
            storage = new GraphicsBuffer(GraphicsBuffer.Target.Raw, words.Length, sizeof(float));
            var metadata = new NativeArray<MetadataValue>(4, Allocator.Temp);
            BatchID batch;
            try
            {
                // A static draw shares the same current and previous transforms.
                for (int i = 0; i < MatrixProperties.Length; i++)
                    metadata[i] = new MetadataValue
                    {
                        NameID = MatrixProperties[i],
                        Value = 0x80000000u | (uint)((ZeroWords + (i & 1) * MatrixWords * Count) * sizeof(float))
                    };
                batch = group.AddBatch(metadata, storage.bufferHandle);
            }
            finally { metadata.Dispose(); }

            int draws = 0;
            foreach (var bucket in buckets.Values)
                draws += (bucket.Count + VisibilityCapacity - 1) / VisibilityCapacity;
            commands = new BatchDrawCommand[draws];
            ranges = new BatchDrawRange[draws];
            indices = new int[Count];
            owners = new int[draws][];
            int slot = 0, draw = 0;
            foreach (var pair in buckets)
            {
                var key = pair.Key;
                var mesh = meshes[key.mesh];
                var material = materials[key.material];
                var meshID = group.RegisterMesh(mesh);
                var materialID = group.RegisterMaterial(material);
                for (int first = 0; first < pair.Value.Count; first += VisibilityCapacity)
                {
                    int count = Math.Min(VisibilityCapacity, pair.Value.Count - first);
                    commands[draw] = new BatchDrawCommand
                    {
                        batchID = batch, meshID = meshID, materialID = materialID,
                        visibleOffset = (uint)slot, visibleCount = (uint)count, splitVisibilityMask = 0xff,
                        flags = key.mirrored ? BatchDrawCommandFlags.FlipWinding : BatchDrawCommandFlags.None
                    };
                    ranges[draw] = new BatchDrawRange
                    {
                        drawCommandsBegin = (uint)draw, drawCommandsCount = 1,
                        filterSettings = new BatchFilterSettings
                        {
                            layer = (byte)key.layer, renderingLayerMask = key.mask, shadowCastingMode = key.shadows,
                            receiveShadows = key.receive, motionMode = key.motion
                        }
                    };
                    Watch(mesh.GetInstanceID(), draw);
                    Watch(material.GetInstanceID(), draw);
                    owners[draw] = new int[count];
                    for (int j = 0; j < count; ++j, ++slot)
                    {
                        int source = pair.Value[first + j];
                        int id = data.rendererGroupID[source];
                        owners[draw][j] = id;
                        Watch(id, draw);
                        Watch(renderers[id].GetComponent<MeshFilter>().GetInstanceID(), draw);
                        indices[slot] = slot;
                        var model = data.localToWorldMatrix[source];
                        var inverse = model.inverse;
                        for (int k = 0; k < MatrixWords; ++k)
                        {
                            words[ZeroWords + slot * MatrixWords + k] = model[k % 3, k / 3];
                            words[ZeroWords + (Count + slot) * MatrixWords + k] = inverse[k % 3, k / 3];
                        }
                    }
                    ++draw;
                }
            }
            storage.SetData(words);
        }

        void Watch(int id, int draw)
        {
            if (!dependencies.TryGetValue(id, out var list)) dependencies.Add(id, list = new List<int>());
            list.Add(draw);
        }

        internal void ApplyChanges()
        {
            if (Count == 0) return;
            Drain(changed, moved);
        }

        void Drain(Action<TypeDispatchData> changed, Action<TransformDispatchData> moved)
        {
            // Request IDs only. Materializing scripting objects allocates even
            // if the native change list is empty.
            dispatcher.DispatchTypeChangesAndClear<MeshRenderer>(changed, false, true);
            dispatcher.DispatchTypeChangesAndClear<MeshFilter>(changed, false, true);
            dispatcher.DispatchTypeChangesAndClear<Mesh>(changed, false, true);
            dispatcher.DispatchTypeChangesAndClear<Material>(changed, false, true);
            dispatcher.DispatchTransformChangesAndClear<MeshRenderer>(ObjectDispatcher.TransformTrackingType.GlobalTRS, moved);
        }

        void Moves(TransformDispatchData data) => Release(data.transformedID);
        void Changes(TypeDispatchData data)
        {
            Release(data.changedID);
            Release(data.destroyedID);
        }

        void Release(NativeArray<int> ids)
        {
            for (int i = 0; i < ids.Length; ++i)
                if (dependencies.TryGetValue(ids[i], out var draws))
                    foreach (int draw in draws)
                    {
                        if (commands[draw].visibleCount == 0) continue;
                        commands[draw].visibleCount = 0;
                        Count -= owners[draw].Length;
                        processor.DisableGPUDrivenRendering(owners[draw]);
                    }
        }

        // BRG takes ownership of the three TempJob result arrays. Copy the
        // cached draw tables in bulk, with no per-view managed scene walk.
        static unsafe T* Copy<T>(T[] data) where T : unmanaged
        {
            long bytes = (long)data.Length * sizeof(T);
            var output = (T*)UnsafeUtility.Malloc(bytes, UnsafeUtility.AlignOf<T>(), Allocator.TempJob);
            fixed (T* source = data) UnsafeUtility.MemCpy(output, source, bytes);
            return output;
        }

        unsafe JobHandle Cull(BatchRendererGroup owner, BatchCullingContext view, BatchCullingOutput output, IntPtr user)
        {
            if (Count == 0) return default;
            output.drawCommands[0] = new BatchCullingOutputDrawCommands
            {
                drawCommands = Copy(commands), drawCommandCount = commands.Length,
                drawRanges = Copy(ranges), drawRangeCount = ranges.Length,
                visibleInstances = Copy(indices), visibleInstanceCount = indices.Length
            };
            return default;
        }

        public void Dispose()
        {
            dispatcher?.Dispose();
            if (candidates != null) processor.DisableGPUDrivenRendering(candidates);
            else if (owners != null)
                for (int draw = 0; draw < owners.Length; ++draw)
                    if (commands[draw].visibleCount != 0) processor.DisableGPUDrivenRendering(owners[draw]);
            processor.Dispose();
            group?.Dispose();
            storage?.Dispose();
            Count = 0;
        }
    }
}
