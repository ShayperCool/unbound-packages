#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace UnityEditor.AddressableAssets.Settings
{
    [System.Serializable]
    public partial class ProfileDataSourceSettings : UnityEngine.ScriptableObject, UnityEngine.ISerializationCallbackReceiver
    {
        [System.SerializableAttribute]
        internal partial class Environment
        {
            [UnityEngine.SerializeField]
            internal System.String id;
            [UnityEngine.SerializeField]
            internal System.String projectId;
            [UnityEngine.SerializeField]
            internal System.String projectGenesisId;
            [UnityEngine.SerializeField]
            internal System.String name;
            [UnityEngine.SerializeField]
            internal System.Boolean isDefault;
        }

        public System.Collections.Generic.List<UnityEditor.AddressableAssets.Settings.ProfileGroupType> profileGroupTypes;
        [UnityEngine.SerializeField]
        internal System.Collections.Generic.List<UnityEditor.AddressableAssets.Settings.ProfileDataSourceSettings.Environment> environments;
        [UnityEngine.SerializeField]
        internal UnityEditor.AddressableAssets.Settings.ProfileDataSourceSettings.Environment currentEnvironment;
        public ProfileDataSourceSettings() {  }
        public static System.Collections.Generic.List<UnityEditor.AddressableAssets.Settings.ProfileGroupType> CreateDefaultGroupTypes() { return default; }
        public static UnityEditor.AddressableAssets.Settings.ProfileDataSourceSettings Create(System.String path = null, System.String settingName = null) { return default; }
        public UnityEditor.AddressableAssets.Settings.ProfileGroupType FindGroupType(UnityEditor.AddressableAssets.Settings.ProfileGroupType groupType) { return default; }
        public System.Collections.Generic.List<UnityEditor.AddressableAssets.Settings.ProfileGroupType> GetGroupTypesByPrefix(System.String prefix) { return default; }
        public static UnityEditor.AddressableAssets.Settings.ProfileDataSourceSettings GetSettings(System.String path = null, System.String settingName = null) { return default; }
        void UnityEngine.ISerializationCallbackReceiver.OnAfterDeserialize() {  }
        void UnityEngine.ISerializationCallbackReceiver.OnBeforeSerialize() {  }
    }
}
