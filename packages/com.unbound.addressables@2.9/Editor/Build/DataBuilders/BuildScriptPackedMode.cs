#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.AddressableAssets.Build.BuildPipelineTasks;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEditor.Build.Pipeline;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEditor.Build.Pipeline.Utilities;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.AddressableAssets.Initialization;
using UnityEngine.AddressableAssets.ResourceLocators;
using UnityEngine.AddressableAssets.ResourceProviders;
using UnityEngine.Build.Pipeline;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.ResourceManagement.Util;

namespace UnityEditor.AddressableAssets.Build.DataBuilders
{
    [CreateAssetMenu(fileName = "BuildScriptPacked.asset", menuName = "Addressables/Content Builders/Default Build Script")]
    [Serializable]
    public partial class BuildScriptPackedMode : BuildScriptBase
    {
        public const string kTypeTreeDataExtension = ".typetreedata";
        public const string kTypeTreeDataFileName = "AssetBundle.typetreedata";

        public override string Name => "Default Build Script";

        public BuildScriptPackedMode()
        {
        }

        public override bool CanBuildData<T>()
        {
            return typeof(T).IsAssignableFrom(typeof(AddressablesPlayerBuildResult));
        }

        public override void ClearCachedData()
        {
            TryDeleteDirectory(Addressables.BuildPath);
            TryDeleteDirectory(Path.Combine(Addressables.LibraryPath, "sbp_temp"));
        }

        public override bool IsDataBuilt()
        {
            string settingsPath = Path.Combine(Addressables.BuildPath, "settings.json");
            return File.Exists(settingsPath);
        }

        protected override TResult BuildDataImplementation<TResult>(AddressablesDataBuilderInput builderInput)
        {
            var settings = builderInput?.AddressableSettings ?? AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
            {
                return AddressableAssetBuildResult.CreateResult<TResult>(
                    string.Empty,
                    0,
                    "AddressableAssetSettings is null.");
            }

            if (builderInput == null)
                builderInput = new AddressablesDataBuilderInput(settings);

            var aaContext = new AddressableAssetsBuildContext
            {
                Settings = settings,
                buildStartTime = DateTime.UtcNow,
                builderInput = builderInput,
                fileRegistry = builderInput.Registry
            };

            return DoBuild<TResult>(builderInput, aaContext);
        }

        protected virtual string ConstructAssetBundleName(
            AddressableAssetGroup assetGroup,
            BundledAssetGroupSchema schema,
            BundleDetails info,
            string assetBundleName)
        {
            var namingStyle = schema != null ? schema.BundleNaming : BundledAssetGroupSchema.BundleNamingStyle.AppendHash;
            string hashStr = info.Hash.ToString();
            return BuildUtility.GetNameWithHashNaming(namingStyle, hashStr, assetBundleName);
        }

        public static List<AddressableAssetEntry> PrepGroupBundlePacking(
            AddressableAssetGroup assetGroup,
            List<AssetBundleBuild> bundleInputDefs,
            BundledAssetGroupSchema schema,
            Func<AddressableAssetEntry, bool> entryFilter = null)
        {
            return PrepGroupBundlePacking(assetGroup, bundleInputDefs, schema, entryFilter, null);
        }

        internal static List<AddressableAssetEntry> PrepGroupBundlePacking(
            AddressableAssetGroup assetGroup,
            List<AssetBundleBuild> bundleInputDefs,
            BundledAssetGroupSchema schema,
            Func<AddressableAssetEntry, bool> entryFilter,
            HashSet<string> sharedSceneLoadPaths)
        {
            var packedEntries = new List<AddressableAssetEntry>();
            if (assetGroup == null || bundleInputDefs == null)
                return packedEntries;

            var gathered = new List<AddressableAssetEntry>();
            assetGroup.GatherAllAssets(gathered, includeSelf: true, recurseAll: true, includeSubObjects: false, entryFilter: entryFilter);

            var regularEntries = new List<AddressableAssetEntry>();
            var sceneEntries = new List<AddressableAssetEntry>();
            var seenEntriesByGuid = new Dictionary<string, (List<AddressableAssetEntry> list, int index)>(StringComparer.Ordinal);
            var clonedGuids = new HashSet<string>(StringComparer.Ordinal);

            for (int i = 0; i < gathered.Count; i++)
            {
                var entry = gathered[i];
                if (entry == null || string.IsNullOrEmpty(entry.guid))
                    continue;
                string assetPath = entry.AssetPath;
                if (string.IsNullOrEmpty(assetPath) || AssetDatabase.IsValidFolder(assetPath))
                    continue;
                if (assetPath.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)
                    || assetPath.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)
                    || assetPath.EndsWith(".asmdef", StringComparison.OrdinalIgnoreCase)
                    || assetPath.EndsWith(".asmref", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                if (seenEntriesByGuid.TryGetValue(entry.guid, out var existingSlot))
                {
                    if (entry.labels != null && entry.labels.Count > 0)
                    {
                        var existingEntry = existingSlot.list[existingSlot.index];
                        bool hasNewLabel = false;
                        foreach (var label in entry.labels)
                        {
                            if (!existingEntry.labels.Contains(label))
                            {
                                hasNewLabel = true;
                                break;
                            }
                        }
                        if (hasNewLabel)
                        {
                            if (clonedGuids.Add(entry.guid))
                            {
                                existingEntry = CloneEntryForPacking(existingEntry);
                                existingSlot.list[existingSlot.index] = existingEntry;
                            }
                            foreach (var label in entry.labels)
                                existingEntry.labels.Add(label);
                            existingEntry.OnBeforeSerialize();
                        }
                    }
                    continue;
                }

                var targetList = entry.IsScene ? sceneEntries : regularEntries;
                seenEntriesByGuid[entry.guid] = (targetList, targetList.Count);
                targetList.Add(entry);
            }

            string groupSlug = SanitizeBundleSlug(assetGroup.Name);
            var mode = schema != null ? schema.BundleMode : BundledAssetGroupSchema.BundlePackingMode.PackTogether;
            var usedBundleNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < bundleInputDefs.Count; i++)
            {
                if (!string.IsNullOrEmpty(bundleInputDefs[i].assetBundleName))
                    usedBundleNames.Add(bundleInputDefs[i].assetBundleName);
            }

            PackEntryBuckets(regularEntries, groupSlug + "_assets", mode, bundleInputDefs, packedEntries, usedBundleNames, isSceneBucket: false, sharedSceneLoadPaths: null);
            PackEntryBuckets(sceneEntries, groupSlug + "_scenes", mode, bundleInputDefs, packedEntries, usedBundleNames, isSceneBucket: true, sharedSceneLoadPaths: sharedSceneLoadPaths ?? new HashSet<string>(StringComparer.OrdinalIgnoreCase));

            return packedEntries;
        }

        private static AddressableAssetEntry CloneEntryForPacking(AddressableAssetEntry source)
        {
            var clone = new AddressableAssetEntry(source.guid, source.address, source.parentGroup, source.ReadOnly)
            {
                FlaggedDuringContentUpdateRestriction = source.FlaggedDuringContentUpdateRestriction,
                BundleFileId = source.BundleFileId,
                IsFolder = source.IsFolder,
                IsSubAsset = source.IsSubAsset,
                ParentEntry = source.ParentEntry,
                SubAssets = source.SubAssets
            };
            if (source.labels != null)
            {
                foreach (var label in source.labels)
                    clone.labels.Add(label);
            }
            clone.OnBeforeSerialize();
            return clone;
        }

        private static void PackEntryBuckets(
            List<AddressableAssetEntry> entries,
            string prefix,
            BundledAssetGroupSchema.BundlePackingMode mode,
            List<AssetBundleBuild> bundleInputDefs,
            List<AddressableAssetEntry> packedEntries,
            HashSet<string> usedBundleNames,
            bool isSceneBucket,
            HashSet<string> sharedSceneLoadPaths)
        {
            if (entries.Count == 0)
                return;

            var buckets = new Dictionary<string, List<AddressableAssetEntry>>(StringComparer.Ordinal);
            var bucketOrder = new List<string>();

            switch (mode)
            {
                case BundledAssetGroupSchema.BundlePackingMode.PackSeparately:
                    for (int i = 0; i < entries.Count; i++)
                    {
                        var e = entries[i];
                        string assetSlug = SanitizeBundleSlug(Path.GetFileNameWithoutExtension(e.AssetPath));
                        string bName = MakeUniqueBundleName($"{prefix}_{assetSlug}.bundle", e.guid, usedBundleNames);
                        buckets[bName] = new List<AddressableAssetEntry>(1) { e };
                        bucketOrder.Add(bName);
                    }
                    break;

                case BundledAssetGroupSchema.BundlePackingMode.PackTogetherByLabel:
                    var byLabelKey = new Dictionary<string, List<AddressableAssetEntry>>(StringComparer.Ordinal);
                    var labelOrder = new List<string>();
                    for (int i = 0; i < entries.Count; i++)
                    {
                        var e = entries[i];
                        string labelKey = BuildLabelBucketKey(e.labels);
                        if (!byLabelKey.TryGetValue(labelKey, out var list))
                        {
                            list = new List<AddressableAssetEntry>();
                            byLabelKey[labelKey] = list;
                            labelOrder.Add(labelKey);
                        }
                        list.Add(e);
                    }
                    for (int i = 0; i < labelOrder.Count; i++)
                    {
                        string lKey = labelOrder[i];
                        var list = byLabelKey[lKey];
                        string labelSlug = string.IsNullOrEmpty(lKey) ? "all" : SanitizeBundleSlug(lKey);
                        string bName = MakeUniqueBundleName($"{prefix}_{labelSlug}.bundle", lKey, usedBundleNames);
                        buckets[bName] = list;
                        bucketOrder.Add(bName);
                    }
                    break;

                case BundledAssetGroupSchema.BundlePackingMode.PackTogether:
                default:
                    string allName = MakeUniqueBundleName($"{prefix}_all.bundle", prefix, usedBundleNames);
                    buckets[allName] = entries;
                    bucketOrder.Add(allName);
                    break;
            }

            for (int b = 0; b < bucketOrder.Count; b++)
            {
                string bundleName = bucketOrder[b];
                var list = buckets[bundleName];
                if (list == null || list.Count == 0)
                    continue;

                var assetNames = new string[list.Count];
                var addressableNames = new string[list.Count];
                var bundleLoadPaths = isSceneBucket
                    ? sharedSceneLoadPaths
                    : new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < list.Count; i++)
                {
                    string path = list[i].AssetPath;
                    assetNames[i] = path;
                    addressableNames[i] = list[i].GetAssetLoadPath(true, bundleLoadPaths);
                    list[i].BundleFileId = bundleName;
                    packedEntries.Add(list[i]);
                }

                bundleInputDefs.Add(new AssetBundleBuild
                {
                    assetBundleName = bundleName,
                    assetNames = assetNames,
                    addressableNames = addressableNames
                });
            }
        }

        private static string BuildLabelBucketKey(HashSet<string> labels)
        {
            if (labels == null || labels.Count == 0)
                return string.Empty;
            var sorted = new List<string>(labels);
            sorted.Sort(StringComparer.Ordinal);
            return string.Join("_", sorted);
        }

        private static string SanitizeBundleSlug(string raw)
        {
            if (string.IsNullOrEmpty(raw))
                return "default";
            var sb = new StringBuilder(raw.Length);
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '-' || c == '_')
                    sb.Append(c);
                else if (c >= 'A' && c <= 'Z')
                    sb.Append((char)(c + 32));
                else
                    sb.Append('_');
            }
            string s = sb.ToString().Trim('_');
            return string.IsNullOrEmpty(s) ? "default" : s;
        }

        private static string MakeUniqueBundleName(string candidate, string salt, HashSet<string> used)
        {
            if (used.Add(candidate))
                return candidate;
            string stem = Path.GetFileNameWithoutExtension(candidate);
            string ext = Path.GetExtension(candidate);
            string hash = HashingMethods.Calculate(candidate, salt ?? string.Empty).ToString();
            string shortHash = hash.Length > 8 ? hash.Substring(0, 8) : hash;
            string alt = $"{stem}_{shortHash}{ext}";
            int suffix = 1;
            while (!used.Add(alt))
                alt = $"{stem}_{shortHash}_{suffix++}{ext}";
            return alt;
        }

        protected override string ProcessAllGroups(AddressableAssetsBuildContext aaContext)
        {
            if (aaContext?.Settings?.groups == null)
                return string.Empty;

            for (int i = 0; i < aaContext.Settings.groups.Count; i++)
            {
                var group = aaContext.Settings.groups[i];
                if (group == null)
                    continue;
                string err = ProcessGroup(group, aaContext);
                if (!string.IsNullOrEmpty(err))
                    return err;
            }
            return string.Empty;
        }

        protected override string ProcessGroup(AddressableAssetGroup assetGroup, AddressableAssetsBuildContext aaContext)
        {
            if (assetGroup == null || aaContext == null)
                return string.Empty;

            var schemas = assetGroup.Schemas;
            if (schemas == null)
                return string.Empty;

            for (int i = 0; i < schemas.Count; i++)
            {
                var schema = schemas[i];
                if (schema == null)
                    continue;
                string err = ProcessGroupSchema(schema, assetGroup, aaContext);
                if (!string.IsNullOrEmpty(err))
                    return err;
            }
            return string.Empty;
        }

        protected virtual string ProcessGroupSchema(
            AddressableAssetGroupSchema schema,
            AddressableAssetGroup assetGroup,
            AddressableAssetsBuildContext aaContext)
        {
            if (schema is BundledAssetGroupSchema bundled)
                return ProcessBundledAssetSchema(bundled, assetGroup, aaContext);

            if (schema is PlayerDataGroupSchema playerSchema)
            {
                if (playerSchema.IncludeBuildSettingsScenes)
                {
                    var buildScenes = EditorBuildSettings.scenes;
                    string sceneProviderId = sceneProviderType.Value != null
                        ? sceneProviderType.Value.FullName
                        : typeof(SceneProvider).FullName;
                    if (buildScenes != null)
                    {
                        for (int s = 0; s < buildScenes.Length; s++)
                        {
                            var sc = buildScenes[s];
                            if (sc == null || !sc.enabled || string.IsNullOrEmpty(sc.path))
                                continue;
                            var keys = new List<object> { sc.path };
                            string sGuid = AssetDatabase.AssetPathToGUID(sc.path);
                            if (!string.IsNullOrEmpty(sGuid) && !string.Equals(sGuid, sc.path, StringComparison.Ordinal))
                                keys.Add(sGuid);
                            aaContext.locations.Add(new ContentCatalogDataEntry(
                                typeof(SceneInstance),
                                sc.path,
                                sceneProviderId,
                                keys));
                        }
                    }
                }
            }

            return string.Empty;
        }

        protected virtual string ProcessBundledAssetSchema(
            BundledAssetGroupSchema schema,
            AddressableAssetGroup assetGroup,
            AddressableAssetsBuildContext aaContext)
        {
            if (schema == null || !schema.IncludeInBuild || assetGroup == null || aaContext == null)
                return string.Empty;

            int beforeCount = aaContext.bundleBuilds.Count;
            var packed = PrepGroupBundlePacking(assetGroup, aaContext.bundleBuilds, schema, null, aaContext.sceneLoadPaths);
            if (packed.Count == 0)
                return string.Empty;

            if (!aaContext.assetGroupToBundles.TryGetValue(assetGroup, out var groupBundles))
            {
                groupBundles = new List<string>();
                aaContext.assetGroupToBundles[assetGroup] = groupBundles;
            }

            for (int i = beforeCount; i < aaContext.bundleBuilds.Count; i++)
            {
                string bName = aaContext.bundleBuilds[i].assetBundleName;
                aaContext.bundleToAssetGroup[bName] = assetGroup.Guid;
                aaContext.bundleToGroup[bName] = assetGroup;
                aaContext.bundleToSchema[bName] = schema;
                if (!groupBundles.Contains(bName))
                    groupBundles.Add(bName);
                if (!aaContext.bundleToEntries.ContainsKey(bName))
                    aaContext.bundleToEntries[bName] = new List<AddressableAssetEntry>();
            }

            for (int i = 0; i < packed.Count; i++)
            {
                var entry = packed[i];
                aaContext.assetEntries.Add(entry);
                if (!string.IsNullOrEmpty(entry.BundleFileId)
                    && aaContext.bundleToEntries.TryGetValue(entry.BundleFileId, out var list))
                {
                    list.Add(entry);
                }
            }

            return string.Empty;
        }

        protected virtual TResult DoBuild<TResult>(
            AddressablesDataBuilderInput builderInput,
            AddressableAssetsBuildContext aaContext) where TResult : IDataBuilderResult
        {
            var settings = aaContext.Settings;
            string buildDataDir = Addressables.BuildPath;
            string tempOutDir = Path.Combine(Addressables.LibraryPath, "sbp_temp", builderInput.Target.ToString()).Replace('\\', '/');
            bool pinnedBuildTarget = false;

            try
            {
                if (builderInput.Target != BuildTarget.NoTarget)
                {
                    AddressablesRuntimeProperties.SetPropertyValue(
                        "UnityEditor.EditorUserBuildSettings.activeBuildTarget",
                        builderInput.Target.ToString());
                    pinnedBuildTarget = true;
                }
                TryDeleteDirectory(buildDataDir);
                TryDeleteDirectory(tempOutDir);
                Directory.CreateDirectory(buildDataDir);
                Directory.CreateDirectory(tempOutDir);

                string groupErr = ProcessAllGroups(aaContext);
                if (!string.IsNullOrEmpty(groupErr))
                    return FinishWithError<TResult>(groupErr, aaContext);

                var result = AddressableAssetBuildResult.CreateResult<TResult>();
                result.FileRegistry = builderInput.Registry;
                var playerResult = result as AddressablesPlayerBuildResult;

                IBundleBuildResults buildResults = null;
                if (aaContext.bundleBuilds.Count > 0)
                {
                    var buildContent = new BundleBuildContent(aaContext.bundleBuilds);
                    var buildParams = new AddressableAssetsBundleBuildParameters(
                        settings,
                        aaContext.bundleToAssetGroup,
                        builderInput,
                        tempOutDir);
                    buildParams.UseCache = false;

                    var tasks = DefaultBuildTasks.Create(DefaultBuildTasks.Preset.AssetBundleShaderAndScriptExtraction);
                    ReturnCode exitCode = ContentPipeline.BuildAssetBundles(buildParams, buildContent, out buildResults, tasks);
                    if (exitCode < ReturnCode.Success)
                        return FinishWithError<TResult>($"SBP ContentPipeline.BuildAssetBundles failed with ReturnCode {exitCode}.", aaContext);
                }

                string defaultBuildSubDir = Path.Combine(buildDataDir, builderInput.Target.ToString()).Replace('\\', '/');
                string defaultLoadSubDir = "{UnityEngine.AddressableAssets.Addressables.RuntimePath}/" + builderInput.Target;

                var bundleNameRemap = new Dictionary<string, string>(StringComparer.Ordinal);
                var bundleDepsByInternalName = new Dictionary<string, string[]>(StringComparer.Ordinal);
                var providerTypes = aaContext.providerTypes;
                providerTypes.Add(typeof(AssetBundleProvider));
                providerTypes.Add(typeof(BundledAssetProvider));
                providerTypes.Add(typeof(SceneProvider));

                if (buildResults?.BundleInfos != null)
                {
                    var defaultGroup = settings.DefaultGroup;
                    var defaultSchema = defaultGroup?.GetSchema<BundledAssetGroupSchema>();

                    foreach (var kvp in buildResults.BundleInfos)
                    {
                        string internalBundleName = kvp.Key;
                        BundleDetails details = kvp.Value;
                        if (string.IsNullOrEmpty(details.FileName) || !File.Exists(details.FileName))
                            continue;

                        aaContext.bundleToGroup.TryGetValue(internalBundleName, out var group);
                        aaContext.bundleToSchema.TryGetValue(internalBundleName, out var schema);
                        if (group == null) group = defaultGroup;
                        if (schema == null) schema = defaultSchema;

                        string buildDir = ResolveOutputBuildDir(schema, settings, defaultBuildSubDir);
                        string loadDir = ResolveRuntimeLoadDir(schema, settings, defaultLoadSubDir);
                        string finalBundleName = ConstructAssetBundleName(group, schema, details, internalBundleName);
                        if (!finalBundleName.EndsWith(".bundle", StringComparison.OrdinalIgnoreCase))
                            finalBundleName += ".bundle";

                        Directory.CreateDirectory(buildDir);
                        string destPath = Path.Combine(buildDir, finalBundleName).Replace('\\', '/');
                        File.Copy(details.FileName, destPath, overwrite: true);
                        builderInput.Registry.AddFile(destPath);
                        bundleNameRemap[internalBundleName] = finalBundleName;

                        long fileSize = new FileInfo(destPath).Length;
                        string hashStr = details.Hash.ToString();

                        if (playerResult != null)
                        {
                            playerResult.AssetBundleBuildResults.Add(new AddressablesPlayerBuildResult.BundleBuildResult
                            {
                                Crc = details.Crc,
                                FilePath = destPath,
                                Hash = hashStr,
                                InternalBundleName = internalBundleName,
                                SourceAssetGroup = group
                            });
                        }

                        var options = new AssetBundleRequestOptions
                        {
                            Hash = hashStr,
                            Crc = (schema == null || schema.UseAssetBundleCrc) ? details.Crc : 0u,
                            BundleName = finalBundleName,
                            BundleSize = fileSize,
                            AssetLoadMode = schema != null ? schema.AssetLoadMode : settings.AssetLoadMode,
                            UseCrcForCachedBundle = schema != null && schema.UseAssetBundleCrcForCachedBundles,
                            UseUnityWebRequestForLocalBundles = schema != null && schema.UseUnityWebRequestForLocalBundles,
                            Timeout = schema != null ? schema.Timeout : settings.BundleTimeout,
                            RetryCount = schema != null ? schema.RetryCount : settings.BundleRetryCount,
                            RedirectLimit = schema != null ? schema.RedirectLimit : settings.BundleRedirectLimit,
                            ChunkedTransfer = schema != null && schema.ChunkedTransfer,
                            ClearOtherCachedVersionsWhenLoaded = schema != null
                                && schema.AssetBundledCacheClearBehavior == BundledAssetGroupSchema.CacheClearBehavior.ClearWhenWhenNewVersionLoaded
                        };

                        string bundleProviderId = schema != null
                            ? schema.GetBundleCachedProviderId()
                            : typeof(AssetBundleProvider).FullName;
                        if (schema?.AssetBundleProviderType.Value != null)
                            providerTypes.Add(schema.AssetBundleProviderType.Value);

                        string bundleLoadId = loadDir.TrimEnd('/') + "/" + finalBundleName;
                        aaContext.locations.Add(new ContentCatalogDataEntry(
                            typeof(IAssetBundleResource),
                            bundleLoadId,
                            bundleProviderId,
                            new object[] { internalBundleName },
                            null,
                            options));

                        bundleDepsByInternalName[internalBundleName] = details.Dependencies ?? Array.Empty<string>();
                        aaContext.bundleToExpandedBundleDependencies[internalBundleName] = new List<string>(details.Dependencies ?? Array.Empty<string>());
                        aaContext.bundleToImmediateBundleDependencies[internalBundleName] = new List<string>(details.Dependencies ?? Array.Empty<string>());
                    }

                    // Emit catalog entries for every packed asset in the exact bundle order used during
                    // PrepGroupBundlePacking so per-bundle and cross-bundle scene load paths match the
                    // AssetBundleBuild.addressableNames written into each bundle.
                    var orderedBundles = new List<string>(aaContext.bundleToEntries.Count);
                    var seenBundles = new HashSet<string>(StringComparer.Ordinal);
                    for (int b = 0; b < aaContext.bundleBuilds.Count; b++)
                    {
                        string bName = aaContext.bundleBuilds[b].assetBundleName;
                        if (!string.IsNullOrEmpty(bName) && seenBundles.Add(bName) && aaContext.bundleToEntries.ContainsKey(bName))
                            orderedBundles.Add(bName);
                    }
                    foreach (var key in aaContext.bundleToEntries.Keys)
                    {
                        if (seenBundles.Add(key))
                            orderedBundles.Add(key);
                    }

                    var catalogSceneLoadPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    for (int b = 0; b < orderedBundles.Count; b++)
                    {
                        string internalBundleName = orderedBundles[b];
                        if (!bundleDepsByInternalName.ContainsKey(internalBundleName))
                            continue;

                        var entries = aaContext.bundleToEntries[internalBundleName];
                        aaContext.bundleToSchema.TryGetValue(internalBundleName, out var schema);
                        bool includeAddr = schema == null || schema.IncludeAddressInCatalog;
                        bool includeGuid = schema == null || schema.IncludeGUIDInCatalog;
                        bool includeLabels = schema == null || schema.IncludeLabelsInCatalog;
                        string assetProviderId = schema != null
                            ? schema.GetAssetCachedProviderId()
                            : typeof(BundledAssetProvider).FullName;
                        if (schema?.BundledAssetProviderType.Value != null)
                            providerTypes.Add(schema.BundledAssetProviderType.Value);

                        var deps = new List<object> { internalBundleName };
                        var extraDeps = bundleDepsByInternalName[internalBundleName];
                        for (int d = 0; d < extraDeps.Length; d++)
                        {
                            string depBundle = extraDeps[d];
                            if (!string.IsNullOrEmpty(depBundle)
                                && !string.Equals(depBundle, internalBundleName, StringComparison.Ordinal)
                                && bundleDepsByInternalName.ContainsKey(depBundle))
                            {
                                deps.Add(depBundle);
                            }
                        }

                        bool isSceneBundle = entries.Count > 0 && entries[0] != null && entries[0].IsScene;
                        var bundleLoadPaths = isSceneBundle
                            ? catalogSceneLoadPaths
                            : new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                        for (int i = 0; i < entries.Count; i++)
                        {
                            var entry = entries[i];
                            int beforeLocs = aaContext.locations.Count;
                            entry.CreateCatalogEntries(
                                aaContext.locations,
                                isBundled: true,
                                assetProviderId,
                                deps,
                                null,
                                null,
                                providerTypes,
                                includeAddr,
                                includeGuid,
                                includeLabels,
                                bundleLoadPaths);

                            if (GUID.TryParse(entry.guid, out var entryGuid))
                            {
                                if (!aaContext.GuidToCatalogLocation.TryGetValue(entryGuid, out var locList))
                                {
                                    locList = new List<ContentCatalogDataEntry>();
                                    aaContext.GuidToCatalogLocation[entryGuid] = locList;
                                }
                                for (int l = beforeLocs; l < aaContext.locations.Count; l++)
                                    locList.Add(aaContext.locations[l]);
                            }
                        }
                    }
                }

                // Construct & serialize ContentCatalogData
                var catalogData = new ContentCatalogData(ResourceManagerRuntimeData.kCatalogAddress)
                {
                    InstanceProviderData = ObjectInitializationData.CreateSerializedInitializationData(
                        instanceProviderType.Value ?? typeof(InstanceProvider)),
                    SceneProviderData = ObjectInitializationData.CreateSerializedInitializationData(
                        sceneProviderType.Value ?? typeof(SceneProvider))
                };
                foreach (var pt in providerTypes)
                {
                    if (pt != null && !pt.IsAbstract && !pt.IsInterface && typeof(IResourceProvider).IsAssignableFrom(pt))
                        catalogData.ResourceProviderData.Add(ObjectInitializationData.CreateSerializedInitializationData(pt));
                }
                catalogData.SetData(aaContext.locations);

                bool useJsonCatalog = settings.EnableJsonCatalog;
                string catalogFileName = !string.IsNullOrEmpty(builderInput.RuntimeCatalogFilename)
                    ? builderInput.RuntimeCatalogFilename
                    : (useJsonCatalog ? "catalog.json" : "catalog.bin");
                if (useJsonCatalog && catalogFileName.EndsWith(".bin", StringComparison.OrdinalIgnoreCase))
                    catalogFileName = Path.ChangeExtension(catalogFileName, ".json");

                byte[] catalogBytes;
                if (useJsonCatalog)
                {
                    string provisionalJson = catalogData.SerializeToJson();
                    string catHash = HashingMethods.Calculate(provisionalJson).ToString();
                    catalogData.BuildResultHash = catHash;
                    catalogBytes = Encoding.UTF8.GetBytes(catalogData.SerializeToJson());
                }
                else
                {
                    byte[] provisionalBytes = catalogData.SerializeToByteArray();
                    string catHash = HashingMethods.Calculate(provisionalBytes).ToString();
                    catalogData.BuildResultHash = catHash;
                    catalogBytes = catalogData.SerializeToByteArray();
                }

                string catalogPath = Path.Combine(buildDataDir, catalogFileName).Replace('\\', '/');
                WriteFile(catalogPath, catalogBytes, builderInput.Registry);

                // Optional remote catalog & hash
                string remoteCatalogLoadPath = null;
                if (settings.BuildRemoteCatalog)
                {
                    string remoteBuildDir = ResolveProfilePathForDisk(settings.RemoteCatalogBuildPath?.GetValue(settings));
                    if (!string.IsNullOrEmpty(remoteBuildDir))
                    {
                        string remoteExt = useJsonCatalog ? ".json" : ".bin";
                        string remoteBase = $"catalog_{builderInput.PlayerVersion}";
                        string remoteCatPath = Path.Combine(remoteBuildDir, remoteBase + remoteExt).Replace('\\', '/');
                        string remoteHashPath = Path.Combine(remoteBuildDir, remoteBase + ".hash").Replace('\\', '/');
                        WriteFile(remoteCatPath, catalogBytes, builderInput.Registry);
                        WriteFile(remoteHashPath, catalogData.BuildResultHash ?? string.Empty, builderInput.Registry);
                        if (playerResult != null)
                        {
                            playerResult.RemoteCatalogJsonFilePath = remoteCatPath;
                            playerResult.RemoteCatalogHashFilePath = remoteHashPath;
                        }
                        string remoteLoadDir = settings.RemoteCatalogLoadPath?.GetValue(settings);
                        if (!string.IsNullOrEmpty(remoteLoadDir) && !string.Equals(remoteLoadDir, AddressableAssetProfileSettings.undefinedEntryValue, StringComparison.Ordinal))
                            remoteCatalogLoadPath = remoteLoadDir.TrimEnd('/') + "/" + remoteBase + remoteExt;
                    }
                }

                // Construct & write settings.json (ResourceManagerRuntimeData)
                var runtimeData = new ResourceManagerRuntimeData
                {
                    BuildTarget = builderInput.Target.ToString(),
                    SettingsHash = catalogData.BuildResultHash ?? string.Empty,
                    AddressablesVersion = Addressables.Version,
                    LogResourceManagerExceptions = settings.buildSettings.LogResourceManagerExceptions,
                    DisableCatalogUpdateOnStartup = settings.DisableCatalogUpdateOnStartup,
                    MaxConcurrentWebRequests = settings.MaxConcurrentWebRequests,
                    CatalogRequestsTimeout = settings.CatalogRequestsTimeout,
                    CertificateHandlerType = settings.CertificateHandlerType
                };

                string runtimeCatalogInternalId = "{UnityEngine.AddressableAssets.Addressables.RuntimePath}/" + catalogFileName;
                runtimeData.CatalogLocations.Add(new ResourceLocationData(
                    new[] { ResourceManagerRuntimeData.kCatalogAddress },
                    runtimeCatalogInternalId,
                    typeof(ContentCatalogProvider),
                    typeof(ContentCatalogData)));

                if (!string.IsNullOrEmpty(remoteCatalogLoadPath))
                {
                    runtimeData.CatalogLocations.Add(new ResourceLocationData(
                        new[] { ResourceManagerRuntimeData.kCatalogAddress },
                        remoteCatalogLoadPath,
                        typeof(ContentCatalogProvider),
                        typeof(ContentCatalogData)));
                }

                if (settings.InitializationObjects != null)
                {
                    for (int i = 0; i < settings.InitializationObjects.Count; i++)
                    {
                        if (settings.InitializationObjects[i] is IObjectInitializationDataProvider initProvider)
                            runtimeData.InitializationObjects.Add(initProvider.CreateObjectInitializationData());
                    }
                }

                aaContext.runtimeData = runtimeData;
                string settingsFileName = !string.IsNullOrEmpty(builderInput.RuntimeSettingsFilename)
                    ? builderInput.RuntimeSettingsFilename
                    : "settings.json";
                string settingsPath = Path.Combine(buildDataDir, settingsFileName).Replace('\\', '/');
                WriteFile(settingsPath, JsonUtility.ToJson(runtimeData), builderInput.Registry);

                result.OutputPath = settingsPath;
                result.LocationCount = aaContext.locations.Count;
                result.Duration = (DateTime.UtcNow - aaContext.buildStartTime).TotalSeconds;
                result.Error = string.Empty;

                int bundleCount = playerResult != null ? playerResult.AssetBundleBuildResults.Count : 0;
                Debug.Log($"Addressables BuildScriptPackedMode: built {bundleCount} bundles, {result.LocationCount} catalog locations -> {settingsPath} ({result.Duration:F2}s)");
                return result;
            }
            catch (Exception ex)
            {
                return FinishWithError<TResult>(ex.ToString(), aaContext);
            }
            finally
            {
                if (pinnedBuildTarget)
                    AddressablesRuntimeProperties.ClearCachedPropertyValues();
            }
        }

        private static TResult FinishWithError<TResult>(string error, AddressableAssetsBuildContext aaContext) where TResult : IDataBuilderResult
        {
            Debug.LogError($"Addressables BuildScriptPackedMode failed: {error}");
            BuildLayoutGenerationTask.GenerateErrorReport(error, aaContext, null);
            var res = AddressableAssetBuildResult.CreateResult<TResult>(string.Empty, 0, error);
            res.Duration = (DateTime.UtcNow - aaContext.buildStartTime).TotalSeconds;
            return res;
        }

        private static string ResolveOutputBuildDir(BundledAssetGroupSchema schema, AddressableAssetSettings settings, string fallback)
        {
            string raw = schema?.BuildPath?.GetValue(settings);
            string resolved = ResolveProfilePathForDisk(raw);
            return string.IsNullOrEmpty(resolved) ? fallback : resolved;
        }

        private static string ResolveProfilePathForDisk(string evaluated)
        {
            if (string.IsNullOrEmpty(evaluated)
                || string.Equals(evaluated, AddressableAssetProfileSettings.undefinedEntryValue, StringComparison.Ordinal))
            {
                return string.Empty;
            }
            string path = evaluated.IndexOf('{') >= 0 ? Addressables.ResolveInternalId(evaluated) : evaluated;
            return path.Replace('\\', '/').TrimEnd('/');
        }

        private static string ResolveRuntimeLoadDir(BundledAssetGroupSchema schema, AddressableAssetSettings settings, string fallback)
        {
            string raw = schema?.LoadPath?.GetValue(settings);
            if (string.IsNullOrEmpty(raw)
                || string.Equals(raw, AddressableAssetProfileSettings.undefinedEntryValue, StringComparison.Ordinal))
            {
                return fallback;
            }
            return raw.Replace('\\', '/').TrimEnd('/');
        }

        private static void TryDeleteDirectory(string path)
        {
            try
            {
                if (!string.IsNullOrEmpty(path) && Directory.Exists(path))
                    Directory.Delete(path, recursive: true);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Addressables: failed to delete directory '{path}': {ex.Message}");
            }
        }
    }
}
