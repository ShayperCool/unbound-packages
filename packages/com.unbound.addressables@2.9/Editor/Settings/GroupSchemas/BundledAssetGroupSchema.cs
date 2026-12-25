#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.ResourceManagement.Util;
using UnityEngine.Serialization;

namespace UnityEditor.AddressableAssets.Settings.GroupSchemas
{
    [DisplayName("Content Packing & Loading")]
    [Serializable]
    public partial class BundledAssetGroupSchema : AddressableAssetGroupSchema, ISerializationCallbackReceiver
    {
        public enum AssetNamingMode
        {
            FullPath = 0,
            Filename = 1,
            GUID = 2,
            Dynamic = 3,
        }

        public enum BundleCompressionMode
        {
            Uncompressed = 0,
            LZ4 = 1,
            LZMA = 2,
        }

        public enum BundleInternalIdMode
        {
            GroupGuid = 0,
            GroupGuidProjectIdHash = 1,
            GroupGuidProjectIdEntriesHash = 2,
        }

        public enum BundleNamingStyle
        {
            AppendHash = 0,
            NoHash = 1,
            OnlyHash = 2,
            FileNameHash = 3,
        }

        public enum BundlePackingMode
        {
            PackTogether = 0,
            PackSeparately = 1,
            PackTogetherByLabel = 2,
        }

        public enum CacheClearBehavior
        {
            ClearWhenSpaceIsNeededInCache = 0,
            ClearWhenWhenNewVersionLoaded = 1,
        }

        public partial struct DefaultSchemaSettings
        {
            public CacheClearBehavior assetBundledCacheClearBehavior;
            public BundleNamingStyle bundleNaming;
            public BundleCompressionMode compression;
            public bool stripDownloadOptions;
            public bool useAssetBundleCache;
            public bool useAssetBundleCrc;
            public bool useAssetBundleCrcForCachedBundles;
        }

        public enum DefaultSchemaSettingsBuildTargetGroup
        {
            Default = 0,
            StandaloneWindows = 1,
            iOS = 4,
            Android = 7,
            WebGL = 13,
        }

        [SerializeField]
        internal BundleInternalIdMode m_InternalBundleIdMode = BundleInternalIdMode.GroupGuidProjectIdHash;
        [SerializeField]
        internal BundleCompressionMode m_Compression = BundleCompressionMode.LZ4;
        [SerializeField]
        internal bool m_IncludeAddressInCatalog = true;
        [SerializeField]
        internal bool m_IncludeGUIDInCatalog = true;
        [SerializeField]
        internal bool m_IncludeLabelsInCatalog = true;
        [SerializeField]
        internal AssetNamingMode m_InternalIdNamingMode = AssetNamingMode.FullPath;
        [SerializeField]
        internal CacheClearBehavior m_CacheClearBehavior = CacheClearBehavior.ClearWhenSpaceIsNeededInCache;
        [SerializeField]
        [FormerlySerializedAs("m_includeInBuild")]
        internal bool m_IncludeInBuild = true;
        [SerializeField]
        internal SerializedType m_BundledAssetProviderType;
        [SerializeField]
        internal bool m_StripDownloadOptions;
        [SerializeField]
        internal bool m_ForceUniqueProvider;
        [SerializeField]
        [FormerlySerializedAs("m_useAssetBundleCache")]
        internal bool m_UseAssetBundleCache = true;
        [SerializeField]
        internal bool m_UseAssetBundleCrc = true;
        [SerializeField]
        internal bool m_UseAssetBundleCrcForCachedBundles;
        [SerializeField]
        internal bool m_UseUWRForLocalBundles;
        [SerializeField]
        [FormerlySerializedAs("m_timeout")]
        internal int m_Timeout;
        [SerializeField]
        [FormerlySerializedAs("m_chunkedTransfer")]
        internal bool m_ChunkedTransfer;
        [SerializeField]
        [FormerlySerializedAs("m_redirectLimit")]
        internal int m_RedirectLimit = -1;
        [SerializeField]
        [FormerlySerializedAs("m_retryCount")]
        internal int m_RetryCount;
        [SerializeField]
        [FormerlySerializedAs("m_buildPath")]
        internal ProfileValueReference m_BuildPath = new ProfileValueReference();
        [SerializeField]
        [FormerlySerializedAs("m_loadPath")]
        internal ProfileValueReference m_LoadPath = new ProfileValueReference();
        [SerializeField]
        [FormerlySerializedAs("m_bundleMode")]
        internal BundlePackingMode m_BundleMode = BundlePackingMode.PackTogether;
        [SerializeField]
        [FormerlySerializedAs("m_assetBundleProviderType")]
        internal SerializedType m_AssetBundleProviderType;
        [SerializeField]
        internal bool m_UseDefaultSchemaSettings;
        [SerializeField]
        internal int m_SelectedPathPairIndex;
        [SerializeField]
        internal BundleNamingStyle m_BundleNaming = BundleNamingStyle.AppendHash;
        [SerializeField]
        internal AssetLoadMode m_AssetLoadMode = AssetLoadMode.RequestedAssetAndDependencies;

        public SerializedType AssetBundleProviderType { get => m_AssetBundleProviderType; set { m_AssetBundleProviderType = value; SetDirty(true); } }
        public CacheClearBehavior AssetBundledCacheClearBehavior { get => m_CacheClearBehavior; set { m_CacheClearBehavior = value; SetDirty(true); } }
        public AssetLoadMode AssetLoadMode { get => m_AssetLoadMode; set { m_AssetLoadMode = value; SetDirty(true); } }
        public ProfileValueReference BuildPath => m_BuildPath;
        public BundlePackingMode BundleMode { get => m_BundleMode; set { m_BundleMode = value; SetDirty(true); } }
        public BundleNamingStyle BundleNaming { get => m_BundleNaming; set { m_BundleNaming = value; SetDirty(true); } }
        public SerializedType BundledAssetProviderType { get => m_BundledAssetProviderType; set { m_BundledAssetProviderType = value; SetDirty(true); } }
        public bool ChunkedTransfer { get => m_ChunkedTransfer; set { m_ChunkedTransfer = value; SetDirty(true); } }
        public BundleCompressionMode Compression { get => m_Compression; set { m_Compression = value; SetDirty(true); } }
        public bool ForceUniqueProvider { get => m_ForceUniqueProvider; set { m_ForceUniqueProvider = value; SetDirty(true); } }
        public bool IncludeAddressInCatalog { get => m_IncludeAddressInCatalog; set { m_IncludeAddressInCatalog = value; SetDirty(true); } }
        public bool IncludeGUIDInCatalog { get => m_IncludeGUIDInCatalog; set { m_IncludeGUIDInCatalog = value; SetDirty(true); } }
        public bool IncludeInBuild { get => m_IncludeInBuild; set { m_IncludeInBuild = value; SetDirty(true); } }
        public bool IncludeLabelsInCatalog { get => m_IncludeLabelsInCatalog; set { m_IncludeLabelsInCatalog = value; SetDirty(true); } }
        public BundleInternalIdMode InternalBundleIdMode { get => m_InternalBundleIdMode; set { m_InternalBundleIdMode = value; SetDirty(true); } }
        public AssetNamingMode InternalIdNamingMode { get => m_InternalIdNamingMode; set { m_InternalIdNamingMode = value; SetDirty(true); } }
        public ProfileValueReference LoadPath => m_LoadPath;
        public int RedirectLimit { get => m_RedirectLimit; set { m_RedirectLimit = value; SetDirty(true); } }
        public int RetryCount { get => m_RetryCount; set { m_RetryCount = value; SetDirty(true); } }
        public int SelectedPathPairIndex { get => m_SelectedPathPairIndex; set { m_SelectedPathPairIndex = value; SetDirty(true); } }
        public bool StripDownloadOptions { get => m_StripDownloadOptions; set { m_StripDownloadOptions = value; SetDirty(true); } }
        public int Timeout { get => m_Timeout; set { m_Timeout = value; SetDirty(true); } }
        public bool UseAssetBundleCache { get => m_UseAssetBundleCache; set { m_UseAssetBundleCache = value; SetDirty(true); } }
        public bool UseAssetBundleCrc { get => m_UseAssetBundleCrc; set { m_UseAssetBundleCrc = value; SetDirty(true); } }
        public bool UseAssetBundleCrcForCachedBundles { get => m_UseAssetBundleCrcForCachedBundles; set { m_UseAssetBundleCrcForCachedBundles = value; SetDirty(true); } }
        public bool UseDefaultSchemaSettings { get => m_UseDefaultSchemaSettings; set { m_UseDefaultSchemaSettings = value; SetDirty(true); } }
        public bool UseUnityWebRequestForLocalBundles { get => m_UseUWRForLocalBundles; set { m_UseUWRForLocalBundles = value; SetDirty(true); } }

        public BundledAssetGroupSchema()
        {
            m_BundledAssetProviderType = new SerializedType { Value = typeof(BundledAssetProvider) };
            m_AssetBundleProviderType = new SerializedType { Value = typeof(AssetBundleProvider) };
        }

        public Dictionary<DefaultSchemaSettingsBuildTargetGroup, DefaultSchemaSettings[]> CreateDefaultSchemaSettings()
        {
            var localDefault = new DefaultSchemaSettings
            {
                compression = BundleCompressionMode.LZ4,
                bundleNaming = BundleNamingStyle.AppendHash,
                useAssetBundleCache = false,
                useAssetBundleCrc = false,
                useAssetBundleCrcForCachedBundles = false,
                stripDownloadOptions = true,
                assetBundledCacheClearBehavior = CacheClearBehavior.ClearWhenSpaceIsNeededInCache
            };
            var remoteDefault = new DefaultSchemaSettings
            {
                compression = BundleCompressionMode.LZ4,
                bundleNaming = BundleNamingStyle.AppendHash,
                useAssetBundleCache = true,
                useAssetBundleCrc = true,
                useAssetBundleCrcForCachedBundles = false,
                stripDownloadOptions = false,
                assetBundledCacheClearBehavior = CacheClearBehavior.ClearWhenSpaceIsNeededInCache
            };
            var pair = new[] { localDefault, remoteDefault };
            return new Dictionary<DefaultSchemaSettingsBuildTargetGroup, DefaultSchemaSettings[]>
            {
                { DefaultSchemaSettingsBuildTargetGroup.Default, pair },
                { DefaultSchemaSettingsBuildTargetGroup.StandaloneWindows, pair },
                { DefaultSchemaSettingsBuildTargetGroup.iOS, pair },
                { DefaultSchemaSettingsBuildTargetGroup.Android, pair },
                { DefaultSchemaSettingsBuildTargetGroup.WebGL, pair },
            };
        }

        public string GetAssetCachedProviderId()
        {
            var baseId = m_BundledAssetProviderType.Value != null ? m_BundledAssetProviderType.Value.FullName : typeof(BundledAssetProvider).FullName;
            return m_ForceUniqueProvider && Group != null ? $"{baseId} - {Group.Name}" : baseId;
        }

        internal string GetAssetLoadPath(AddressableAssetEntry entry, HashSet<string> otherLoadPaths = null)
        {
            return GetAssetLoadPath(m_InternalIdNamingMode, entry, otherLoadPaths);
        }

        internal static string GetAssetLoadPath(AssetNamingMode namingMode, AddressableAssetEntry entry, HashSet<string> otherLoadPaths = null)
        {
            if (entry == null)
                return string.Empty;

            string assetPath = entry.AssetPath;
            string fallback = !string.IsNullOrEmpty(assetPath) ? assetPath : (entry.address ?? entry.guid ?? string.Empty);

            switch (namingMode)
            {
                case AssetNamingMode.Filename:
                {
                    string fileName = !string.IsNullOrEmpty(assetPath) ? Path.GetFileName(assetPath) : fallback;
                    if (string.IsNullOrEmpty(fileName))
                        fileName = fallback;
                    return ReserveUniqueLoadPath(fileName, fallback, entry.guid, otherLoadPaths);
                }

                case AssetNamingMode.GUID:
                {
                    string id = !string.IsNullOrEmpty(entry.guid) ? entry.guid : fallback;
                    return ReserveUniqueLoadPath(id, fallback, null, otherLoadPaths);
                }

                case AssetNamingMode.Dynamic:
                {
                    string guid = entry.guid;
                    if (string.IsNullOrEmpty(guid))
                        return ReserveUniqueLoadPath(fallback, null, null, otherLoadPaths);
                    if (otherLoadPaths == null)
                        return guid;
                    for (int len = 1; len <= guid.Length; len++)
                    {
                        string prefix = guid.Substring(0, len);
                        if (otherLoadPaths.Add(prefix))
                            return prefix;
                    }
                    return ReserveUniqueLoadPath(fallback, guid, null, otherLoadPaths);
                }

                case AssetNamingMode.FullPath:
                default:
                    return ReserveUniqueLoadPath(fallback, entry.guid, null, otherLoadPaths);
            }
        }

        private static string ReserveUniqueLoadPath(string primary, string secondary, string tertiary, HashSet<string> otherLoadPaths)
        {
            if (otherLoadPaths == null)
                return primary;
            if (otherLoadPaths.Add(primary))
                return primary;
            if (!string.IsNullOrEmpty(secondary) && otherLoadPaths.Add(secondary))
                return secondary;
            if (!string.IsNullOrEmpty(tertiary) && otherLoadPaths.Add(tertiary))
                return tertiary;

            int suffix = 1;
            string candidate = $"{primary}_{suffix}";
            while (!otherLoadPaths.Add(candidate))
            {
                suffix++;
                candidate = $"{primary}_{suffix}";
            }
            return candidate;
        }

        public virtual BuildCompression GetBuildCompressionForBundle(string bundleId)
        {
            switch (m_Compression)
            {
                case BundleCompressionMode.Uncompressed:
                    return BuildCompression.Uncompressed;
                case BundleCompressionMode.LZMA:
                    return BuildCompression.LZMA;
                default:
                    return BuildCompression.LZ4;
            }
        }

        public string GetBundleCachedProviderId()
        {
            var baseId = m_AssetBundleProviderType.Value != null ? m_AssetBundleProviderType.Value.FullName : typeof(AssetBundleProvider).FullName;
            return m_ForceUniqueProvider && Group != null ? $"{baseId} - {Group.Name}" : baseId;
        }

        public DefaultSchemaSettingsBuildTargetGroup GetDefaultSchemaSettingsBuildTargetGroup(BuildTarget buildTarget)
        {
            switch (buildTarget)
            {
                case BuildTarget.StandaloneWindows:
                case BuildTarget.StandaloneWindows64:
                    return DefaultSchemaSettingsBuildTargetGroup.StandaloneWindows;
                case BuildTarget.iOS:
                    return DefaultSchemaSettingsBuildTargetGroup.iOS;
                case BuildTarget.Android:
                    return DefaultSchemaSettingsBuildTargetGroup.Android;
                case BuildTarget.WebGL:
                    return DefaultSchemaSettingsBuildTargetGroup.WebGL;
                default:
                    return DefaultSchemaSettingsBuildTargetGroup.Default;
            }
        }

        public DefaultSchemaSettings GetDefaultSchemaSettings()
        {
            var map = CreateDefaultSchemaSettings();
            var group = GetDefaultSchemaSettingsBuildTargetGroup(EditorUserBuildSettings.activeBuildTarget);
            if (map.TryGetValue(group, out var arr) && arr.Length > 0)
                return arr[Math.Clamp(m_SelectedPathPairIndex, 0, arr.Length - 1)];
            return map[DefaultSchemaSettingsBuildTargetGroup.Default][0];
        }

        public void OnAfterDeserialize()
        {
            if (m_BuildPath == null)
                m_BuildPath = new ProfileValueReference();
            if (m_LoadPath == null)
                m_LoadPath = new ProfileValueReference();
        }

        public void OnBeforeSerialize() { }

        public override void OnGUIMultiple(List<AddressableAssetGroupSchema> otherSchemas) { }
        public override void OnGUI() { }
        protected override void OnSetGroup(AddressableAssetGroup group) { }
        public override void ShowAllProperties() { }
    }
}
