// Clean-room ProbeVolumePerSceneData registering scene baking sets with ProbeReferenceVolume.
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.Rendering
{
    [global::UnityEngine.ExecuteAlways]
    [global::System.Serializable]
    public partial class ProbeVolumePerSceneData : global::UnityEngine.MonoBehaviour
    {
        [global::UnityEngine.Serialization.FormerlySerializedAs("bakingSet")]
        [global::UnityEngine.SerializeField]
        internal ProbeVolumeBakingSet serializedBakingSet;
        [global::UnityEngine.SerializeField]
        internal string sceneGUID;
        [global::UnityEngine.Serialization.FormerlySerializedAs("asset")]
        [global::UnityEngine.SerializeField]
        internal ObsoleteProbeVolumeAsset obsoleteAsset;
        [global::UnityEngine.Serialization.FormerlySerializedAs("cellSharedDataAsset")]
        [global::UnityEngine.SerializeField]
        internal TextAsset obsoleteCellSharedDataAsset;
        [global::UnityEngine.Serialization.FormerlySerializedAs("cellSupportDataAsset")]
        [global::UnityEngine.SerializeField]
        internal TextAsset obsoleteCellSupportDataAsset;
        [global::UnityEngine.Serialization.FormerlySerializedAs("serializedScenarios")]
        [global::UnityEngine.SerializeField]
        private List<ObsoleteSerializablePerScenarioDataItem> obsoleteSerializedScenarios;

        public ProbeVolumePerSceneData() { }

        public ProbeVolumeBakingSet bakingSet => serializedBakingSet;

        private void OnEnable()
        {
            ProbeReferenceVolume.instance.RegisterPerSceneData(this);
        }

        private void OnDisable()
        {
            ProbeReferenceVolume.instance.UnregisterPerSceneData(this);
        }

        private void OnDestroy()
        {
            ProbeReferenceVolume.instance.UnregisterPerSceneData(this);
        }

        [global::System.Serializable]
        internal partial class ObsoletePerScenarioData
        {
            public int sceneHash;
            public TextAsset cellDataAsset;
            public TextAsset cellOptionalDataAsset;
        }

        [global::System.Serializable]
        internal partial class ObsoleteSerializablePerScenarioDataItem
        {
            public string scenario;
            public ObsoletePerScenarioData data;
        }
    }
}
