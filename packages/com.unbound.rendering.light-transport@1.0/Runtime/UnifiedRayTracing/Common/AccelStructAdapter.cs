using System;
using System.Collections.Generic;

namespace UnityEngine.Rendering.UnifiedRayTracing
{
    public sealed class AccelStructAdapter : IDisposable
    {
        private static readonly int s_InstanceListId = Shader.PropertyToID("g_AccelStructInstanceList");
        private static readonly int s_GlobalVertexBufferId = Shader.PropertyToID("g_globalVertexBuffer");
        private static readonly int s_GlobalIndexBufferId = Shader.PropertyToID("g_globalIndexBuffer");
        private static readonly int s_MeshListId = Shader.PropertyToID("g_MeshList");
        private static readonly int s_GlobalVertexBufferStrideId = Shader.PropertyToID("g_globalVertexBufferStride");

        private readonly IRayTracingAccelStruct m_AccelStruct;
        private readonly GeometryPool m_GeometryPool;
        private readonly AccelStructInstances m_Instances;
        private bool m_Disposed;

        public GeometryPool GeometryPool => m_GeometryPool;

        public AccelStructAdapter(IRayTracingAccelStruct accelStruct, GeometryPool geometryPool)
        {
            m_AccelStruct = accelStruct ?? throw new ArgumentNullException(nameof(accelStruct));
            m_GeometryPool = geometryPool ?? throw new ArgumentNullException(nameof(geometryPool));
            m_Instances = new AccelStructInstances(m_GeometryPool);
        }

        public AccelStructAdapter(IRayTracingAccelStruct accelStruct, RayTracingResources resources)
        {
            if (accelStruct == null) throw new ArgumentNullException(nameof(accelStruct));
            if (resources == null) throw new ArgumentNullException(nameof(resources));

            m_AccelStruct = accelStruct;
            m_GeometryPool = new GeometryPool(
                GeometryPoolDesc.NewDefault(),
                resources.geometryPoolKernels,
                resources.copyBuffer);
            m_Instances = new AccelStructInstances(m_GeometryPool);
        }

        public IRayTracingAccelStruct GetAccelerationStructure()
        {
            return m_AccelStruct;
        }

        public void AddInstance(
            int objectHandle,
            Component meshRendererOrTerrain,
            Span<uint> perSubMeshMask,
            Span<uint> perSubMeshMaterialIDs,
            uint renderingLayerMask)
        {
            if (meshRendererOrTerrain == null)
                return;

            if (meshRendererOrTerrain is MeshRenderer meshRenderer)
            {
                var meshFilter = meshRenderer.GetComponent<MeshFilter>();
                if (meshFilter == null || meshFilter.sharedMesh == null)
                    return;

                AddInstance(
                    objectHandle,
                    meshFilter.sharedMesh,
                    meshRenderer.localToWorldMatrix,
                    perSubMeshMask,
                    perSubMeshMaterialIDs,
                    renderingLayerMask);
                return;
            }

            if (meshRendererOrTerrain is Terrain terrain)
            {
                AddTerrainInstance(objectHandle, terrain, perSubMeshMask, perSubMeshMaterialIDs, renderingLayerMask);
            }
        }

        public void AddInstance(
            int objectHandle,
            Mesh mesh,
            Matrix4x4 localToWorldMatrix,
            Span<uint> perSubMeshMask,
            Span<uint> perSubMeshMaterialIDs,
            uint renderingLayerMask)
        {
            if (mesh == null || mesh.subMeshCount <= 0)
                return;

            m_Instances.RemoveObject(objectHandle, m_AccelStruct);

            if (!m_GeometryPool.Register(mesh, out GeometryPoolHandle geoHandle))
                return;

            int subMeshCount = mesh.subMeshCount;
            var accelHandles = new int[subMeshCount];
            var gpuSlots = new BlockAllocator.Allocation[subMeshCount];
            var geoHandles = new[] { geoHandle };

            Matrix4x4 transposedL2W = localToWorldMatrix.transpose;
            Matrix4x4 normalsMat = BackendHelpers.ComputeNormalMatrixForHlsl(in localToWorldMatrix);

            for (int s = 0; s < subMeshCount; s++)
            {
                uint mask = perSubMeshMask.Length > 0
                    ? perSubMeshMask[s < perSubMeshMask.Length ? s : perSubMeshMask.Length - 1]
                    : 0xFFFFFFFFu;
                uint matId = perSubMeshMaterialIDs.Length > 0
                    ? perSubMeshMaterialIDs[s < perSubMeshMaterialIDs.Length ? s : perSubMeshMaterialIDs.Length - 1]
                    : 0u;
                uint geomIndex = m_GeometryPool.GetSubMeshGeometryIndex(geoHandle, s);

                var instData = new InstanceData
                {
                    localToWorld = transposedL2W,
                    previousLocalToWorld = transposedL2W,
                    localToWorldNormals = normalsMat,
                    renderingLayerMask = renderingLayerMask,
                    instanceMask = mask,
                    userMaterialID = matId,
                    geometryIndex = geomIndex
                };

                BlockAllocator.Allocation slot = m_Instances.AllocateInstanceSlot(in instData);
                gpuSlots[s] = slot;

                var desc = new MeshInstanceDesc(mesh, s)
                {
                    localToWorldMatrix = localToWorldMatrix,
                    mask = mask,
                    instanceID = (uint)slot.block.offset
                };
                accelHandles[s] = m_AccelStruct.AddInstance(desc);
            }

            m_Instances.AddObject(objectHandle, accelHandles, gpuSlots, geoHandles, null, m_AccelStruct);
        }

        private void AddTerrainInstance(
            int objectHandle,
            Terrain terrain,
            Span<uint> perSubMeshMask,
            Span<uint> perSubMeshMaterialIDs,
            uint renderingLayerMask)
        {
            TerrainData td = terrain.terrainData;
            if (td == null)
                return;

            m_Instances.RemoveObject(objectHandle, m_AccelStruct);

            Mesh terrainMesh = TerrainToMesh.Convert(terrain);
            if (terrainMesh == null)
                return;

            var accelHandlesList = new List<int>(8);
            var gpuSlotsList = new List<BlockAllocator.Allocation>(8);
            var geoHandlesList = new List<GeometryPoolHandle>(8);
            var ownedMeshes = new[] { terrainMesh };

            Vector3 terrainPos = terrain.GetPosition();
            Matrix4x4 terrainMatrix = Matrix4x4.Translate(terrainPos);

            uint terrainMask = perSubMeshMask.Length > 0 ? perSubMeshMask[0] : 0xFFFFFFFFu;
            uint terrainMatId = perSubMeshMaterialIDs.Length > 0 ? perSubMeshMaterialIDs[0] : 0u;

            if (m_GeometryPool.Register(terrainMesh, out GeometryPoolHandle terrainGeoHandle))
            {
                geoHandlesList.Add(terrainGeoHandle);
                Matrix4x4 transposed = terrainMatrix.transpose;
                Matrix4x4 normalsMat = BackendHelpers.ComputeNormalMatrixForHlsl(in terrainMatrix);

                var instData = new InstanceData
                {
                    localToWorld = transposed,
                    previousLocalToWorld = transposed,
                    localToWorldNormals = normalsMat,
                    renderingLayerMask = renderingLayerMask,
                    instanceMask = terrainMask,
                    userMaterialID = terrainMatId,
                    geometryIndex = m_GeometryPool.GetSubMeshGeometryIndex(terrainGeoHandle, 0)
                };

                BlockAllocator.Allocation slot = m_Instances.AllocateInstanceSlot(in instData);
                gpuSlotsList.Add(slot);

                var desc = new MeshInstanceDesc(terrainMesh, 0)
                {
                    localToWorldMatrix = terrainMatrix,
                    mask = terrainMask,
                    instanceID = (uint)slot.block.offset
                };
                accelHandlesList.Add(m_AccelStruct.AddInstance(desc));
            }

            // Process terrain tree instances, cleanly skipping tree prototypes without a MeshFilter (UUM-59879).
            TreePrototype[] prototypes = td.treePrototypes;
            TreeInstance[] trees = td.treeInstances;
            if (prototypes != null && prototypes.Length > 0 && trees != null && trees.Length > 0)
            {
                Vector3 tdSize = td.size;
                for (int t = 0; t < trees.Length; t++)
                {
                    TreeInstance tree = trees[t];
                    if (tree.prototypeIndex < 0 || tree.prototypeIndex >= prototypes.Length)
                        continue;

                    GameObject prefab = prototypes[tree.prototypeIndex].prefab;
                    if (prefab == null)
                        continue;

                    Mesh treeMesh = ResolveTreePrefabMesh(prefab);
                    if (treeMesh == null || treeMesh.subMeshCount <= 0)
                        continue;

                    if (!m_GeometryPool.Register(treeMesh, out GeometryPoolHandle treeGeoHandle))
                        continue;

                    geoHandlesList.Add(treeGeoHandle);

                    Vector3 worldPos = terrainPos + Vector3.Scale(tree.position, tdSize);
                    Quaternion rot = Quaternion.AngleAxis(tree.rotation * Mathf.Rad2Deg, Vector3.up);
                    Vector3 scale = new Vector3(tree.widthScale, tree.heightScale, tree.widthScale);
                    Matrix4x4 treeMatrix = Matrix4x4.TRS(worldPos, rot, scale);
                    Matrix4x4 transposedTree = treeMatrix.transpose;
                    Matrix4x4 treeNormals = BackendHelpers.ComputeNormalMatrixForHlsl(in treeMatrix);

                    int subCount = treeMesh.subMeshCount;
                    for (int s = 0; s < subCount; s++)
                    {
                        var treeInstData = new InstanceData
                        {
                            localToWorld = transposedTree,
                            previousLocalToWorld = transposedTree,
                            localToWorldNormals = treeNormals,
                            renderingLayerMask = renderingLayerMask,
                            instanceMask = terrainMask,
                            userMaterialID = terrainMatId,
                            geometryIndex = m_GeometryPool.GetSubMeshGeometryIndex(treeGeoHandle, s)
                        };

                        BlockAllocator.Allocation slot = m_Instances.AllocateInstanceSlot(in treeInstData);
                        gpuSlotsList.Add(slot);

                        var desc = new MeshInstanceDesc(treeMesh, s)
                        {
                            localToWorldMatrix = treeMatrix,
                            mask = terrainMask,
                            instanceID = (uint)slot.block.offset
                        };
                        accelHandlesList.Add(m_AccelStruct.AddInstance(desc));
                    }
                }
            }

            m_Instances.AddObject(
                objectHandle,
                accelHandlesList.ToArray(),
                gpuSlotsList.ToArray(),
                geoHandlesList.ToArray(),
                ownedMeshes,
                m_AccelStruct);
        }

        private static Mesh ResolveTreePrefabMesh(GameObject prefab)
        {
            var lodGroup = prefab.GetComponent<LODGroup>();
            if (lodGroup != null)
            {
                LOD[] lods = lodGroup.GetLODs();
                if (lods != null && lods.Length > 0 && lods[0].renderers != null)
                {
                    Renderer[] renderers = lods[0].renderers;
                    for (int i = 0; i < renderers.Length; i++)
                    {
                        if (renderers[i] == null)
                            continue;
                        var mfLod = renderers[i].GetComponent<MeshFilter>();
                        if (mfLod != null && mfLod.sharedMesh != null)
                            return mfLod.sharedMesh;
                    }
                }
            }

            var mf = prefab.GetComponent<MeshFilter>();
            return mf != null ? mf.sharedMesh : null;
        }

        public bool GetInstanceIDs(int rendererID, out int[] instanceIDs)
        {
            return m_Instances.GetInstanceIDs(rendererID, out instanceIDs);
        }

        public void RemoveInstance(int objectHandle)
        {
            m_Instances.RemoveObject(objectHandle, m_AccelStruct);
        }

        public void UpdateInstanceTransform(int objectHandle, Matrix4x4 localToWorldMatrix)
        {
            m_Instances.UpdateTransform(objectHandle, localToWorldMatrix, m_AccelStruct);
        }

        public void UpdateInstanceMask(int objectHandle, uint mask)
        {
            m_Instances.UpdateMask(objectHandle, mask, m_AccelStruct);
        }

        public void UpdateInstanceMask(int objectHandle, Span<uint> perSubMeshMask)
        {
            m_Instances.UpdateMask(objectHandle, perSubMeshMask, m_AccelStruct);
        }

        public void UpdateInstanceMaterialIDs(int objectHandle, Span<uint> perSubMeshMaterialIDs)
        {
            m_Instances.UpdateMaterialIDs(objectHandle, perSubMeshMaterialIDs);
        }

        public void NextFrame()
        {
            m_Instances.NextFrame();
        }

        public void Build(CommandBuffer cmd, ref GraphicsBuffer scratchBuffer)
        {
            m_GeometryPool.SendGpuCommands();
            m_Instances.SyncToGpu(cmd);
            RayTracingHelper.ResizeScratchBufferForBuild(m_AccelStruct, ref scratchBuffer);
            m_AccelStruct.Build(cmd, scratchBuffer);
        }

        public void Bind(CommandBuffer cmd, string propertyName, IRayTracingShader shader)
        {
            if (cmd == null || shader == null)
                return;

            shader.SetAccelerationStructure(cmd, propertyName, m_AccelStruct);
            shader.SetBufferParam(cmd, s_InstanceListId, m_Instances.InstanceListBuffer);
            shader.SetBufferParam(cmd, s_GlobalVertexBufferId, m_GeometryPool.globalVertexBuffer);
            shader.SetBufferParam(cmd, s_GlobalIndexBufferId, m_GeometryPool.globalIndexBuffer);
            shader.SetBufferParam(cmd, s_MeshListId, m_GeometryPool.globalMeshChunkTableEntryBuffer);
            shader.SetIntParam(cmd, s_GlobalVertexBufferStrideId, m_GeometryPool.globalVertexBufferStrideInBytes);
        }

        public void Dispose()
        {
            if (m_Disposed)
                return;
            m_Disposed = true;

            m_Instances.Dispose();
            m_AccelStruct.Dispose();
            m_GeometryPool.Dispose();
        }
    }
}
