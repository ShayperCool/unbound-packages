#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine.AddressableAssets.Initialization;
using UnityEngine.AddressableAssets.ResourceLocators;

namespace UnityEditor.AddressableAssets.Build.DataBuilders
{
    public partial class AddressableAssetsBuildContext : IAddressableAssetsBuildContext
    {
        public Dictionary<GUID, List<ContentCatalogDataEntry>> GuidToCatalogLocation;
        public List<AddressableAssetEntry> assetEntries;
        public Dictionary<AddressableAssetGroup, List<string>> assetGroupToBundles;
        public DateTime buildStartTime;
        public Dictionary<string, string> bundleToAssetGroup;
        public Dictionary<string, List<string>> bundleToExpandedBundleDependencies;
        public Dictionary<string, List<string>> bundleToImmediateBundleDependencies;
        public List<ContentCatalogDataEntry> locations;
        public HashSet<Type> providerTypes;
        public ResourceManagerRuntimeData runtimeData;

        internal List<AssetBundleBuild> bundleBuilds;
        internal Dictionary<string, AddressableAssetGroup> bundleToGroup;
        internal Dictionary<string, BundledAssetGroupSchema> bundleToSchema;
        internal Dictionary<string, List<AddressableAssetEntry>> bundleToEntries;
        internal HashSet<string> sceneLoadPaths;
        internal AddressablesDataBuilderInput builderInput;
        internal FileRegistry fileRegistry;

        public AddressableAssetSettings Settings { get; set; }

        public AddressableAssetsBuildContext()
        {
            GuidToCatalogLocation = new Dictionary<GUID, List<ContentCatalogDataEntry>>();
            assetEntries = new List<AddressableAssetEntry>();
            assetGroupToBundles = new Dictionary<AddressableAssetGroup, List<string>>();
            buildStartTime = DateTime.UtcNow;
            bundleToAssetGroup = new Dictionary<string, string>(StringComparer.Ordinal);
            bundleToExpandedBundleDependencies = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            bundleToImmediateBundleDependencies = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            locations = new List<ContentCatalogDataEntry>();
            providerTypes = new HashSet<Type>();
            runtimeData = new ResourceManagerRuntimeData();
            bundleBuilds = new List<AssetBundleBuild>();
            bundleToGroup = new Dictionary<string, AddressableAssetGroup>(StringComparer.Ordinal);
            bundleToSchema = new Dictionary<string, BundledAssetGroupSchema>(StringComparer.Ordinal);
            bundleToEntries = new Dictionary<string, List<AddressableAssetEntry>>(StringComparer.Ordinal);
            sceneLoadPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            fileRegistry = new FileRegistry();
        }
    }
}
