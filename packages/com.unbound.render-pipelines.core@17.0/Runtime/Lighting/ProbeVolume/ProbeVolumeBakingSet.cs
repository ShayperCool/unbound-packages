// Clean-room ProbeVolumeBakingSet preserving exact serialized YAML contract and runtime queries.
using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace UnityEngine.Rendering
{
    [global::System.Serializable]
    public sealed partial class ProbeVolumeBakingSet : global::UnityEngine.ScriptableObject, global::UnityEngine.ISerializationCallbackReceiver
    {
        internal enum Version { Initial = 0, Latest = 1 }

        public float minDistanceBetweenProbes = 1.0f;
        public float minRendererVolumeSize = 0.1f;
        [global::UnityEngine.SerializeField]
        public Vector3 probeOffset;
        public LayerMask renderersLayerMask = -1;
        public int simplificationLevels = 3;
        public bool skyOcclusion;
        public float skyOcclusionAverageAlbedo = 0.6f;
        public bool skyOcclusionBackFaceCulling;
        public int skyOcclusionBakingBounces = 2;
        public int skyOcclusionBakingSamples = 2048;
        public bool skyOcclusionShadingDirection;

        [global::UnityEngine.SerializeField]
        private SerializedDictionary<string, SceneBakeData> m_SceneBakeData;
        [global::UnityEngine.SerializeField]
        internal bool singleSceneMode;
        [global::UnityEngine.SerializeField]
        internal bool dialogNoProbeVolumeInSetShown;
        [global::UnityEngine.SerializeField]
        internal ProbeVolumeBakingProcessSettings settings;
        [global::UnityEngine.SerializeField]
        private List<string> m_SceneGUIDs;
        [global::UnityEngine.Serialization.FormerlySerializedAs("scenesToNotBake")]
        [global::UnityEngine.SerializeField]
        internal List<string> obsoleteScenesToNotBake;
        [global::UnityEngine.Serialization.FormerlySerializedAs("lightingScenarios")]
        [global::UnityEngine.SerializeField]
        internal List<string> m_LightingScenarios;
        [global::UnityEngine.SerializeField]
        internal SerializedDictionary<int, ProbeReferenceVolume.CellDesc> cellDescs;
        [global::UnityEngine.SerializeField]
        private List<SerializedPerSceneCellList> m_SerializedPerSceneCellList;
        [global::UnityEngine.SerializeField]
        internal ProbeVolumeStreamableAsset cellSharedDataAsset;
        [global::UnityEngine.SerializeField]
        internal SerializedDictionary<string, PerScenarioDataInfo> scenarios;
        [global::UnityEngine.SerializeField]
        internal ProbeVolumeStreamableAsset cellBricksDataAsset;
        [global::UnityEngine.SerializeField]
        internal ProbeVolumeStreamableAsset cellSupportDataAsset;
        [global::UnityEngine.SerializeField]
        internal int chunkSizeInBricks = ProbeBrickPool.kChunkSizeInBricks;
        [global::UnityEngine.SerializeField]
        internal Vector3Int maxCellPosition;
        [global::UnityEngine.SerializeField]
        internal Vector3Int minCellPosition;
        [global::UnityEngine.SerializeField]
        internal Bounds globalBounds;
        [global::UnityEngine.SerializeField]
        internal int bakedSimplificationLevels = -1;
        [global::UnityEngine.SerializeField]
        internal float bakedMinDistanceBetweenProbes = -1.0f;
        [global::UnityEngine.SerializeField]
        internal bool bakedProbeOcclusion;
        [global::UnityEngine.SerializeField]
        internal int bakedSkyOcclusionValue = -1;
        [global::UnityEngine.SerializeField]
        internal int bakedSkyShadingDirectionValue = -1;
        [global::UnityEngine.SerializeField]
        internal Vector3 bakedProbeOffset;
        [global::UnityEngine.SerializeField]
        internal int bakedMaskCount = 1;
        [global::UnityEngine.SerializeField]
        internal uint4 bakedLayerMasks = new uint4(0xFFFFFFFFu, 0xFFFFFFFFu, 0xFFFFFFFFu, 0xFFFFFFFFu);
        [global::UnityEngine.SerializeField]
        internal int maxSHChunkCount;
        [global::UnityEngine.SerializeField]
        internal int L0ChunkSize = 65536;
        [global::UnityEngine.SerializeField]
        internal int L1ChunkSize = 32768;
        [global::UnityEngine.SerializeField]
        internal int L2TextureChunkSize = 32768;
        [global::UnityEngine.SerializeField]
        internal int ProbeOcclusionChunkSize;
        [global::UnityEngine.SerializeField]
        internal int sharedValidityMaskChunkSize = 8192;
        [global::UnityEngine.SerializeField]
        internal int sharedSkyOcclusionL0L1ChunkSize;
        [global::UnityEngine.SerializeField]
        internal int sharedSkyShadingDirectionIndicesChunkSize;
        [global::UnityEngine.SerializeField]
        internal int sharedDataChunkSize = 8192;
        [global::UnityEngine.SerializeField]
        internal int supportPositionChunkSize;
        [global::UnityEngine.SerializeField]
        internal int supportValidityChunkSize;
        [global::UnityEngine.SerializeField]
        internal int supportTouchupChunkSize;
        [global::UnityEngine.SerializeField]
        internal int supportLayerMaskChunkSize;
        [global::UnityEngine.SerializeField]
        internal int supportOffsetsChunkSize;
        [global::UnityEngine.SerializeField]
        internal int supportDataChunkSize;
        [global::UnityEngine.SerializeField]
        internal string lightingScenario = "Default";
        [global::UnityEngine.SerializeField]
        private Version version = Version.Latest;
        [global::UnityEngine.SerializeField]
        internal bool freezePlacement;
        [global::UnityEngine.SerializeField]
        internal bool useRenderingLayers;
        [global::UnityEngine.SerializeField]
        internal ProbeLayerMask[] renderingLayerMasks;

        [NonSerialized]
        internal Dictionary<string, List<int>> perSceneCellLists = new Dictionary<string, List<int>>();

        public ProbeVolumeBakingSet() { }

        internal int effectiveSimplificationLevels => bakedSimplificationLevels >= 0 ? bakedSimplificationLevels : simplificationLevels;
        internal float effectiveMinDistanceBetweenProbes => bakedMinDistanceBetweenProbes > 0f ? bakedMinDistanceBetweenProbes : minDistanceBetweenProbes;
        internal bool bakedSkyOcclusion => bakedSkyOcclusionValue > 0;
        internal bool bakedSkyShadingDirection => bakedSkyShadingDirectionValue > 0;

        public int cellSizeInBricks => ProbeBrickIndex.Pow3(effectiveSimplificationLevels);
        public float minBrickSize => effectiveMinDistanceBetweenProbes * ProbeBrickPool.kBrickCellCount;
        public float cellSizeInMeters => cellSizeInBricks * minBrickSize;
        public int maxSubdivision => effectiveSimplificationLevels + 1;
        public IReadOnlyList<string> lightingScenarios => m_LightingScenarios ?? (IReadOnlyList<string>)Array.Empty<string>();
        public IReadOnlyList<string> sceneGUIDs => m_SceneGUIDs ?? (IReadOnlyList<string>)Array.Empty<string>();

        internal string GetEffectiveScenario(string requested = null)
        {
            if (!string.IsNullOrEmpty(requested) && scenarios != null && scenarios.ContainsKey(requested))
                return requested;
            if (!string.IsNullOrEmpty(lightingScenario) && scenarios != null && scenarios.ContainsKey(lightingScenario))
                return lightingScenario;
            if (scenarios != null && scenarios.Count > 0)
            {
                foreach (var kv in scenarios)
                    return kv.Key;
            }
            return "Default";
        }

        public bool HasBakedData(string scenario = default)
        {
            if (cellDescs == null || cellDescs.Count == 0 || scenarios == null || scenarios.Count == 0)
                return false;
            string key = string.IsNullOrEmpty(scenario) ? GetEffectiveScenario() : scenario;
            return scenarios.TryGetValue(key, out var info) && info != null && info.cellDataAsset != null && info.cellDataAsset.IsValid();
        }

        public bool IsEquivalent(ProbeVolumeBakingSet otherProfile)
        {
            if (otherProfile == null) return false;
            return Mathf.Approximately(minDistanceBetweenProbes, otherProfile.minDistanceBetweenProbes)
                && simplificationLevels == otherProfile.simplificationLevels
                && probeOffset == otherProfile.probeOffset;
        }

        public bool TryAddScenario(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            if (m_LightingScenarios == null) m_LightingScenarios = new List<string>();
            if (m_LightingScenarios.Contains(name)) return false;
            m_LightingScenarios.Add(name);
            return true;
        }

        public bool RemoveScenario(string name)
        {
            if (m_LightingScenarios == null) return false;
            bool removed = m_LightingScenarios.Remove(name);
            scenarios?.Remove(name);
            return removed;
        }

        public string RenameScenario(string scenario, string newName)
        {
            if (string.IsNullOrEmpty(scenario) || string.IsNullOrEmpty(newName) || m_LightingScenarios == null)
                return scenario;
            int idx = m_LightingScenarios.IndexOf(scenario);
            if (idx < 0) return scenario;
            m_LightingScenarios[idx] = newName;
            if (scenarios != null && scenarios.TryGetValue(scenario, out var info))
            {
                scenarios.Remove(scenario);
                scenarios[newName] = info;
            }
            if (lightingScenario == scenario)
                lightingScenario = newName;
            return newName;
        }

        public bool TryAddScene(string guid)
        {
            if (string.IsNullOrEmpty(guid)) return false;
            if (m_SceneGUIDs == null) m_SceneGUIDs = new List<string>();
            if (m_SceneGUIDs.Contains(guid)) return false;
            m_SceneGUIDs.Add(guid);
            return true;
        }

        public void RemoveScene(string guid)
        {
            m_SceneGUIDs?.Remove(guid);
            perSceneCellLists?.Remove(guid);
        }

        public void SetSceneBaking(string guid, bool enableForBaking)
        {
            if (string.IsNullOrEmpty(guid)) return;
            if (m_SceneBakeData == null) m_SceneBakeData = new SerializedDictionary<string, SceneBakeData>();
            if (!m_SceneBakeData.TryGetValue(guid, out var data) || data == null)
            {
                data = new SceneBakeData();
                m_SceneBakeData[guid] = data;
            }
            data.bakeScene = enableForBaking;
        }

        public void SetAllSceneBaking(bool enableForBaking)
        {
            if (m_SceneBakeData == null) return;
            foreach (var kv in m_SceneBakeData)
            {
                if (kv.Value != null)
                    kv.Value.bakeScene = enableForBaking;
            }
        }

        internal void RebuildPerSceneCellLists()
        {
            if (perSceneCellLists == null)
                perSceneCellLists = new Dictionary<string, List<int>>();
            perSceneCellLists.Clear();
            if (m_SerializedPerSceneCellList != null)
            {
                for (int i = 0; i < m_SerializedPerSceneCellList.Count; i++)
                {
                    var item = m_SerializedPerSceneCellList[i];
                    if (item != null && !string.IsNullOrEmpty(item.sceneGUID) && item.cellList != null)
                        perSceneCellLists[item.sceneGUID] = item.cellList;
                }
            }
        }

        internal void ReleaseRuntimeDiskBuffers()
        {
            cellBricksDataAsset?.ReleaseDiskBuffer();
            cellSharedDataAsset?.ReleaseDiskBuffer();
            cellSupportDataAsset?.ReleaseDiskBuffer();
            if (scenarios != null)
            {
                foreach (var kv in scenarios)
                {
                    kv.Value?.cellDataAsset?.ReleaseDiskBuffer();
                    kv.Value?.cellOptionalDataAsset?.ReleaseDiskBuffer();
                    kv.Value?.cellProbeOcclusionDataAsset?.ReleaseDiskBuffer();
                }
            }
        }

        void ISerializationCallbackReceiver.OnAfterDeserialize()
        {
            RebuildPerSceneCellLists();
        }

        void ISerializationCallbackReceiver.OnBeforeSerialize()
        {
            if (perSceneCellLists != null && perSceneCellLists.Count > 0)
            {
                if (m_SerializedPerSceneCellList == null)
                    m_SerializedPerSceneCellList = new List<SerializedPerSceneCellList>();
                m_SerializedPerSceneCellList.Clear();
                foreach (var kv in perSceneCellLists)
                {
                    m_SerializedPerSceneCellList.Add(new SerializedPerSceneCellList
                    {
                        sceneGUID = kv.Key,
                        cellList = kv.Value,
                    });
                }
            }
        }

        [global::System.Serializable]
        internal partial class CellCounts
        {
            public int bricksCount;
            public int chunksCount;
        }

        [global::System.Serializable]
        internal partial class PerScenarioDataInfo
        {
            public int sceneHash;
            public ProbeVolumeStreamableAsset cellDataAsset;
            public ProbeVolumeStreamableAsset cellOptionalDataAsset;
            public ProbeVolumeStreamableAsset cellProbeOcclusionDataAsset;
        }

        [global::System.Serializable]
        internal partial class ProbeLayerMask
        {
            public string name;
        }

        [global::System.Serializable]
        internal partial class SceneBakeData
        {
            public bool hasProbeVolume;
            public bool bakeScene;
            public Bounds bounds;
        }

        [global::System.Serializable]
        internal partial class SerializedPerSceneCellList
        {
            public string sceneGUID;
            public List<int> cellList;
        }
    }
}
