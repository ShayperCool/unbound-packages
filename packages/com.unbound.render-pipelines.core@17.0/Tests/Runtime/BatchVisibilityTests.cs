using System;
using System.Collections;
using NUnit.Framework;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using UnityEngine.TestTools;

namespace UnityEngine.Rendering.Tests
{
    public sealed class BatchVisibilityTests
    {
        sealed class Asset : RenderPipelineAsset<Pipeline>, IGPUResidentRenderPipeline
        {
            public GPUResidentDrawerMode gpuResidentDrawerMode { get; set; }
            public GPUResidentDrawerSettings gpuResidentDrawerSettings =>
                new GPUResidentDrawerSettings { mode = gpuResidentDrawerMode, allowInEditMode = true };
            public Camera camera;
            protected override RenderPipeline CreatePipeline() => new Pipeline(this);
        }

        sealed class Pipeline : RenderPipeline
        {
            readonly Asset asset;
            public Pipeline(Asset asset) => this.asset = asset;
            protected override void Render(ScriptableRenderContext context, Camera[] cameras)
            {
                foreach (var camera in cameras)
                {
                    if (camera != asset.camera || !camera.TryGetCullingParameters(out var parameters)) continue;
                    BeginCameraRendering(context, camera);
                    var result = context.Cull(ref parameters);
                    context.SetupCameraProperties(camera);
                    var cmd = CommandBufferPool.Get("Batch visibility");
                    try
                    {
                        cmd.SetRenderTarget(camera.targetTexture);
                        cmd.ClearRenderTarget(true, true, Color.black);
                        context.ExecuteCommandBuffer(cmd);
                    }
                    finally { CommandBufferPool.Release(cmd); }
                    var draw = new DrawingSettings(new ShaderTagId("SRPDefaultUnlit"), new SortingSettings(camera));
                    var filter = new FilteringSettings(RenderQueueRange.all);
                    context.DrawRenderers(result, ref draw, ref filter);
                    context.Submit();
                    EndCameraRendering(context, camera);
                }
            }
        }

        BatchID batch;
        BatchMeshID meshID;
        BatchMaterialID materialID;
        int first, second;
        bool flip;

        // BatchRendererGroup owns and releases the output after submission.
        static unsafe T* Allocate<T>(int n) where T : unmanaged =>
            (T*)UnsafeUtility.Malloc(sizeof(T) * n, UnsafeUtility.AlignOf<T>(), Allocator.TempJob);

        unsafe JobHandle Cull(BatchRendererGroup owner, BatchCullingContext context, BatchCullingOutput output, IntPtr user)
        {
            var commands = new BatchCullingOutputDrawCommands
            {
                drawCommands = Allocate<BatchDrawCommand>(1), drawCommandCount = 1,
                drawRanges = Allocate<BatchDrawRange>(1), drawRangeCount = 1,
                visibleInstances = Allocate<int>(2), visibleInstanceCount = 2
            };
            // The high byte is signed crossfade data. It must never
            // contribute to the raw buffer address.
            commands.visibleInstances[0] = first | (flip ? 64 << 24 : 0);
            commands.visibleInstances[1] = second | (flip ? -64 << 24 : 0);
            commands.drawCommands[0] = new BatchDrawCommand
            {
                batchID = batch, meshID = meshID, materialID = materialID,
                splitVisibilityMask = 0xff, visibleCount = 2,
                flags = flip ? BatchDrawCommandFlags.FlipWinding | BatchDrawCommandFlags.LODCrossFade
                             : BatchDrawCommandFlags.None
            };
            commands.drawRanges[0] = new BatchDrawRange
            {
                drawCommandsCount = 1,
                filterSettings = new BatchFilterSettings
                {
                    renderingLayerMask = 0x2345,
                    motionMode = flip ? MotionVectorGenerationMode.ForceNoMotion : MotionVectorGenerationMode.Camera
                }
            };
            output.drawCommands[0] = commands;
            return default;
        }

        [UnityTest]
        public IEnumerator StaticSceneTransfersOwnershipAndReleasesOnChange() => CheckOwnership(Change.Move);

        [UnityTest]
        public IEnumerator StaticSceneStopsDrawingDisabledRenderers() => CheckOwnership(Change.Disable);

        [UnityTest]
        public IEnumerator StaticSceneReleasesOnLayerChange() => CheckOwnership(Change.Layer);

        [UnityTest]
        public IEnumerator StaticSceneShutsDownWhileResident() => CheckOwnership(Change.Shutdown);

        [UnityTest]
        public IEnumerator StaticSceneObservesCameraMaskWhileResident() => CheckOwnership(Change.CameraMask);

        [UnityTest]
        public IEnumerator StaticSceneAppliesChangesBeforeAReflectionView() => CheckOwnership(Change.Reflection);

        [UnityTest]
        public IEnumerator StaticSceneRespectsRecursiveExclusionAboveLocalOnlyParent() => CheckOwnership(Change.Excluded);

        enum Change { Move, Disable, Layer, Shutdown, CameraMask, Reflection, Excluded }

        static IEnumerator CheckOwnership(Change change)
        {
            var previous = GraphicsSettings.defaultRenderPipeline;
            var target = RenderTexture.active;
            var asset = ScriptableObject.CreateInstance<Asset>();
            var go = new GameObject("Static visibility camera");
            var surface = new GameObject("Opaque surface");
            var root = new GameObject("Surface hierarchy");
            if (change == Change.Excluded)
            {
                var parent = new GameObject("Local exclusion");
                parent.transform.SetParent(root.transform);
                surface.transform.SetParent(parent.transform);
                root.AddComponent<DisallowGPUDrivenRendering>().m_applyToChildrenRecursively = true;
                parent.AddComponent<DisallowGPUDrivenRendering>().m_applyToChildrenRecursively = false;
            }
            var camera = asset.camera = go.AddComponent<Camera>();
            camera.enabled = false;
            camera.transform.position = new Vector3(0, 0, -5);
            var rt = new RenderTexture(64, 32, 24, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            var material = new Material(Shader.Find("Hidden/CoreSRP/Tests/BatchVisibility"));
            var mesh = new Mesh();
            var readback = new Texture2D(64, 32, TextureFormat.RGBAFloat, false, true);
            try
            {
                rt.Create();
                camera.targetTexture = rt;
                mesh.vertices = new[] { new Vector3(-1, -1, 0), new Vector3(3, -1, 0), new Vector3(-1, 3, 0) };
                mesh.triangles = new[] { 0, 1, 2 };
                surface.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = surface.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                material.SetFloat("_SceneDraw", 1);
                surface.transform.position = Vector3.right * .375f;
                surface.isStatic = true;
                asset.gpuResidentDrawerMode = GPUResidentDrawerMode.InstancedDrawing;
                GraphicsSettings.defaultRenderPipeline = asset;
                yield return null;
                GPUResidentDrawer.ReinitializeIfNeeded();

                bool raw = BatchRendererGroup.BufferTarget == BatchBufferTarget.RawBuffer;
                camera.cullingMask = 1;
                for (int step = 0; step < 4; ++step)
                {
                    if (step == 2)
                    {
                        switch (change)
                        {
                            case Change.Reflection:
                                camera.cameraType = CameraType.Reflection;
                                surface.transform.position = Vector3.up;
                                break;
                            case Change.Move: surface.transform.position = Vector3.left; break;
                            case Change.Disable: renderer.enabled = false; break;
                            case Change.Layer: surface.layer = 8; break;
                            case Change.CameraMask: camera.cullingMask = 1 << 8; break;
                            case Change.Shutdown:
                                asset.gpuResidentDrawerMode = GPUResidentDrawerMode.Disabled;
                                GPUResidentDrawer.ReinitializeIfNeeded();
                                break;
                        }
                    }
                    if (step == 3)
                    {
                        renderer.enabled = true;
                        surface.layer = 0;
                        camera.cullingMask = 1;
                    }
                    camera.Render();
                    yield return null;
                    RenderTexture.active = rt;
                    readback.ReadPixels(new Rect(0, 0, 64, 32), 0, 0);
                    readback.Apply();
                    RenderTexture.active = target;
                    bool hidden = step == 2 && (change == Change.Disable || change == Change.Layer || change == Change.CameraMask);
                    bool resident = raw && change != Change.Excluded && (step < 2 || change == Change.CameraMask);
                    Color expected = hidden ? Color.black : resident ? new Color(.375f, 1, 0) : Color.blue;
                    ReadbackChecks.CheckTiles(readback.GetPixels(), _ => expected, $"Ownership {change} {step}");
                }
            }
            finally
            {
                GraphicsSettings.defaultRenderPipeline = previous;
                GPUResidentDrawer.ReinitializeIfNeeded();
                RenderTexture.active = target;
                camera.targetTexture = null;
                UnityEngine.Object.DestroyImmediate(go);
                UnityEngine.Object.DestroyImmediate(surface);
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(material);
                UnityEngine.Object.DestroyImmediate(mesh);
                UnityEngine.Object.DestroyImmediate(asset);
                UnityEngine.Object.DestroyImmediate(readback);
            }
        }

        [UnityTest]
        public IEnumerator NativeBatchKeepsDrawSlotsSeparateFromSourceIndices()
        {
            var previous = GraphicsSettings.defaultRenderPipeline;
            var target = RenderTexture.active;
            var asset = ScriptableObject.CreateInstance<Asset>();
            var go = new GameObject("Visibility camera");
            var camera = asset.camera = go.AddComponent<Camera>();
            camera.enabled = false;
            var rt = new RenderTexture(64, 32, 24, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            var material = new Material(Shader.Find("Hidden/CoreSRP/Tests/BatchVisibility"));
            var mesh = new Mesh();
            var readback = new Texture2D(64, 32, TextureFormat.RGBAFloat, false, true);
            bool window = BatchRendererGroup.BufferTarget == BatchBufferTarget.ConstantBuffer;
            using var data = window ? new GraphicsBuffer(GraphicsBuffer.Target.Constant, 8, 16)
                                    : new GraphicsBuffer(GraphicsBuffer.Target.Raw, 32, 4);
            try
            {
                using var group = new BatchRendererGroup(Cull, IntPtr.Zero);
                material.SetVector("unity_DOTS_SpecCube0_HDR", new Vector4(2, 3, 4, 5));
                material.SetVector("unity_DOTS_SpecCube1_HDR", new Vector4(6, 7, 8, 9));
                // A material property must not become a missing instance probe.
                material.SetVector("unity_DOTS_ProbesOcclusion", new Vector4(.125f, .25f, .375f, .5f));
                rt.Create();
                camera.targetTexture = rt;
                mesh.vertices = new[] { new Vector3(-1, -1, 0), new Vector3(3, -1, 0), new Vector3(-1, 3, 0) };
                mesh.triangles = new[] { 0, 1, 2 };
                group.SetGlobalBounds(new Bounds(Vector3.zero, Vector3.one * 100));
                meshID = group.RegisterMesh(mesh);
                materialID = group.RegisterMaterial(material);
                var values = new float[32];
                values[16] = .125f;
                values[17] = .375f;
                values[18] = .625f;
                data.SetData(values);
                var metadata = new NativeArray<MetadataValue>(1, Allocator.Temp);
                try
                {
                    metadata[0] = new MetadataValue { NameID = Shader.PropertyToID("_Tint"), Value = 0x80000040u };
                    batch = group.AddBatch(metadata, data.bufferHandle, 0, window ? 128u : 0u);
                }
                finally { metadata.Dispose(); }
                GraphicsSettings.defaultRenderPipeline = asset;
                yield return null;
                foreach (var pair in new[] { (1, 2), (2, 0), (0, 1) })
                {
                    (first, second) = pair;
                    flip = first == 2;
                    camera.Render();
                    yield return null;
                    RenderTexture.active = rt;
                    readback.ReadPixels(new Rect(0, 0, 64, 32), 0, 0);
                    readback.Apply();
                    RenderTexture.active = target;
                    ReadbackChecks.CheckTiles(readback.GetPixels(), x =>
                    {
                        int slot = x / 32;
                        float expected = values[16 + (slot == 0 ? first : second)];
                        return (x % 32) switch
                        {
                            0 => new Color(expected, slot, slot),
                            8 => new Color(0x2345, flip ? -1 : 1, flip ? (slot == 0 ? 64f : -64f) / 127f : 0),
                            16 => new Color(flip ? 0 : 1, -.001f, flip ? 1 : 0),
                            _ => new Color(2, 7, 0)
                        };
                    }, $"Batch ({first}, {second})");
                }
            }
            finally
            {
                GraphicsSettings.defaultRenderPipeline = previous;
                RenderTexture.active = target;
                camera.targetTexture = null;
                UnityEngine.Object.DestroyImmediate(go);
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(material);
                UnityEngine.Object.DestroyImmediate(mesh);
                UnityEngine.Object.DestroyImmediate(asset);
                UnityEngine.Object.DestroyImmediate(readback);
            }
        }
    }
}
