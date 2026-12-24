#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.AddressableAssets.Initialization;
using UnityEngine.AddressableAssets.ResourceLocators;
using UnityEngine.ResourceManagement;
using UnityEngine.ResourceManagement.ResourceLocations;
using UnityEngine.ResourceManagement.ResourceProviders;

namespace UnityEditor.AddressableAssets.Build.DataBuilders
{
    [InitializeOnLoad]
    internal static class AddressablesEditorPlayModeHooks
    {
        static AddressablesEditorPlayModeHooks()
        {
            EnsureRegistered();
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void EnsureRegistered()
        {
            Addressables.s_EditorFastModeLocatorFactory = BuildScriptFastMode.CreateEditorPlayModeLocator;
            Addressables.s_EditorPackedPlayModeSettingsPathProvider = BuildScriptFastMode.GetEditorPackedPlayModeSettingsPath;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode)
            {
                EnsureRegistered();
            }
        }
    }

    [CreateAssetMenu(fileName = "BuildScriptFastMode.asset", menuName = "Addressables/Content Builders/Use Asset Database (fastest)")]
    [Serializable]
    public partial class BuildScriptFastMode : BuildScriptBase
    {
        public override string Name => "Use Asset Database (fastest)";

        public BuildScriptFastMode() { }

        internal static void EnsureEditorPlayModeHookRegistered()
        {
            AddressablesEditorPlayModeHooks.EnsureRegistered();
        }

        internal static string GetEditorPackedPlayModeSettingsPath()
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings != null && settings.ActivePlayModeDataBuilder is BuildScriptPackedPlayMode)
                return System.IO.Path.Combine(Addressables.BuildPath, "settings.json");
            return null;
        }

        internal static IResourceLocator CreateEditorPlayModeLocator(ResourceManager resourceManager)
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
                return null;

            if (settings.ActivePlayModeDataBuilder is BuildScriptPackedPlayMode)
                return null;

            if (settings.MaxConcurrentWebRequests > 0)
                WebRequestQueue.SetMaxConcurrentRequests(settings.MaxConcurrentWebRequests);

            return BuildFastModeLocationMap(settings);
        }

        internal static ResourceLocationMap BuildFastModeLocationMap(AddressableAssetSettings settings)
        {
            var map = new ResourceLocationMap(ResourceManagerRuntimeData.kCatalogAddress, 256);
            if (settings == null || settings.groups == null)
                return map;

            string assetDbProviderId = typeof(AssetDatabaseProvider).FullName;
            string sceneProviderId = typeof(SceneProvider).FullName;
            var addedKeysPerLocation = new HashSet<string>(StringComparer.Ordinal);

            for (int g = 0; g < settings.groups.Count; g++)
            {
                var group = settings.groups[g];
                if (group == null)
                    continue;

                var bundledSchema = group.GetSchema<BundledAssetGroupSchema>();
                if (bundledSchema != null && !bundledSchema.IncludeInBuild)
                    continue;

                bool includeAddress = bundledSchema == null || bundledSchema.IncludeAddressInCatalog;
                bool includeGuid = bundledSchema == null || bundledSchema.IncludeGUIDInCatalog;
                bool includeLabels = bundledSchema == null || bundledSchema.IncludeLabelsInCatalog;

                var playerSchema = group.GetSchema<PlayerDataGroupSchema>();
                if (playerSchema != null && playerSchema.IncludeBuildSettingsScenes)
                {
                    var buildScenes = EditorBuildSettings.scenes;
                    if (buildScenes != null)
                    {
                        for (int s = 0; s < buildScenes.Length; s++)
                        {
                            var sc = buildScenes[s];
                            if (sc == null || !sc.enabled || string.IsNullOrEmpty(sc.path))
                                continue;
                            var sceneLoc = new ResourceLocationBase(sc.path, sc.path, sceneProviderId, typeof(SceneInstance));
                            map.Add(sc.path, sceneLoc);
                            string sceneGuid = AssetDatabase.AssetPathToGUID(sc.path);
                            if (!string.IsNullOrEmpty(sceneGuid) && !string.Equals(sceneGuid, sc.path, StringComparison.Ordinal))
                                map.Add(sceneGuid, sceneLoc);
                        }
                    }
                }

                var groupEntries = group.entries;
                if (groupEntries == null)
                    continue;

                foreach (var entry in groupEntries)
                {
                    if (entry == null || string.IsNullOrEmpty(entry.guid))
                        continue;

                    string assetPath = entry.AssetPath;
                    if (string.IsNullOrEmpty(assetPath))
                        continue;

                    if (AssetDatabase.IsValidFolder(assetPath))
                    {
                        string[] childGuids = AssetDatabase.FindAssets(string.Empty, new[] { assetPath });
                        if (childGuids != null)
                        {
                            string folderPrefix = assetPath.EndsWith("/", StringComparison.Ordinal) ? assetPath : (assetPath + "/");
                            string addrPrefix = string.IsNullOrEmpty(entry.address) ? assetPath.TrimEnd('/') : entry.address.TrimEnd('/');
                            for (int c = 0; c < childGuids.Length; c++)
                            {
                                string cGuid = childGuids[c];
                                if (string.IsNullOrEmpty(cGuid))
                                    continue;
                                string cPath = AssetDatabase.GUIDToAssetPath(cGuid);
                                if (string.IsNullOrEmpty(cPath) || AssetDatabase.IsValidFolder(cPath))
                                    continue;
                                string rel = cPath.StartsWith(folderPrefix, StringComparison.Ordinal)
                                    ? cPath.Substring(folderPrefix.Length)
                                    : cPath;
                                string childAddr = addrPrefix + "/" + rel;
                                AddAssetToMap(map, cGuid, childAddr, cPath, entry.labels, includeAddress, includeGuid, includeLabels, assetDbProviderId, sceneProviderId, addedKeysPerLocation);
                            }
                        }
                    }
                    else
                    {
                        AddAssetToMap(map, entry.guid, entry.address, assetPath, entry.labels, includeAddress, includeGuid, includeLabels, assetDbProviderId, sceneProviderId, addedKeysPerLocation);
                    }
                }
            }

            return map;
        }

        private static void AddAssetToMap(
            ResourceLocationMap map,
            string guid,
            string address,
            string assetPath,
            HashSet<string> labels,
            bool includeAddress,
            bool includeGuid,
            bool includeLabels,
            string assetDbProviderId,
            string sceneProviderId,
            HashSet<string> keyScratch)
        {
            bool isScene = assetPath.EndsWith(".unity", StringComparison.OrdinalIgnoreCase);
            Type mainType;
            string providerId;

            if (isScene)
            {
                mainType = typeof(SceneInstance);
                providerId = sceneProviderId;
            }
            else
            {
                mainType = AssetDatabase.GetMainAssetTypeAtPath(assetPath);
                if (mainType == null)
                    mainType = typeof(UnityEngine.Object);
                providerId = assetDbProviderId;
            }

            string primaryKey = !string.IsNullOrEmpty(address) ? address : assetPath;
            var mainLoc = new ResourceLocationBase(primaryKey, assetPath, providerId, mainType);

            ResourceLocationBase spriteLoc = null;
            ResourceLocationBase spriteArrayLoc = null;
            if (!isScene && mainType == typeof(Texture2D))
            {
                if (AssetImporter.GetAtPath(assetPath) is TextureImporter ti && ti.textureType == TextureImporterType.Sprite)
                {
                    spriteLoc = new ResourceLocationBase(primaryKey, assetPath, providerId, typeof(Sprite));
                    spriteArrayLoc = new ResourceLocationBase(primaryKey, assetPath, providerId, typeof(Sprite[]));
                }
            }

            keyScratch.Clear();
            if (includeAddress && !string.IsNullOrEmpty(address))
                keyScratch.Add(address);
            if (includeGuid && !string.IsNullOrEmpty(guid))
                keyScratch.Add(guid);
            if (includeLabels && labels != null)
            {
                foreach (var lbl in labels)
                {
                    if (!string.IsNullOrEmpty(lbl))
                        keyScratch.Add(lbl);
                }
            }

            foreach (var key in keyScratch)
            {
                map.Add(key, mainLoc);
                if (spriteLoc != null)
                {
                    map.Add(key, spriteLoc);
                    map.Add(key, spriteArrayLoc);
                }
            }
        }

        protected override TResult BuildDataImplementation<TResult>(AddressablesDataBuilderInput builderInput)
        {
            var settings = builderInput?.AddressableSettings ?? AddressableAssetSettingsDefaultObject.Settings;
            var result = Activator.CreateInstance<TResult>();
            if (result is AddressableAssetBuildResult buildRes)
            {
                buildRes.Error = settings == null ? "AddressableAssetSettings is null." : string.Empty;
                buildRes.Duration = 0.0;
            }
            return result;
        }

        public override bool CanBuildData<T>()
        {
            return typeof(T).IsAssignableFrom(typeof(AddressablesPlayModeBuildResult));
        }

        public override void ClearCachedData() { }

        public override bool IsDataBuilt() => true;

        protected override string ProcessGroup(AddressableAssetGroup assetGroup, AddressableAssetsBuildContext aaContext)
        {
            return string.Empty;
        }
    }
}
