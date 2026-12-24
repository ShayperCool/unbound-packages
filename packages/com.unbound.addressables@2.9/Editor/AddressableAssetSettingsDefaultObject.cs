#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;
using UnityEngine.Serialization;

namespace UnityEditor.AddressableAssets
{
    [System.Serializable]
    public partial class AddressableAssetSettingsDefaultObject : ScriptableObject
    {
        public const string kDefaultConfigAssetName = "AddressableAssetSettings";
        public const string kDefaultConfigFolder = "Assets/AddressableAssetsData";
        public const string kDefaultConfigObjectName = "com.unity.addressableassets";

        [SerializeField]
        [FormerlySerializedAs("m_addressableAssetSettingsGuid")]
        internal string m_AddressableAssetSettingsGuid;

        private static AddressableAssetSettings s_Settings;

        public static string DefaultAssetPath => $"{kDefaultConfigFolder}/{kDefaultConfigAssetName}.asset";

        public static bool SettingsExists => Settings != null;

        public static AddressableAssetSettings Settings
        {
            get
            {
                if (s_Settings == null)
                {
                    s_Settings = ResolveProjectSettings();
                }
                return s_Settings;
            }
            set => s_Settings = value;
        }

        public AddressableAssetSettingsDefaultObject() { }

        private static AddressableAssetSettings ResolveProjectSettings()
        {
            if (EditorBuildSettings.TryGetConfigObject<AddressableAssetSettingsDefaultObject>(kDefaultConfigObjectName, out var defaultObj)
                && defaultObj != null
                && !string.IsNullOrEmpty(defaultObj.m_AddressableAssetSettingsGuid))
            {
                string guidPath = AssetDatabase.GUIDToAssetPath(defaultObj.m_AddressableAssetSettingsGuid);
                if (!string.IsNullOrEmpty(guidPath))
                {
                    var fromGuid = AssetDatabase.LoadAssetAtPath<AddressableAssetSettings>(guidPath);
                    if (fromGuid != null)
                        return fromGuid;
                }
            }

            var fromDefault = AssetDatabase.LoadAssetAtPath<AddressableAssetSettings>(DefaultAssetPath);
            if (fromDefault != null)
                return fromDefault;

            var foundGuids = AssetDatabase.FindAssets("t:AddressableAssetSettings");
            if (foundGuids != null)
            {
                for (int i = 0; i < foundGuids.Length; i++)
                {
                    string p = AssetDatabase.GUIDToAssetPath(foundGuids[i]);
                    if (string.IsNullOrEmpty(p))
                        continue;
                    var loaded = AssetDatabase.LoadAssetAtPath<AddressableAssetSettings>(p);
                    if (loaded != null)
                        return loaded;
                }
            }

            return null;
        }

        public static AddressableAssetSettings GetSettings(bool create)
        {
            if (Settings == null && create)
            {
                Settings = AddressableAssetSettings.Create(kDefaultConfigFolder, kDefaultConfigAssetName, true, true);
            }
            return Settings;
        }
    }
}
