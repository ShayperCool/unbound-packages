// Clean-room ProbeReferenceVolume runtime controller for Adaptive Probe Volumes (APV).
// Matches SPEC_V8_3D.md Section 2.1 with 0 B steady-state per-frame GC allocations.
using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.SceneManagement;

namespace UnityEngine.Rendering
{
    public partial class ProbeReferenceVolume
    {
        private static readonly ProbeReferenceVolume s_Instance = new ProbeReferenceVolume();
        public static ProbeReferenceVolume instance => s_Instance;

        public static readonly string k_DebugPanelName = "Probe Volume";

        public Action checksDuringBakeAction;
        public Action<ExtraDataActionInput> retrieveExtraDataAction;

        // Cached shader property IDs (0 B steady-state)
        private static readonly int s_ShaderVariablesProbeVolumesId = Shader.PropertyToID("ShaderVariablesProbeVolumes");
        private static readonly int s_APVResIndexId = Shader.PropertyToID("_APVResIndex");
        private static readonly int s_APVResCellIndicesId = Shader.PropertyToID("_APVResCellIndices");
        private static readonly int s_APVResL0_L1RxId = Shader.PropertyToID("_APVResL0_L1Rx");
        private static readonly int s_APVResL1G_L1RyId = Shader.PropertyToID("_APVResL1G_L1Ry");
        private static readonly int s_APVResL1B_L1RzId = Shader.PropertyToID("_APVResL1B_L1Rz");
        private static readonly int s_APVResValidityId = Shader.PropertyToID("_APVResValidity");
        private static readonly int s_APVResL2_0Id = Shader.PropertyToID("_APVResL2_0");
        private static readonly int s_APVResL2_1Id = Shader.PropertyToID("_APVResL2_1");
        private static readonly int s_APVResL2_2Id = Shader.PropertyToID("_APVResL2_2");
        private static readonly int s_APVResL2_3Id = Shader.PropertyToID("_APVResL2_3");
        private static readonly int s_APVProbeOcclusionId = Shader.PropertyToID("_APVProbeOcclusion");
        private static readonly int s_SkyOcclusionTexL0L1Id = Shader.PropertyToID("_SkyOcclusionTexL0L1");
        private static readonly int s_SkyShadingDirectionIndicesTexId = Shader.PropertyToID("_SkyShadingDirectionIndicesTex");
        private static readonly int s_SkyPrecomputedDirectionsId = Shader.PropertyToID("_SkyPrecomputedDirections");
        private static readonly int s_AntiLeakDataId = Shader.PropertyToID("_AntiLeakData");

        private sealed class LoadedCell
        {
            public int cellIndex;
            public CellDesc desc;
            public List<ProbeBrickPool.BrickChunkAlloc> poolChunks = new List<ProbeBrickPool.BrickChunkAlloc>(2);
            public int firstIndexChunk = -1;
            public int indexChunkCount;
            public int[] entryFirstChunks;
        }

        private bool m_IsInitialized;
        private bool m_SrpEnablesPV = true;
        private bool m_DataLoaded;
        private bool m_HasPendingOperations;
        private bool m_VertexSamplingEnabled;

        private ProbeVolumeTextureMemoryBudget m_MemoryBudget = ProbeVolumeTextureMemoryBudget.MemoryBudgetMedium;
        private ProbeVolumeSHBands m_SHBands = ProbeVolumeSHBands.SphericalHarmonicsL1;
        private ProbeVolumeBakingSet m_CurrentBakingSet;
        private ProbeVolumeBakingSet m_PendingBakingSet;
        private bool m_HasPendingBakingSetChange;
        private string m_LightingScenario = "Default";
        private string m_OtherScenario;
        private float m_ScenarioBlendingFactor;
        private int m_NumberOfCellsLoadedPerFrame = 64;
        private int m_NumberOfCellsBlendedPerFrame = 10000;
        private float m_TurnoverRate = 0.1f;
        private bool m_LoadMaxCellsPerFrame;

        private ProbeBrickPool m_Pool;
        private ProbeBrickIndex m_Index;
        private ProbeGlobalIndirection m_CellIndices;

        private readonly List<ProbeVolumePerSceneData> m_PerSceneDataList = new List<ProbeVolumePerSceneData>(4);
        private readonly Dictionary<int, LoadedCell> m_LoadedCells = new Dictionary<int, LoadedCell>(64);
        private readonly List<int> m_PendingCellLoads = new List<int>(64);
        private readonly HashSet<int> m_PendingCellSet = new HashSet<int>();
        private readonly List<int> m_TempRemoveKeys = new List<int>(16);

        private Vector3Int m_MinLoadedCell = Vector3Int.zero;
        private Vector3Int m_MaxLoadedCell = Vector3Int.zero;
        private ShaderVariablesProbeVolumes m_ShaderVariables;

        private readonly Color[] m_SubdivisionDebugColors = new Color[]
        {
            new Color(1f, 0f, 0f, 1f),
            new Color(0f, 1f, 0f, 1f),
            new Color(0f, 0f, 1f, 1f),
            new Color(1f, 1f, 0f, 1f),
            new Color(1f, 0f, 1f, 1f),
            new Color(0f, 1f, 1f, 1f),
            new Color(1f, 1f, 1f, 1f),
        };

        public bool isInitialized => m_IsInitialized;
        public ProbeVolumeBakingSet currentBakingSet => m_CurrentBakingSet;
        public ProbeVolumeTextureMemoryBudget memoryBudget => m_MemoryBudget;
        public ProbeVolumeSHBands shBands => m_SHBands;
        public Color[] subdivisionDebugColors => m_SubdivisionDebugColors;
        public bool probeOcclusion => m_CurrentBakingSet != null && m_CurrentBakingSet.bakedProbeOcclusion;
        public bool skyOcclusion => m_CurrentBakingSet != null && m_CurrentBakingSet.bakedSkyOcclusion;
        public bool skyOcclusionShadingDirection => m_CurrentBakingSet != null && m_CurrentBakingSet.bakedSkyShadingDirection;
        public string otherScenario => m_OtherScenario;

        public string lightingScenario
        {
            get => m_LightingScenario;
            set
            {
                if (!string.IsNullOrEmpty(value) && value != m_LightingScenario)
                {
                    m_LightingScenario = value;
                    if (m_CurrentBakingSet != null)
                        QueueReloadAllCells();
                }
            }
        }

        public float scenarioBlendingFactor
        {
            get => m_ScenarioBlendingFactor;
            set => m_ScenarioBlendingFactor = Mathf.Clamp01(value);
        }

        public bool loadMaxCellsPerFrame
        {
            get => m_LoadMaxCellsPerFrame;
            set => m_LoadMaxCellsPerFrame = value;
        }

        public int numberOfCellsBlendedPerFrame
        {
            get => m_NumberOfCellsBlendedPerFrame;
            set => m_NumberOfCellsBlendedPerFrame = Math.Max(1, value);
        }

        public float turnoverRate
        {
            get => m_TurnoverRate;
            set => m_TurnoverRate = Mathf.Clamp01(value);
        }

        public bool DataHasBeenLoaded() => m_DataLoaded;

        public int GetVideoMemoryCost()
        {
            if (!m_IsInitialized)
                return 0;
            int cost = 0;
            if (m_Pool != null) cost += m_Pool.estimatedVMemCost;
            if (m_Index != null) cost += m_Index.estimatedVMemCost;
            if (m_CellIndices != null) cost += m_CellIndices.estimatedVMemCost;
            return cost;
        }

        public void Initialize(in ProbeVolumeSystemParameters parameters)
        {
            if (m_IsInitialized)
                CleanupInternal(clearPerSceneData: false);

            if (!SystemInfo.supportsComputeShaders)
            {
                m_IsInitialized = false;
                m_SrpEnablesPV = false;
                m_DataLoaded = false;
                return;
            }

            m_MemoryBudget = parameters.memoryBudget == 0
                ? ProbeVolumeTextureMemoryBudget.MemoryBudgetMedium
                : parameters.memoryBudget;
            m_SHBands = parameters.shBands == 0
                ? ProbeVolumeSHBands.SphericalHarmonicsL1
                : parameters.shBands;

            ProbeVolumeConstantRuntimeResources.Initialize();
            m_Pool = new ProbeBrickPool(m_MemoryBudget, m_SHBands, allocateValidityData: true);
            m_Index = new ProbeBrickIndex(m_MemoryBudget);
            m_IsInitialized = true;
            m_SrpEnablesPV = true;
            m_DataLoaded = false;

            // Queue any baking set already registered by scene ProbeVolumePerSceneData before Initialize()
            for (int i = 0; i < m_PerSceneDataList.Count; i++)
            {
                var psd = m_PerSceneDataList[i];
                if (psd != null && psd.serializedBakingSet != null)
                {
                    m_PendingBakingSet = psd.serializedBakingSet;
                    m_HasPendingBakingSetChange = true;
                    m_HasPendingOperations = true;
                    break;
                }
            }
        }

        public void Cleanup()
        {
            CleanupInternal(clearPerSceneData: false);
        }

        private void CleanupInternal(bool clearPerSceneData)
        {
            UnloadAllLoadedCells();

            m_CellIndices?.Cleanup();
            m_CellIndices = null;
            m_Index?.Cleanup();
            m_Index = null;
            m_Pool?.Cleanup();
            m_Pool = null;

            if (m_IsInitialized)
                ProbeVolumeConstantRuntimeResources.Cleanup();

            m_CurrentBakingSet?.ReleaseRuntimeDiskBuffers();
            m_CurrentBakingSet = null;
            m_PendingBakingSet = null;
            m_HasPendingBakingSetChange = false;
            m_HasPendingOperations = false;
            m_PendingCellLoads.Clear();
            m_PendingCellSet.Clear();
            m_DataLoaded = false;
            m_IsInitialized = false;

            if (clearPerSceneData)
                m_PerSceneDataList.Clear();
        }

        internal void RegisterPerSceneData(ProbeVolumePerSceneData data)
        {
            if (data == null)
                return;
            if (!m_PerSceneDataList.Contains(data))
                m_PerSceneDataList.Add(data);

            if (data.serializedBakingSet != null)
            {
                if (m_CurrentBakingSet != data.serializedBakingSet)
                {
                    m_PendingBakingSet = data.serializedBakingSet;
                    m_HasPendingBakingSetChange = true;
                    m_HasPendingOperations = true;
                }
                else
                {
                    QueueSceneCells(data.serializedBakingSet, data.sceneGUID);
                }
            }
        }

        internal void UnregisterPerSceneData(ProbeVolumePerSceneData data)
        {
            if (data == null)
                return;
            m_PerSceneDataList.Remove(data);

            if (m_CurrentBakingSet != null && data.serializedBakingSet == m_CurrentBakingSet)
            {
                // Unload cells belonging to this scene if no other per-scene data references the same baking set
                bool stillUsed = false;
                for (int i = 0; i < m_PerSceneDataList.Count; i++)
                {
                    if (m_PerSceneDataList[i] != null && m_PerSceneDataList[i].serializedBakingSet == m_CurrentBakingSet)
                    {
                        stillUsed = true;
                        break;
                    }
                }
                if (!stillUsed)
                {
                    UnloadAllLoadedCells();
                    m_CurrentBakingSet = null;
                }
            }
        }

        public void SetActiveBakingSet(ProbeVolumeBakingSet bakingSet)
        {
            m_PendingBakingSet = bakingSet;
            m_HasPendingBakingSetChange = true;
            m_HasPendingOperations = true;
        }

        public void SetActiveScene(Scene scene)
        {
            for (int i = 0; i < m_PerSceneDataList.Count; i++)
            {
                var psd = m_PerSceneDataList[i];
                if (psd != null && psd.gameObject.scene == scene && psd.serializedBakingSet != null)
                {
                    if (m_CurrentBakingSet != psd.serializedBakingSet)
                    {
                        m_PendingBakingSet = psd.serializedBakingSet;
                        m_HasPendingBakingSetChange = true;
                        m_HasPendingOperations = true;
                    }
                    else
                    {
                        QueueSceneCells(psd.serializedBakingSet, psd.sceneGUID);
                    }
                    return;
                }
            }
        }

        public void SetEnableStateFromSRP(bool srpEnablesPV)
        {
            m_SrpEnablesPV = srpEnablesPV;
        }

        public void SetNumberOfCellsLoadedPerFrame(int numberOfCells)
        {
            m_NumberOfCellsLoadedPerFrame = Math.Max(1, numberOfCells);
        }

        public void EnableMaxCellStreaming(bool value)
        {
            m_LoadMaxCellsPerFrame = value;
        }

        public void SetVertexSamplingEnabled(bool value)
        {
            m_VertexSamplingEnabled = value;
        }

        public void BlendLightingScenario(string otherScenario, float blendingFactor)
        {
            m_OtherScenario = otherScenario;
            m_ScenarioBlendingFactor = Mathf.Clamp01(blendingFactor);
        }

        private void QueueSceneCells(ProbeVolumeBakingSet bakingSet, string sceneGuid)
        {
            if (bakingSet == null || bakingSet.cellDescs == null || bakingSet.cellDescs.Count == 0)
                return;

            bakingSet.RebuildPerSceneCellLists();
            if (!string.IsNullOrEmpty(sceneGuid) &&
                bakingSet.perSceneCellLists != null &&
                bakingSet.perSceneCellLists.TryGetValue(sceneGuid, out var sceneCells) &&
                sceneCells != null && sceneCells.Count > 0)
            {
                for (int i = 0; i < sceneCells.Count; i++)
                {
                    int idx = sceneCells[i];
                    if (!m_LoadedCells.ContainsKey(idx) && m_PendingCellSet.Add(idx))
                        m_PendingCellLoads.Add(idx);
                }
            }
            else
            {
                foreach (var kv in bakingSet.cellDescs)
                {
                    int idx = kv.Key;
                    if (!m_LoadedCells.ContainsKey(idx) && m_PendingCellSet.Add(idx))
                        m_PendingCellLoads.Add(idx);
                }
            }

            if (m_PendingCellLoads.Count > 0)
                m_HasPendingOperations = true;
        }

        private void QueueReloadAllCells()
        {
            if (m_CurrentBakingSet == null)
                return;
            UnloadAllLoadedCells();
            QueueAllBakingSetCells(m_CurrentBakingSet);
        }

        private void QueueAllBakingSetCells(ProbeVolumeBakingSet bakingSet)
        {
            if (bakingSet == null || bakingSet.cellDescs == null)
                return;
            foreach (var kv in bakingSet.cellDescs)
            {
                if (!m_LoadedCells.ContainsKey(kv.Key) && m_PendingCellSet.Add(kv.Key))
                    m_PendingCellLoads.Add(kv.Key);
            }
            if (m_PendingCellLoads.Count > 0)
                m_HasPendingOperations = true;
        }

        private void UnloadAllLoadedCells()
        {
            if (m_LoadedCells.Count > 0)
            {
                foreach (var kv in m_LoadedCells)
                {
                    var lc = kv.Value;
                    if (m_Pool != null && lc.poolChunks.Count > 0)
                        m_Pool.Deallocate(lc.poolChunks);
                    if (m_Index != null && lc.firstIndexChunk >= 0)
                        m_Index.FreeChunks(lc.firstIndexChunk, lc.indexChunkCount);
                    if (m_CellIndices != null && lc.desc?.indirectionEntryInfo != null)
                    {
                        for (int e = 0; e < lc.desc.indirectionEntryInfo.Length; e++)
                            m_CellIndices.MarkEntryUnloaded(lc.desc.indirectionEntryInfo[e]);
                    }
                }
                m_LoadedCells.Clear();
                m_Index?.FlushBuffer();
                m_CellIndices?.FlushBuffer();
            }
            m_DataLoaded = false;
            m_MinLoadedCell = Vector3Int.zero;
            m_MaxLoadedCell = Vector3Int.zero;
        }

        private void ActivateBakingSet(ProbeVolumeBakingSet bakingSet)
        {
            UnloadAllLoadedCells();
            m_PendingCellLoads.Clear();
            m_PendingCellSet.Clear();
            m_CellIndices?.Cleanup();
            m_CellIndices = null;
            m_Pool?.Clear();
            m_Index?.Clear();

            m_CurrentBakingSet = bakingSet;
            if (m_CurrentBakingSet == null || !m_CurrentBakingSet.HasBakedData())
                return;

            m_LightingScenario = m_CurrentBakingSet.GetEffectiveScenario(m_LightingScenario);
            m_Pool.EnsureOptionalTextures(
                multiLayerValidity: m_CurrentBakingSet.bakedMaskCount > 1,
                skyOcclusion: m_CurrentBakingSet.bakedSkyOcclusion,
                skyShadingDir: m_CurrentBakingSet.bakedSkyShadingDirection,
                probeOcclusion: m_CurrentBakingSet.bakedProbeOcclusion);

            m_CellIndices = new ProbeGlobalIndirection(
                m_CurrentBakingSet.minCellPosition,
                m_CurrentBakingSet.maxCellPosition,
                m_CurrentBakingSet.cellSizeInBricks);

            // Queue cells from registered per-scene data for this baking set, or all cells if set directly
            bool queuedFromScene = false;
            for (int i = 0; i < m_PerSceneDataList.Count; i++)
            {
                var psd = m_PerSceneDataList[i];
                if (psd != null && psd.serializedBakingSet == m_CurrentBakingSet)
                {
                    QueueSceneCells(m_CurrentBakingSet, psd.sceneGUID);
                    queuedFromScene = true;
                }
            }
            if (!queuedFromScene)
                QueueAllBakingSetCells(m_CurrentBakingSet);
        }

        public void PerformPendingOperations()
        {
            if (!m_IsInitialized || !m_HasPendingOperations)
                return;

            if (m_HasPendingBakingSetChange)
            {
                m_HasPendingBakingSetChange = false;
                var target = m_PendingBakingSet;
                m_PendingBakingSet = null;
                ActivateBakingSet(target);
            }

            if (m_CurrentBakingSet != null && m_PendingCellLoads.Count > 0)
            {
                LoadPendingCells();
            }

            m_HasPendingOperations = m_HasPendingBakingSetChange || m_PendingCellLoads.Count > 0;
        }

        private void LoadPendingCells()
        {
            if (m_CurrentBakingSet == null || m_Pool == null || m_Index == null || m_CellIndices == null)
                return;

            string scenarioName = m_CurrentBakingSet.GetEffectiveScenario(m_LightingScenario);
            if (m_CurrentBakingSet.scenarios == null ||
                !m_CurrentBakingSet.scenarios.TryGetValue(scenarioName, out var scenarioInfo) ||
                scenarioInfo == null || scenarioInfo.cellDataAsset == null)
            {
                m_PendingCellLoads.Clear();
                m_PendingCellSet.Clear();
                return;
            }

            NativeArray<byte> shData = scenarioInfo.cellDataAsset.GetNativeBytes();
            NativeArray<byte> bricksData = m_CurrentBakingSet.cellBricksDataAsset != null
                ? m_CurrentBakingSet.cellBricksDataAsset.GetNativeBytes()
                : default;
            NativeArray<byte> sharedData = m_CurrentBakingSet.cellSharedDataAsset != null
                ? m_CurrentBakingSet.cellSharedDataAsset.GetNativeBytes()
                : default;
            NativeArray<byte> optionalL2Data = (m_SHBands == ProbeVolumeSHBands.SphericalHarmonicsL2 && scenarioInfo.cellOptionalDataAsset != null)
                ? scenarioInfo.cellOptionalDataAsset.GetNativeBytes()
                : default;
            NativeArray<byte> probeOccData = (m_CurrentBakingSet.bakedProbeOcclusion && scenarioInfo.cellProbeOcclusionDataAsset != null)
                ? scenarioInfo.cellProbeOcclusionDataAsset.GetNativeBytes()
                : default;

            if (!shData.IsCreated || !bricksData.IsCreated)
            {
                m_PendingCellLoads.Clear();
                m_PendingCellSet.Clear();
                return;
            }

            bool loadedAny = false;
            Vector3Int poolDim = m_Pool.poolDimensions;
            m_Pool.BeginUploadBatch();

            for (int i = 0; i < m_PendingCellLoads.Count; i++)
            {
                int cellIdx = m_PendingCellLoads[i];
                if (m_LoadedCells.ContainsKey(cellIdx))
                    continue;
                if (m_CurrentBakingSet.cellDescs == null || !m_CurrentBakingSet.cellDescs.TryGetValue(cellIdx, out var desc) || desc == null)
                    continue;
                if (desc.shChunkCount <= 0 || desc.bricksCount <= 0 || desc.indirectionEntryInfo == null || desc.indirectionEntryInfo.Length == 0)
                    continue;

                if (!scenarioInfo.cellDataAsset.TryGetCellDesc(cellIdx, out var shCellStreamDesc))
                    continue;
                if (!m_CurrentBakingSet.cellBricksDataAsset.TryGetCellDesc(cellIdx, out var bricksCellStreamDesc))
                    continue;

                // Compute exact physical index chunks required per indirection entry
                int entryCount = desc.indirectionEntryInfo.Length;
                int[] entryFirstChunks = new int[entryCount];
                int totalIndexChunks = 0;
                for (int e = 0; e < entryCount; e++)
                {
                    var info = desc.indirectionEntryInfo[e];
                    int step = ProbeBrickIndex.Pow3(info.minSubdiv);
                    int sx = Math.Max(0, (info.maxBrickPosPlusOne.x / step) - (info.minBrickPos.x / step));
                    int sy = Math.Max(0, (info.maxBrickPosPlusOne.y / step) - (info.minBrickPos.y / step));
                    int sz = Math.Max(0, (info.maxBrickPosPlusOne.z / step) - (info.minBrickPos.z / step));
                    int entryChunks = Math.Max(1, CoreUtils.DivRoundUp(sx * sy * sz, ProbeBrickIndex.kIndexChunkSize));
                    entryFirstChunks[e] = totalIndexChunks;
                    totalIndexChunks += entryChunks;
                }

                var loaded = new LoadedCell
                {
                    cellIndex = cellIdx,
                    desc = desc,
                    indexChunkCount = totalIndexChunks,
                    entryFirstChunks = entryFirstChunks,
                };

                if (!m_Pool.Allocate(desc.shChunkCount, loaded.poolChunks))
                    continue;

                if (!m_Index.AssignIndexChunksToCell(totalIndexChunks, out int firstChunk))
                {
                    m_Pool.Deallocate(loaded.poolChunks);
                    continue;
                }

                loaded.firstIndexChunk = firstChunk;
                for (int e = 0; e < entryCount; e++)
                    entryFirstChunks[e] += firstChunk;

                int sharedOffset = 0;
                ProbeVolumeStreamableAsset.StreamableCellDesc sharedStreamDesc = null;
                bool hasShared = sharedData.IsCreated &&
                    m_CurrentBakingSet.cellSharedDataAsset != null &&
                    m_CurrentBakingSet.cellSharedDataAsset.TryGetCellDesc(cellIdx, out sharedStreamDesc);
                if (hasShared)
                    sharedOffset = sharedStreamDesc.offset;

                int l2Offset = 0;
                ProbeVolumeStreamableAsset.StreamableCellDesc l2StreamDesc = null;
                bool hasL2 = optionalL2Data.IsCreated &&
                    scenarioInfo.cellOptionalDataAsset != null &&
                    scenarioInfo.cellOptionalDataAsset.TryGetCellDesc(cellIdx, out l2StreamDesc);
                if (hasL2)
                    l2Offset = l2StreamDesc.offset;

                int probeOccOffset = 0;
                ProbeVolumeStreamableAsset.StreamableCellDesc occStreamDesc = null;
                bool hasProbeOcc = probeOccData.IsCreated &&
                    scenarioInfo.cellProbeOcclusionDataAsset != null &&
                    scenarioInfo.cellProbeOcclusionDataAsset.TryGetCellDesc(cellIdx, out occStreamDesc);
                if (hasProbeOcc)
                    probeOccOffset = occStreamDesc.offset;

                // 1. Upload SH + optional L2 + shared validity/sky + probe occlusion chunks to 3D pool textures
                m_Pool.UploadSHChunks(
                    loaded.poolChunks,
                    desc.shChunkCount,
                    shData,
                    shCellStreamDesc.offset,
                    m_CurrentBakingSet.L0ChunkSize,
                    m_CurrentBakingSet.L1ChunkSize,
                    hasL2 ? optionalL2Data : default,
                    l2Offset,
                    m_CurrentBakingSet.L2TextureChunkSize,
                    hasShared ? sharedData : default,
                    sharedOffset,
                    m_CurrentBakingSet.sharedValidityMaskChunkSize,
                    m_CurrentBakingSet.sharedSkyOcclusionL0L1ChunkSize,
                    m_CurrentBakingSet.sharedSkyShadingDirectionIndicesChunkSize,
                    hasProbeOcc ? probeOccData : default,
                    probeOccOffset,
                    m_CurrentBakingSet.ProbeOcclusionChunkSize);

                // 2. Populate physical brick index chunks (coarsest -> finest)
                m_Index.AddBricks(
                    bricksData,
                    bricksCellStreamDesc.offset,
                    desc.bricksCount,
                    loaded.poolChunks,
                    poolDim,
                    firstChunk,
                    totalIndexChunks,
                    desc.indirectionEntryInfo,
                    entryFirstChunks);

                // 3. Populate global indirection entries
                for (int e = 0; e < entryCount; e++)
                    m_CellIndices.UpdateEntry(desc.indirectionEntryInfo[e], entryFirstChunks[e]);

                m_LoadedCells[cellIdx] = loaded;
                loadedAny = true;
            }

            m_Pool.EndUploadBatch();

            m_PendingCellLoads.Clear();
            m_PendingCellSet.Clear();

            if (loadedAny)
            {
                m_Index.FlushBuffer();
                m_CellIndices.FlushBuffer();
                RecomputeLoadedCellBounds();
                m_DataLoaded = m_LoadedCells.Count > 0;
            }
        }

        private void RecomputeLoadedCellBounds()
        {
            if (m_LoadedCells.Count == 0)
            {
                m_MinLoadedCell = Vector3Int.zero;
                m_MaxLoadedCell = Vector3Int.zero;
                return;
            }

            bool first = true;
            Vector3Int minC = Vector3Int.zero;
            Vector3Int maxC = Vector3Int.zero;
            foreach (var kv in m_LoadedCells)
            {
                Vector3Int p = kv.Value.desc.position;
                if (first)
                {
                    minC = p;
                    maxC = p;
                    first = false;
                }
                else
                {
                    minC = Vector3Int.Min(minC, p);
                    maxC = Vector3Int.Max(maxC, p);
                }
            }
            m_MinLoadedCell = minC;
            m_MaxLoadedCell = maxC;
        }

        public void UpdateCellStreaming(CommandBuffer cmd, Camera camera)
        {
            UpdateCellStreaming(cmd, camera, null);
        }

        public void UpdateCellStreaming(CommandBuffer cmd, Camera camera, ProbeVolumesOptions options)
        {
            if (!m_IsInitialized)
                return;
            if (m_HasPendingOperations)
                PerformPendingOperations();
        }

        public RuntimeResources GetRuntimeResources()
        {
            var fallbackBuf = ProbeVolumeConstantRuntimeResources.emptyUint3Buffer;
            return new RuntimeResources
            {
                index = m_Index?.physicalIndexBuffer ?? fallbackBuf,
                cellIndices = m_CellIndices?.indexOfIndicesBuffer ?? fallbackBuf,
                L0_L1rx = m_Pool != null ? m_Pool.pool.TexL0_L1rx : null,
                L1_G_ry = m_Pool != null ? m_Pool.pool.TexL1_G_ry : null,
                L1_B_rz = m_Pool != null ? m_Pool.pool.TexL1_B_rz : null,
                L2_0 = m_Pool != null ? m_Pool.pool.TexL2_0 : null,
                L2_1 = m_Pool != null ? m_Pool.pool.TexL2_1 : null,
                L2_2 = m_Pool != null ? m_Pool.pool.TexL2_2 : null,
                L2_3 = m_Pool != null ? m_Pool.pool.TexL2_3 : null,
                Validity = m_Pool != null ? m_Pool.pool.TexValidity : null,
                ProbeOcclusion = m_Pool != null ? m_Pool.pool.TexProbeOcclusion : null,
                SkyOcclusionL0L1 = m_Pool != null ? m_Pool.pool.TexSkyOcclusion : null,
                SkyShadingDirectionIndices = m_Pool != null ? m_Pool.pool.TexSkyShadingDirectionIndices : null,
                SkyPrecomputedDirections = ProbeVolumeConstantRuntimeResources.skyPrecomputedDirectionsBuffer ?? fallbackBuf,
                QualityLeakReductionData = ProbeVolumeConstantRuntimeResources.antiLeakDataBuffer ?? fallbackBuf,
            };
        }

        public void BindAPVRuntimeResources(CommandBuffer cmdBuffer, bool isProbeVolumeEnabled)
        {
            if (cmdBuffer == null)
                return;

            Texture blackVol = CoreUtils.blackVolumeTexture;
            Texture whiteVol = CoreUtils.whiteVolumeTexture;
            bool supportsCompute = SystemInfo.supportsComputeShaders;
            ComputeBuffer fallbackBuf = supportsCompute ? ProbeVolumeConstantRuntimeResources.emptyUint3Buffer : null;

            bool active = supportsCompute && isProbeVolumeEnabled && m_IsInitialized && m_DataLoaded && m_Pool != null && m_Index != null && m_CellIndices != null;

            if (active)
            {
                var pool = m_Pool.pool;
                cmdBuffer.SetGlobalBuffer(s_APVResIndexId, m_Index.physicalIndexBuffer);
                cmdBuffer.SetGlobalBuffer(s_APVResCellIndicesId, m_CellIndices.indexOfIndicesBuffer);
                cmdBuffer.SetGlobalTexture(s_APVResL0_L1RxId, pool.TexL0_L1rx != null ? (Texture)pool.TexL0_L1rx : blackVol);
                cmdBuffer.SetGlobalTexture(s_APVResL1G_L1RyId, pool.TexL1_G_ry != null ? (Texture)pool.TexL1_G_ry : blackVol);
                cmdBuffer.SetGlobalTexture(s_APVResL1B_L1RzId, pool.TexL1_B_rz != null ? (Texture)pool.TexL1_B_rz : blackVol);
                cmdBuffer.SetGlobalTexture(s_APVResValidityId, pool.TexValidity != null ? (Texture)pool.TexValidity : blackVol);
                if (m_SHBands == ProbeVolumeSHBands.SphericalHarmonicsL2)
                {
                    cmdBuffer.SetGlobalTexture(s_APVResL2_0Id, pool.TexL2_0 != null ? (Texture)pool.TexL2_0 : blackVol);
                    cmdBuffer.SetGlobalTexture(s_APVResL2_1Id, pool.TexL2_1 != null ? (Texture)pool.TexL2_1 : blackVol);
                    cmdBuffer.SetGlobalTexture(s_APVResL2_2Id, pool.TexL2_2 != null ? (Texture)pool.TexL2_2 : blackVol);
                    cmdBuffer.SetGlobalTexture(s_APVResL2_3Id, pool.TexL2_3 != null ? (Texture)pool.TexL2_3 : blackVol);
                }
                cmdBuffer.SetGlobalTexture(s_APVProbeOcclusionId, pool.TexProbeOcclusion != null ? (Texture)pool.TexProbeOcclusion : whiteVol);
                cmdBuffer.SetGlobalTexture(s_SkyOcclusionTexL0L1Id, pool.TexSkyOcclusion != null ? (Texture)pool.TexSkyOcclusion : blackVol);
                cmdBuffer.SetGlobalTexture(s_SkyShadingDirectionIndicesTexId, pool.TexSkyShadingDirectionIndices != null ? (Texture)pool.TexSkyShadingDirectionIndices : blackVol);
                if (ProbeVolumeConstantRuntimeResources.skyPrecomputedDirectionsBuffer != null)
                    cmdBuffer.SetGlobalBuffer(s_SkyPrecomputedDirectionsId, ProbeVolumeConstantRuntimeResources.skyPrecomputedDirectionsBuffer);
                if (ProbeVolumeConstantRuntimeResources.antiLeakDataBuffer != null)
                    cmdBuffer.SetGlobalBuffer(s_AntiLeakDataId, ProbeVolumeConstantRuntimeResources.antiLeakDataBuffer);
            }
            else
            {
                if (supportsCompute)
                {
                    if (fallbackBuf != null)
                    {
                        cmdBuffer.SetGlobalBuffer(s_APVResIndexId, fallbackBuf);
                        cmdBuffer.SetGlobalBuffer(s_APVResCellIndicesId, fallbackBuf);
                        cmdBuffer.SetGlobalBuffer(s_SkyPrecomputedDirectionsId, fallbackBuf);
                        cmdBuffer.SetGlobalBuffer(s_AntiLeakDataId, fallbackBuf);
                    }
                    else
                    {
                        var emptyGb = CoreUtils.emptyBuffer;
                        if (emptyGb != null)
                        {
                            cmdBuffer.SetGlobalBuffer(s_APVResIndexId, emptyGb);
                            cmdBuffer.SetGlobalBuffer(s_APVResCellIndicesId, emptyGb);
                            cmdBuffer.SetGlobalBuffer(s_SkyPrecomputedDirectionsId, emptyGb);
                            cmdBuffer.SetGlobalBuffer(s_AntiLeakDataId, emptyGb);
                        }
                    }
                }
                cmdBuffer.SetGlobalTexture(s_APVResL0_L1RxId, blackVol);
                cmdBuffer.SetGlobalTexture(s_APVResL1G_L1RyId, blackVol);
                cmdBuffer.SetGlobalTexture(s_APVResL1B_L1RzId, blackVol);
                cmdBuffer.SetGlobalTexture(s_APVResValidityId, blackVol);
                cmdBuffer.SetGlobalTexture(s_APVResL2_0Id, blackVol);
                cmdBuffer.SetGlobalTexture(s_APVResL2_1Id, blackVol);
                cmdBuffer.SetGlobalTexture(s_APVResL2_2Id, blackVol);
                cmdBuffer.SetGlobalTexture(s_APVResL2_3Id, blackVol);
                cmdBuffer.SetGlobalTexture(s_APVProbeOcclusionId, whiteVol);
                cmdBuffer.SetGlobalTexture(s_SkyOcclusionTexL0L1Id, blackVol);
                cmdBuffer.SetGlobalTexture(s_SkyShadingDirectionIndicesTexId, blackVol);
            }
        }

        public bool UpdateShaderVariablesProbeVolumes(
            CommandBuffer cmd,
            ProbeVolumesOptions probeVolumeOptions,
            int taaFrameIndex,
            bool supportRenderingLayers = false)
        {
            if (m_IsInitialized && m_HasPendingOperations)
                PerformPendingOperations();

            bool hasData = m_IsInitialized && m_SrpEnablesPV && m_DataLoaded &&
                           m_CurrentBakingSet != null && m_Pool != null && m_Index != null && m_CellIndices != null;

            if (!hasData)
            {
                if (cmd != null)
                    BindAPVRuntimeResources(cmd, false);
                return false;
            }

            Vector3 worldOffset = probeVolumeOptions != null ? probeVolumeOptions.worldOffset.value : Vector3.zero;
            float normalBias = probeVolumeOptions != null ? probeVolumeOptions.normalBias.value : 0.05f;
            float viewBias = probeVolumeOptions != null ? probeVolumeOptions.viewBias.value : 0.1f;
            bool scaleBias = probeVolumeOptions != null && probeVolumeOptions.scaleBiasWithMinProbeDistance.value;
            float samplingNoise = probeVolumeOptions != null ? probeVolumeOptions.samplingNoise.value : 0.1f;
            bool animateNoise = probeVolumeOptions == null || probeVolumeOptions.animateSamplingNoise.value;
            APVLeakReductionMode leakMode = probeVolumeOptions != null ? probeVolumeOptions.leakReductionMode.value : APVLeakReductionMode.Quality;
            float intensityMul = probeVolumeOptions != null ? probeVolumeOptions.intensityMultiplier.value : 1.0f;
            float skyOccMul = probeVolumeOptions != null ? probeVolumeOptions.skyOcclusionIntensityMultiplier.value : 1.0f;
            bool occOnlyReflNorm = probeVolumeOptions != null && probeVolumeOptions.occlusionOnlyReflectionNormalization.value;

            float minDist = m_CurrentBakingSet.effectiveMinDistanceBetweenProbes;
            if (scaleBias)
            {
                normalBias *= minDist;
                viewBias *= minDist;
            }

            float minBrickSize = m_CurrentBakingSet.minBrickSize;
            int entriesPerCell = m_CellIndices.entriesPerCellDimension;
            float entrySizeWS = m_CellIndices.entrySizeInMinBricks * minBrickSize;
            Vector3Int poolDim = m_Pool.poolDimensions;
            Vector3Int minEntry = m_CellIndices.entryMin;
            Vector3Int entryCount = m_CellIndices.entriesCount;

            Vector3 totalOffset = m_CurrentBakingSet.bakedProbeOffset + worldOffset;
            float layerCount = Math.Max(1, m_CurrentBakingSet.bakedMaskCount);

            m_ShaderVariables._Offset_LayerCount = new Vector4(totalOffset.x, totalOffset.y, totalOffset.z, layerCount);
            m_ShaderVariables._MinLoadedCellInEntries_IndirectionEntryDim = new Vector4(
                m_MinLoadedCell.x * entriesPerCell,
                m_MinLoadedCell.y * entriesPerCell,
                m_MinLoadedCell.z * entriesPerCell,
                entrySizeWS);
            m_ShaderVariables._MaxLoadedCellInEntries_RcpIndirectionEntryDim = new Vector4(
                (m_MaxLoadedCell.x + 1) * entriesPerCell - 1,
                (m_MaxLoadedCell.y + 1) * entriesPerCell - 1,
                (m_MaxLoadedCell.z + 1) * entriesPerCell - 1,
                entrySizeWS > 0f ? 1.0f / entrySizeWS : 0f);
            m_ShaderVariables._PoolDim_MinBrickSize = new Vector4(poolDim.x, poolDim.y, poolDim.z, minBrickSize);
            m_ShaderVariables._RcpPoolDim_XY = new Vector4(
                1.0f / poolDim.x,
                1.0f / poolDim.y,
                1.0f / poolDim.z,
                1.0f / (poolDim.x * poolDim.y));
            m_ShaderVariables._MinEntryPos_Noise = new Vector4(minEntry.x, minEntry.y, minEntry.z, samplingNoise);
            m_ShaderVariables._EntryCount_X_XY_LeakReduction = new uint4(
                (uint)entryCount.x,
                (uint)(entryCount.x * entryCount.y),
                (uint)leakMode,
                0u);
            m_ShaderVariables._Biases_NormalizationClamp = new Vector4(
                normalBias,
                viewBias,
                0.005f,
                occOnlyReflNorm ? 1.0f : 7.0f);
            m_ShaderVariables._FrameIndex_Weights = new Vector4(
                animateNoise ? taaFrameIndex : 0,
                intensityMul,
                m_CurrentBakingSet.bakedSkyOcclusion ? skyOccMul : 0.0f,
                (m_CurrentBakingSet.bakedSkyOcclusion && m_CurrentBakingSet.bakedSkyShadingDirection) ? 1.0f : 0.0f);
            m_ShaderVariables._ProbeVolumeLayerMask = supportRenderingLayers
                ? m_CurrentBakingSet.bakedLayerMasks
                : new uint4(0xFFFFFFFFu, 0xFFFFFFFFu, 0xFFFFFFFFu, 0xFFFFFFFFu);

            if (cmd != null)
            {
                ConstantBuffer.PushGlobal(cmd, in m_ShaderVariables, s_ShaderVariablesProbeVolumesId);
                BindAPVRuntimeResources(cmd, true);
            }

            return true;
        }

        public bool GetProbeSamplingDebugResources(Camera camera, out GraphicsBuffer resultBuffer, out Vector2 coords)
        {
            resultBuffer = null;
            coords = Vector2.zero;
            return false;
        }

        public bool IsProbeSamplingDebugEnabled() => false;
        public void RenderDebug(Camera camera, ProbeVolumesOptions options, Texture exposureTexture) { }
        public void RenderDebug(Camera camera, Texture exposureTexture) { }
        public void RenderFragmentationOverlay(RenderGraph renderGraph, TextureHandle colorBuffer, TextureHandle depthBuffer, DebugOverlay debugOverlay) { }

        [global::System.Serializable]
        internal partial class CellDesc
        {
            public Vector3Int position;
            public int index;
            public int probeCount;
            public int minSubdiv;
            public int indexChunkCount;
            public int shChunkCount;
            public int bricksCount;
            public IndirectionEntryInfo[] indirectionEntryInfo;
        }

        public partial struct ExtraDataActionInput
        {
        }

        [global::System.Serializable]
        internal partial class IndirectionEntryInfo
        {
            public Vector3Int positionInBricks;
            public int minSubdiv;
            public Vector3Int minBrickPos;
            public Vector3Int maxBrickPosPlusOne;
            public bool hasMinMax;
            public bool hasOnlyBiggerBricks;
        }

        public partial struct RuntimeResources
        {
            public RenderTexture L0_L1rx;
            public RenderTexture L1_B_rz;
            public RenderTexture L1_G_ry;
            public RenderTexture L2_0;
            public RenderTexture L2_1;
            public RenderTexture L2_2;
            public RenderTexture L2_3;
            public RenderTexture ProbeOcclusion;
            public ComputeBuffer QualityLeakReductionData;
            public RenderTexture SkyOcclusionL0L1;
            public ComputeBuffer SkyPrecomputedDirections;
            public RenderTexture SkyShadingDirectionIndices;
            public RenderTexture Validity;
            public ComputeBuffer cellIndices;
            public ComputeBuffer index;
        }
    }
}
