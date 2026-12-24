#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace UnityEditor.AddressableAssets.Build
{
    [System.SerializableAttribute]
    public partial class SceneManagerState
    {
        [System.SerializableAttribute]
        internal partial class EbsSceneState
        {
            [UnityEngine.SerializeField]
            [UnityEngine.Serialization.FormerlySerializedAs("m_guid")]
            internal System.String guid;
            [UnityEngine.SerializeField]
            [UnityEngine.Serialization.FormerlySerializedAs("m_enabled")]
            internal System.Boolean enabled;
        }

        [System.SerializableAttribute]
        internal partial class SceneState
        {
            [UnityEngine.SerializeField]
            [UnityEngine.Serialization.FormerlySerializedAs("m_isActive")]
            internal System.Boolean isActive;
            [UnityEngine.SerializeField]
            [UnityEngine.Serialization.FormerlySerializedAs("m_isLoaded")]
            internal System.Boolean isLoaded;
            [UnityEngine.SerializeField]
            [UnityEngine.Serialization.FormerlySerializedAs("m_path")]
            internal System.String path;
        }

        [UnityEngine.SerializeField]
        internal UnityEditor.AddressableAssets.Build.SceneManagerState.SceneState[] openSceneState;
        [UnityEngine.SerializeField]
        internal UnityEditor.AddressableAssets.Build.SceneManagerState.EbsSceneState[] editorBuildSettingsSceneState;
        public SceneManagerState() {  }
        public static void AddScenesForPlayMode(System.Collections.Generic.List<UnityEditor.EditorBuildSettingsScene> playModeScenes) {  }
        public static void Record(System.String path = "") {  }
        public static void Restore(System.String path = "", System.Boolean restoreSceneManagerSetup = false) {  }
    }
}
