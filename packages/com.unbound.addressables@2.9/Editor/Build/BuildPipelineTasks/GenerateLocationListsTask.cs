#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.AddressableAssets.Build.DataBuilders;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline;
using UnityEditor.Build.Pipeline.Injector;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEngine.AddressableAssets.ResourceLocators;
using UnityEngine.ResourceManagement.ResourceProviders;

namespace UnityEditor.AddressableAssets.Build.BuildPipelineTasks
{
    public partial class GenerateLocationListsTask : IBuildTask
    {
        public partial struct Input
        {
            public List<AddressableAssetEntry> AddressableAssetEntries;
            public Dictionary<GUID, AssetLoadInfo> AssetToAssetInfo;
            public Dictionary<GUID, List<string>> AssetToFiles;
            public Dictionary<string, string> BundleToAssetGroup;
            public Dictionary<string, string> FileToBundle;
            public IBuildLogger Logger;
            public AddressableAssetSettings Settings;
            public BuildTarget Target;
        }

        public partial struct Output
        {
            public Dictionary<AddressableAssetGroup, List<string>> AssetGroupToBundles;
            public Dictionary<string, List<string>> BundleToExpandedBundleDependencies;
            public Dictionary<string, List<string>> BundleToImmediateBundleDependencies;
            public List<ContentCatalogDataEntry> Locations;
            public HashSet<Type> ProviderTypes;
        }

        [InjectContext(ContextUsage.In, true)]
        private IBuildParameters m_Parameters;

        [InjectContext(ContextUsage.In, true)]
        private IDependencyData m_DependencyData;

        [InjectContext(ContextUsage.In, true)]
        private IBundleWriteData m_WriteData;

        [InjectContext(ContextUsage.InOut, true)]
        private IAddressableAssetsBuildContext m_AddressablesContext;

        [InjectContext(ContextUsage.In, true)]
        private IBuildLogger m_Logger;

        public int Version => 1;

        public GenerateLocationListsTask()
        {
        }

        public static Output ProcessInput(Input input)
        {
            var output = new Output
            {
                AssetGroupToBundles = new Dictionary<AddressableAssetGroup, List<string>>(),
                BundleToExpandedBundleDependencies = new Dictionary<string, List<string>>(StringComparer.Ordinal),
                BundleToImmediateBundleDependencies = new Dictionary<string, List<string>>(StringComparer.Ordinal),
                Locations = new List<ContentCatalogDataEntry>(),
                ProviderTypes = new HashSet<Type>()
            };

            if (input.AddressableAssetEntries == null)
                return output;

            var groupsByGuid = new Dictionary<string, AddressableAssetGroup>(StringComparer.Ordinal);
            if (input.Settings?.groups != null)
            {
                for (int i = 0; i < input.Settings.groups.Count; i++)
                {
                    var g = input.Settings.groups[i];
                    if (g != null && !string.IsNullOrEmpty(g.Guid))
                        groupsByGuid[g.Guid] = g;
                }
            }

            if (input.BundleToAssetGroup != null)
            {
                foreach (var kvp in input.BundleToAssetGroup)
                {
                    if (!string.IsNullOrEmpty(kvp.Value) && groupsByGuid.TryGetValue(kvp.Value, out var grp))
                    {
                        if (!output.AssetGroupToBundles.TryGetValue(grp, out var bList))
                        {
                            bList = new List<string>();
                            output.AssetGroupToBundles[grp] = bList;
                        }
                        if (!bList.Contains(kvp.Key))
                            bList.Add(kvp.Key);
                    }
                }
            }

            string defaultAssetProvider = typeof(BundledAssetProvider).FullName;
            output.ProviderTypes.Add(typeof(BundledAssetProvider));
            output.ProviderTypes.Add(typeof(AssetBundleProvider));

            var sceneLoadPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var assetLoadPathsByBundle = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

            for (int i = 0; i < input.AddressableAssetEntries.Count; i++)
            {
                var entry = input.AddressableAssetEntries[i];
                if (entry == null)
                    continue;

                var grp = entry.parentGroup;
                var schema = grp?.GetSchema<BundledAssetGroupSchema>();
                bool includeAddr = schema == null || schema.IncludeAddressInCatalog;
                bool includeGuid = schema == null || schema.IncludeGUIDInCatalog;
                bool includeLabels = schema == null || schema.IncludeLabelsInCatalog;
                string providerId = schema != null ? schema.GetAssetCachedProviderId() : defaultAssetProvider;

                var deps = new List<object>();
                if (!string.IsNullOrEmpty(entry.BundleFileId))
                {
                    deps.Add(entry.BundleFileId);
                }
                else if (input.AssetToFiles != null && input.FileToBundle != null
                    && GUID.TryParse(entry.guid, out var parsedGuid)
                    && input.AssetToFiles.TryGetValue(parsedGuid, out var files))
                {
                    for (int f = 0; f < files.Count; f++)
                    {
                        if (input.FileToBundle.TryGetValue(files[f], out var bName) && !deps.Contains(bName))
                            deps.Add(bName);
                    }
                }

                HashSet<string> otherLoadPaths;
                if (entry.IsScene)
                {
                    otherLoadPaths = sceneLoadPaths;
                }
                else
                {
                    string bundleKey = !string.IsNullOrEmpty(entry.BundleFileId)
                        ? entry.BundleFileId
                        : (deps.Count > 0 ? deps[0]?.ToString() ?? string.Empty : string.Empty);
                    if (!assetLoadPathsByBundle.TryGetValue(bundleKey, out otherLoadPaths))
                    {
                        otherLoadPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        assetLoadPathsByBundle[bundleKey] = otherLoadPaths;
                    }
                }

                entry.CreateCatalogEntries(
                    output.Locations,
                    isBundled: true,
                    providerId,
                    deps,
                    null,
                    input.AssetToAssetInfo,
                    output.ProviderTypes,
                    includeAddr,
                    includeGuid,
                    includeLabels,
                    otherLoadPaths);
            }

            return output;
        }

        public ReturnCode Run()
        {
            var aaContext = m_AddressablesContext as AddressableAssetsBuildContext;
            if (aaContext == null)
                return ReturnCode.SuccessNotRun;

            var input = new Input
            {
                AddressableAssetEntries = aaContext.assetEntries,
                AssetToAssetInfo = m_DependencyData?.AssetInfo,
                AssetToFiles = m_WriteData?.AssetToFiles,
                BundleToAssetGroup = aaContext.bundleToAssetGroup,
                FileToBundle = m_WriteData?.FileToBundle,
                Logger = m_Logger,
                Settings = aaContext.Settings,
                Target = m_Parameters != null ? m_Parameters.Target : EditorUserBuildSettings.activeBuildTarget
            };

            var output = ProcessInput(input);
            if (output.Locations != null)
                aaContext.locations.AddRange(output.Locations);
            if (output.ProviderTypes != null)
            {
                foreach (var pt in output.ProviderTypes)
                    aaContext.providerTypes.Add(pt);
            }
            return ReturnCode.Success;
        }
    }
}
