#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace UnityEditor.AddressableAssets.Build
{
    public static partial class ContentUpdateScript
    {
        public partial struct ContentUpdateContext
        {
            public System.Collections.Generic.Dictionary<System.String, System.String> BundleToInternalBundleIdMap;
            public UnityEditor.AddressableAssets.Build.AddressablesContentState ContentState;
            public System.Collections.Generic.Dictionary<System.String, UnityEditor.AddressableAssets.Build.CachedAssetState> GuidToPreviousAssetStateMap;
            public System.Collections.Generic.Dictionary<System.String, UnityEngine.AddressableAssets.ResourceLocators.ContentCatalogDataEntry> IdToCatalogDataEntryMap;
            public System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.CachedAssetState> PreviousAssetStateCarryOver;
            public UnityEditor.AddressableAssets.Build.FileRegistry Registry;
            public UnityEditor.Build.Pipeline.Interfaces.IBundleWriteData WriteData;
        }

        public static System.Func<UnityEditor.AddressableAssets.Settings.AddressableAssetGroup, System.Boolean> GroupFilterFunc;
        public static System.String PreviousContentStateFileCachePath { get; set; }
        public static UnityEditor.AddressableAssets.Build.AddressablesPlayerBuildResult BuildContentUpdate(UnityEditor.AddressableAssets.Settings.AddressableAssetSettings settings, System.String contentStateDataPath) { return default; }
        public static void CreateContentUpdateGroup(UnityEditor.AddressableAssets.Settings.AddressableAssetSettings settings, System.Collections.Generic.List<UnityEditor.AddressableAssets.Settings.AddressableAssetEntry> items, System.String groupName) {  }
        public static System.Collections.Generic.Dictionary<UnityEditor.AddressableAssets.Settings.AddressableAssetEntry, System.Collections.Generic.List<UnityEditor.AddressableAssets.Settings.AddressableAssetEntry>> GatherModifiedEntriesWithDependencies(UnityEditor.AddressableAssets.Settings.AddressableAssetSettings settings, System.String cachePath) { return default; }
        public static System.Collections.Generic.List<UnityEditor.AddressableAssets.Settings.AddressableAssetEntry> GatherModifiedEntries(UnityEditor.AddressableAssets.Settings.AddressableAssetSettings settings, System.String cacheDataPath) { return default; }
        public static System.String GetContentStateDataPath(System.Boolean browse) { return default; }
        public static System.String GetContentStateDataPath(System.Boolean browse, UnityEditor.AddressableAssets.Settings.AddressableAssetSettings settings) { return default; }
        public static UnityEditor.AddressableAssets.Build.AddressablesContentState LoadContentState(System.String contentStateDataPath) { return default; }
        public static System.Boolean SaveContentState(System.Collections.Generic.List<UnityEngine.AddressableAssets.ResourceLocators.ContentCatalogDataEntry> locations, System.Collections.Generic.Dictionary<UnityEditor.GUID, System.Collections.Generic.List<UnityEngine.AddressableAssets.ResourceLocators.ContentCatalogDataEntry>> guidToCatalogLocation, System.String path, System.Collections.Generic.List<UnityEditor.AddressableAssets.Settings.AddressableAssetEntry> entries, UnityEditor.Build.Pipeline.Interfaces.IDependencyData dependencyData, System.String playerVersion, System.String remoteCatalogPath, System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.CachedAssetState> carryOverCacheState) { return default; }
        public static System.Boolean SaveContentState(System.Collections.Generic.List<UnityEngine.AddressableAssets.ResourceLocators.ContentCatalogDataEntry> locations, System.Collections.Generic.Dictionary<UnityEditor.GUID, System.Collections.Generic.List<UnityEngine.AddressableAssets.ResourceLocators.ContentCatalogDataEntry>> guidToCatalogLocation, System.String path, System.Collections.Generic.List<UnityEditor.AddressableAssets.Settings.AddressableAssetEntry> entries, UnityEditor.Build.Pipeline.Interfaces.IDependencyData dependencyData, System.String playerVersion, System.String remoteCatalogPath, System.String typeTreeDataPath, System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.CachedAssetState> carryOverCacheState) { return default; }
        public static System.Boolean SaveContentState(System.Collections.Generic.List<UnityEngine.AddressableAssets.ResourceLocators.ContentCatalogDataEntry> locations, System.String path, System.Collections.Generic.List<UnityEditor.AddressableAssets.Settings.AddressableAssetEntry> entries, UnityEditor.Build.Pipeline.Interfaces.IDependencyData dependencyData, System.String playerVersion, System.String remoteCatalogPath) { return default; }
        public static System.Boolean SaveContentState(System.Collections.Generic.List<UnityEngine.AddressableAssets.ResourceLocators.ContentCatalogDataEntry> locations, System.String path, System.Collections.Generic.List<UnityEditor.AddressableAssets.Settings.AddressableAssetEntry> entries, UnityEditor.Build.Pipeline.Interfaces.IDependencyData dependencyData, System.String playerVersion, System.String remoteCatalogPath, System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.CachedAssetState> carryOverCacheState) { return default; }
    }
}
