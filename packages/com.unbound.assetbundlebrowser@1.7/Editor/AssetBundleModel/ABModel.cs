// Copyright (c) 2026 Unbound Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using AssetBundleBrowser.AssetBundleDataSource;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace AssetBundleBrowser.AssetBundleModel
{
    /// <summary>
    /// Static AssetBundle hierarchy model, incremental dependency analyzer, validator, and editing controller.
    /// </summary>
    public static class Model
    {
        private struct ABMoveData
        {
            internal string assetName;
            internal string bundleName;
            internal string variantName;
        }

        private const string UnboundBasicIconPath = "Packages/com.unbound.assetbundlebrowser/Editor/Icons/ABundleBrowserIconY1756Basic.png";
        private const string UnboundSceneIconPath = "Packages/com.unbound.assetbundlebrowser/Editor/Icons/ABundleBrowserIconY1756Scene.png";
        private const string UnityBasicIconGuid = "e0af1b5107fe5c2428026d9f032c64c0";
        private const string UnitySceneIconGuid = "2c52be92045472a4bb2d2fa348b08d6d";
        private const string DefaultEmptyMessage = "Drag assets here or right-click to begin creating bundles.";
        private const string ErrorEmptyMessage = "Problem parsing AssetBundle list. Check Console for details.";

        private static ABDataSource s_DataSource;
        private static BundleFolderConcreteInfo s_RootLevelBundles = new BundleFolderConcreteInfo(string.Empty, null);
        private static readonly List<BundleInfo> s_BundlesToUpdate = new List<BundleInfo>();
        private static readonly List<ABMoveData> s_MoveData = new List<ABMoveData>();

        // Global implicit-dependency tracker: assetPath -> list of bundle fullNativeNames pulling it in
        private static readonly Dictionary<string, List<string>> s_GlobalAssetTracker =
            new Dictionary<string, List<string>>(StringComparer.Ordinal);

        // Reusable O(N) validation scratch sets (cleared on every Rebuild)
        private static readonly HashSet<string> s_ValSeenFull = new HashSet<string>(StringComparer.Ordinal);
        private static readonly HashSet<string> s_ValSeenBaseOnly = new HashSet<string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> s_ValSeenBaseWithVariant =
            new Dictionary<string, string>(StringComparer.Ordinal);

        private static bool s_InErrorState;
        private static bool s_Initialized;

        private static Texture2D s_FolderIcon;
        private static Texture2D s_BundleIcon;
        private static Texture2D s_SceneIcon;

        public static ABDataSource DataSource
        {
            get
            {
                if (s_DataSource == null)
                {
                    s_DataSource = new AssetDatabaseABDataSource();
                }
                return s_DataSource;
            }
            set
            {
                s_DataSource = value;
            }
        }

        internal static bool DataSourceIsReadOnly => DataSource.IsReadOnly();
        internal static bool InErrorState => s_InErrorState;
        internal static bool HasBundles => s_RootLevelBundles.ChildCount > 0;
        internal static string EmptyMessageString => s_InErrorState ? ErrorEmptyMessage : DefaultEmptyMessage;

        internal static void ForceReloadData(TreeView tree)
        {
            s_InErrorState = false;
            Rebuild();
            tree?.Reload();
        }

        public static void Rebuild()
        {
            s_Initialized = true;
            s_InErrorState = false;
            s_RootLevelBundles.ClearChildren();
            s_BundlesToUpdate.Clear();
            s_MoveData.Clear();
            s_GlobalAssetTracker.Clear();

            string[] bundleNames = ValidateBundleList();
            if (bundleNames == null || bundleNames.Length == 0)
            {
                return;
            }

            if (!PopulateBundleHierarchy(bundleNames))
            {
                s_InErrorState = true;
                s_RootLevelBundles.ClearChildren();
                s_BundlesToUpdate.Clear();
                s_GlobalAssetTracker.Clear();
                return;
            }

            IReadOnlyList<BundleInfo> rootChildren = s_RootLevelBundles.Children;
            for (int i = 0; i < rootChildren.Count; i++)
            {
                s_BundlesToUpdate.Add(rootChildren[i]);
            }
        }

        public static bool Update()
        {
            if (s_BundlesToUpdate.Count == 0)
            {
                return false;
            }

            int lastIdx = s_BundlesToUpdate.Count - 1;
            BundleInfo current = s_BundlesToUpdate[lastIdx];
            bool done = current.Update();
            if (done)
            {
                s_BundlesToUpdate.RemoveAt(lastIdx);
            }

            if (s_BundlesToUpdate.Count == 0)
            {
                IReadOnlyList<BundleInfo> rootChildren = s_RootLevelBundles.Children;
                for (int i = 0; i < rootChildren.Count; i++)
                {
                    rootChildren[i].RefreshDuplication();
                }
                return true;
            }

            return false;
        }

        internal static void EnsureInitialized()
        {
            if (!s_Initialized)
            {
                Rebuild();
            }
        }

        private static string[] ValidateBundleList()
        {
            ABDataSource ds = DataSource;
            string[] names = ds.GetAllAssetBundleNames();
            if (names == null || names.Length == 0)
            {
                return Array.Empty<string>();
            }

            bool retriedCleanup = false;

            while (true)
            {
                s_ValSeenFull.Clear();
                s_ValSeenBaseOnly.Clear();
                s_ValSeenBaseWithVariant.Clear();

                bool restart = false;

                for (int i = 0; i < names.Length; i++)
                {
                    string name = names[i];
                    if (string.IsNullOrEmpty(name))
                    {
                        continue;
                    }

                    // 1. Exact duplicate bundle name
                    if (!s_ValSeenFull.Add(name))
                    {
                        Debug.LogError("AssetBundleBrowser: Two bundles share the same name: " + name);
                        s_InErrorState = true;
                        return null;
                    }

                    int lastDot = name.LastIndexOf('.');
                    if (lastDot >= 0)
                    {
                        // 2. Extra period in base bundle name (e.g. "a.b.variant")
                        if (name.IndexOf('.', 0, lastDot) >= 0)
                        {
                            if (!retriedCleanup)
                            {
                                retriedCleanup = true;
                                if (!ds.IsReadOnly())
                                {
                                    ds.RemoveUnusedAssetBundleNames();
                                }
                                names = ds.GetAllAssetBundleNames() ?? Array.Empty<string>();
                                restart = true;
                                break;
                            }

                            Debug.LogError("AssetBundleBrowser: Bundle name '" + name + "' contains a period.");
                            s_InErrorState = true;
                            return null;
                        }

                        string baseName = name.Substring(0, lastDot);
                        string variant = name.Substring(lastDot + 1);

                        // 3a. Base bundle already seen without variant
                        if (s_ValSeenBaseOnly.Contains(baseName))
                        {
                            if (!retriedCleanup)
                            {
                                retriedCleanup = true;
                                if (!ds.IsReadOnly())
                                {
                                    ds.RemoveUnusedAssetBundleNames();
                                }
                                names = ds.GetAllAssetBundleNames() ?? Array.Empty<string>();
                                restart = true;
                                break;
                            }

                            Debug.LogError(
                                "AssetBundleBrowser: Bundle '" + baseName +
                                "' exists without a variant as well as with variant '" + variant + "'.");
                            s_InErrorState = true;
                            return null;
                        }

                        s_ValSeenBaseWithVariant[baseName] = variant;
                    }
                    else
                    {
                        // 3b. Variant bundle already seen for this base name
                        if (s_ValSeenBaseWithVariant.TryGetValue(name, out string existingVariant))
                        {
                            if (!retriedCleanup)
                            {
                                retriedCleanup = true;
                                if (!ds.IsReadOnly())
                                {
                                    ds.RemoveUnusedAssetBundleNames();
                                }
                                names = ds.GetAllAssetBundleNames() ?? Array.Empty<string>();
                                restart = true;
                                break;
                            }

                            Debug.LogError(
                                "AssetBundleBrowser: Bundle '" + name +
                                "' exists without a variant as well as with variant '" + existingVariant + "'.");
                            s_InErrorState = true;
                            return null;
                        }

                        s_ValSeenBaseOnly.Add(name);
                    }
                }

                if (!restart)
                {
                    return names;
                }
            }
        }

        private static bool PopulateBundleHierarchy(string[] bundleNames)
        {
            for (int i = 0; i < bundleNames.Length; i++)
            {
                string fullName = bundleNames[i];
                if (string.IsNullOrEmpty(fullName))
                {
                    continue;
                }

                if (!AddBundleToHierarchy(fullName))
                {
                    return false;
                }
            }
            return true;
        }

        private static bool AddBundleToHierarchy(string fullName)
        {
            int lastDot = fullName.LastIndexOf('.');
            string baseName = lastDot >= 0 ? fullName.Substring(0, lastDot) : fullName;
            string variant = lastDot >= 0 ? fullName.Substring(lastDot + 1) : string.Empty;

            BundleFolderInfo currentFolder = s_RootLevelBundles;
            int segStart = 0;
            int slashIdx = baseName.IndexOf('/');

            while (slashIdx >= 0)
            {
                string seg = baseName.Substring(segStart, slashIdx - segStart);
                if (seg.Length > 0)
                {
                    BundleInfo existing = currentFolder.GetChild(seg);
                    if (existing == null)
                    {
                        string folderPath = baseName.Substring(0, slashIdx);
                        var folder = new BundleFolderConcreteInfo(folderPath, currentFolder);
                        currentFolder.AddChild(folder);
                        currentFolder = folder;
                    }
                    else if (existing is BundleFolderConcreteInfo concreteFolder)
                    {
                        currentFolder = concreteFolder;
                    }
                    else
                    {
                        Debug.LogError(
                            "AssetBundleBrowser: Bundle '" + fullName +
                            "' conflicts with an existing bundle of the same name as bundle-folder '" + seg + "'.");
                        return false;
                    }
                }
                segStart = slashIdx + 1;
                slashIdx = baseName.IndexOf('/', segStart);
            }

            string shortName = segStart < baseName.Length ? baseName.Substring(segStart) : string.Empty;
            if (string.IsNullOrEmpty(shortName))
            {
                return true;
            }

            BundleInfo existingLeaf = currentFolder.GetChild(shortName);
            if (string.IsNullOrEmpty(variant))
            {
                if (existingLeaf != null)
                {
                    Debug.LogError(
                        "AssetBundleBrowser: Bundle '" + fullName +
                        "' conflicts with a bundle-folder or bundle of the same name.");
                    return false;
                }

                var bundle = new BundleDataInfo(fullName, currentFolder);
                currentFolder.AddChild(bundle);
            }
            else
            {
                BundleVariantFolderInfo variantFolder;
                if (existingLeaf == null)
                {
                    variantFolder = new BundleVariantFolderInfo(baseName, currentFolder);
                    currentFolder.AddChild(variantFolder);
                }
                else if (existingLeaf is BundleVariantFolderInfo vf)
                {
                    variantFolder = vf;
                }
                else
                {
                    Debug.LogError(
                        "AssetBundleBrowser: Bundle '" + fullName +
                        "' conflicts with a bundle-folder or non-variant bundle of the same name.");
                    return false;
                }

                var variantBundle = new BundleVariantDataInfo(fullName, variantFolder);
                variantFolder.AddChild(variantBundle);
            }

            return true;
        }

        internal static bool ValidateAsset(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath))
            {
                return false;
            }
            if (!assetPath.StartsWith("Assets/", StringComparison.Ordinal))
            {
                return false;
            }
            if (assetPath.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) ||
                assetPath.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) ||
                assetPath.EndsWith(".meta", StringComparison.OrdinalIgnoreCase) ||
                assetPath.EndsWith(".js", StringComparison.OrdinalIgnoreCase) ||
                assetPath.EndsWith(".boo", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            return true;
        }

        internal static void RegisterAsset(AssetInfo asset, string bundleFullName)
        {
            if (asset == null || string.IsNullOrEmpty(asset.fullAssetName) || string.IsNullOrEmpty(bundleFullName))
            {
                return;
            }

            if (!s_GlobalAssetTracker.TryGetValue(asset.fullAssetName, out List<string> bundles))
            {
                bundles = new List<string>(2);
                s_GlobalAssetTracker[asset.fullAssetName] = bundles;
            }

            for (int i = 0; i < bundles.Count; i++)
            {
                if (string.Equals(bundles[i], bundleFullName, StringComparison.Ordinal))
                {
                    return;
                }
            }
            bundles.Add(bundleFullName);
        }

        internal static void UnRegisterAsset(AssetInfo asset, string bundleFullName)
        {
            if (asset == null || string.IsNullOrEmpty(asset.fullAssetName) || string.IsNullOrEmpty(bundleFullName))
            {
                return;
            }

            if (s_GlobalAssetTracker.TryGetValue(asset.fullAssetName, out List<string> bundles))
            {
                for (int i = bundles.Count - 1; i >= 0; i--)
                {
                    if (string.Equals(bundles[i], bundleFullName, StringComparison.Ordinal))
                    {
                        bundles.RemoveAt(i);
                    }
                }
                if (bundles.Count == 0)
                {
                    s_GlobalAssetTracker.Remove(asset.fullAssetName);
                }
            }
        }

        internal static bool IsAssetDuplicated(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath)) return false;
            return s_GlobalAssetTracker.TryGetValue(assetPath, out List<string> bundles) && bundles.Count > 1;
        }

        internal static IReadOnlyList<string> GetBundlesReferencingAsset(string assetPath)
        {
            if (!string.IsNullOrEmpty(assetPath) &&
                s_GlobalAssetTracker.TryGetValue(assetPath, out List<string> bundles))
            {
                return bundles;
            }
            return Array.Empty<string>();
        }

        internal static BundleTreeItem CreateBundleTreeView()
        {
            EnsureInitialized();
            return s_RootLevelBundles.CreateTreeView(-1);
        }

        internal static BundleInfo FindBundle(string fullNativeName)
        {
            if (string.IsNullOrEmpty(fullNativeName)) return null;
            return FindBundleRecursive(s_RootLevelBundles, fullNativeName);
        }

        private static BundleInfo FindBundleRecursive(BundleFolderInfo folder, string fullNativeName)
        {
            IReadOnlyList<BundleInfo> children = folder.Children;
            for (int i = 0; i < children.Count; i++)
            {
                BundleInfo c = children[i];
                if (string.Equals(c.m_Name.fullNativeName, fullNativeName, StringComparison.Ordinal))
                {
                    return c;
                }
                if (c is BundleFolderInfo subFolder)
                {
                    BundleInfo found = FindBundleRecursive(subFolder, fullNativeName);
                    if (found != null) return found;
                }
            }
            return null;
        }

        internal static BundleInfo CreateEmptyBundle(BundleFolderInfo folder = null, string newName = null)
        {
            if (DataSourceIsReadOnly) return null;

            BundleFolderInfo targetFolder = folder ?? s_RootLevelBundles;
            string baseName = string.IsNullOrEmpty(newName) ? "newbundle" : SanitizeBundleToken(newName);
            string uniqueShort = GetUniqueName(targetFolder, baseName);

            string fullPath = string.IsNullOrEmpty(targetFolder.m_Name.fullNativeName)
                ? uniqueShort
                : targetFolder.m_Name.fullNativeName + "/" + uniqueShort;

            var bundle = new BundleDataInfo(fullPath, targetFolder);
            targetFolder.AddChild(bundle);
            bundle.RefreshEmptyStatus();
            targetFolder.RefreshEmptyStatus();
            return bundle;
        }

        internal static BundleFolderConcreteInfo CreateEmptyBundleFolder(BundleFolderInfo folder = null)
        {
            if (DataSourceIsReadOnly) return null;

            BundleFolderInfo targetFolder = folder ?? s_RootLevelBundles;
            string uniqueShort = GetUniqueName(targetFolder, "newfolder");
            string fullPath = string.IsNullOrEmpty(targetFolder.m_Name.fullNativeName)
                ? uniqueShort
                : targetFolder.m_Name.fullNativeName + "/" + uniqueShort;

            var newFolder = new BundleFolderConcreteInfo(fullPath, targetFolder);
            targetFolder.AddChild(newFolder);
            newFolder.RefreshEmptyStatus();
            targetFolder.RefreshEmptyStatus();
            return newFolder;
        }

        internal static BundleVariantDataInfo CreateEmptyVariant(BundleVariantFolderInfo folder)
        {
            if (DataSourceIsReadOnly || folder == null) return null;

            string uniqueVariant = GetUniqueName(folder, "newvariant");
            string fullName = folder.m_Name.bundleName + "." + uniqueVariant;
            var variant = new BundleVariantDataInfo(fullName, folder);
            folder.AddChild(variant);
            variant.RefreshEmptyStatus();
            folder.ValidateVariants();
            folder.RefreshEmptyStatus();
            return variant;
        }

        internal static BundleVariantDataInfo HandleConvertToVariant(BundleDataInfo bundle)
        {
            if (DataSourceIsReadOnly || bundle == null || bundle is BundleVariantDataInfo)
            {
                return null;
            }

            bundle.EnsureAssetsLoaded();
            BundleFolderInfo parent = bundle.m_Parent ?? s_RootLevelBundles;
            string baseName = bundle.m_Name.bundleName;
            string oldShort = bundle.displayName;
            string variantName = "newvariant";
            string newFullName = baseName + "." + variantName;

            var variantFolder = new BundleVariantFolderInfo(baseName, parent);
            var variantChild = new BundleVariantDataInfo(newFullName, variantFolder);
            variantFolder.AddChild(variantChild);

            for (int i = 0; i < bundle.ConcreteAssets.Count; i++)
            {
                MoveAssetToBundle(bundle.ConcreteAssets[i], baseName, variantName);
            }

            bundle.UnregisterAllDependentAssets();
            parent.HandleChildRename(oldShort, string.Empty);
            parent.AddChild(variantFolder);

            ExecuteAssetMove();
            variantChild.RefreshAssetList();
            QueueForUpdate(variantFolder);
            return variantChild;
        }

        internal static bool HandleBundleRename(BundleTreeItem item, string newName)
        {
            if (DataSourceIsReadOnly || item == null || item.bundle == null || string.IsNullOrEmpty(newName))
            {
                return false;
            }

            string normalized = newName.ToLowerInvariant().Trim();
            if (string.IsNullOrEmpty(normalized) ||
                normalized[0] == '.' ||
                normalized[0] == '/' ||
                normalized[0] == '\\')
            {
                Debug.LogWarning("AssetBundleBrowser: Invalid bundle name '" + newName + "'.");
                return false;
            }

            if (string.Equals(normalized, item.bundle.displayName, StringComparison.Ordinal))
            {
                return false;
            }

            if (normalized.IndexOf('/') >= 0 || normalized.IndexOf('\\') >= 0 || normalized.IndexOf('.') >= 0)
            {
                Debug.LogWarning("AssetBundleBrowser: Bundle rename cannot contain '.', '/', or '\\'.");
                return false;
            }

            bool ok = item.bundle.HandleRename(normalized, 0);
            if (!ok)
            {
                Debug.LogWarning("AssetBundleBrowser: A sibling with name '" + normalized + "' already exists.");
                return false;
            }

            ExecuteAssetMove();
            QueueForUpdate(item.bundle);
            return true;
        }

        internal static void HandleBundleReparent(IList<BundleInfo> bundles, BundleFolderInfo targetFolder)
        {
            if (DataSourceIsReadOnly || bundles == null || bundles.Count == 0) return;

            BundleFolderInfo dest = targetFolder ?? s_RootLevelBundles;
            string destName = dest.m_Name.fullNativeName;

            for (int i = 0; i < bundles.Count; i++)
            {
                BundleInfo b = bundles[i];
                if (b == null || b == dest || b is BundleVariantDataInfo) continue;
                if (IsAncestorOf(b, dest)) continue;
                if (dest.GetChild(b.displayName) != null)
                {
                    Debug.LogWarning("AssetBundleBrowser: Target folder already contains '" + b.displayName + "'.");
                    continue;
                }

                b.HandleReparent(destName, dest);
            }

            ExecuteAssetMove();
            Rebuild();
        }

        internal static void HandleBundleMerge(IList<BundleInfo> bundles, BundleDataInfo target)
        {
            if (DataSourceIsReadOnly || bundles == null || target == null) return;

            for (int i = 0; i < bundles.Count; i++)
            {
                BundleInfo b = bundles[i];
                if (b == null || b == target) continue;
                b.HandleDelete(true, target.m_Name.bundleName, target.m_Name.variant);
            }

            ExecuteAssetMove();
            Rebuild();
        }

        internal static void HandleBundleDelete(IList<BundleInfo> bundles)
        {
            if (DataSourceIsReadOnly || bundles == null || bundles.Count == 0) return;

            for (int i = 0; i < bundles.Count; i++)
            {
                bundles[i]?.HandleDelete(true);
            }

            ExecuteAssetMove();
            Rebuild();
        }

        internal static void HandleDedupeBundles(IList<BundleInfo> bundles, bool onlyOverlappedAssets)
        {
            if (DataSourceIsReadOnly || bundles == null || bundles.Count == 0) return;

            var bundleDataList = new List<BundleDataInfo>();
            var visitedBundles = new HashSet<BundleDataInfo>();
            CollectBundleDataRecursive(bundles, bundleDataList, visitedBundles);
            if (bundleDataList.Count == 0) return;

            var dupCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            var dupAssets = new List<AssetInfo>();

            for (int b = 0; b < bundleDataList.Count; b++)
            {
                IReadOnlyList<AssetInfo> deps = bundleDataList[b].DependentAssets;
                for (int d = 0; d < deps.Count; d++)
                {
                    AssetInfo dep = deps[d];
                    if (!IsAssetDuplicated(dep.fullAssetName)) continue;

                    if (dupCounts.TryGetValue(dep.fullAssetName, out int count))
                    {
                        dupCounts[dep.fullAssetName] = count + 1;
                    }
                    else
                    {
                        dupCounts[dep.fullAssetName] = 1;
                        dupAssets.Add(dep);
                    }
                }
            }

            var toMove = new List<AssetInfo>();
            for (int i = 0; i < dupAssets.Count; i++)
            {
                AssetInfo a = dupAssets[i];
                if (!onlyOverlappedAssets || dupCounts[a.fullAssetName] > 1)
                {
                    toMove.Add(a);
                }
            }

            if (toMove.Count == 0) return;

            BundleInfo newBundle = CreateEmptyBundle(null, "duplicatedassets");
            if (newBundle == null) return;

            for (int i = 0; i < toMove.Count; i++)
            {
                MoveAssetToBundle(toMove[i], newBundle.m_Name.bundleName, newBundle.m_Name.variant);
            }

            ExecuteAssetMove();
            Rebuild();
        }

        private static void CollectBundleDataRecursive(
            IList<BundleInfo> source,
            List<BundleDataInfo> output,
            HashSet<BundleDataInfo> visited)
        {
            for (int i = 0; i < source.Count; i++)
            {
                BundleInfo b = source[i];
                if (b is BundleDataInfo data)
                {
                    if (visited.Add(data))
                    {
                        output.Add(data);
                    }
                }
                else if (b is BundleFolderInfo folder)
                {
                    CollectBundleDataFromFolder(folder, output, visited);
                }
            }
        }

        private static void CollectBundleDataFromFolder(
            BundleFolderInfo folder,
            List<BundleDataInfo> output,
            HashSet<BundleDataInfo> visited)
        {
            IReadOnlyList<BundleInfo> children = folder.Children;
            for (int i = 0; i < children.Count; i++)
            {
                if (children[i] is BundleDataInfo data)
                {
                    if (visited.Add(data))
                    {
                        output.Add(data);
                    }
                }
                else if (children[i] is BundleFolderInfo sub)
                {
                    CollectBundleDataFromFolder(sub, output, visited);
                }
            }
        }

        internal static void ScanFolderForSceneMix(string folderPath, ref bool hasScene, ref bool hasNonScene)
        {
            string[] guids = AssetDatabase.FindAssets(string.Empty, new[] { folderPath });
            if (guids == null) return;
            for (int i = 0; i < guids.Length; i++)
            {
                string p = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (AssetDatabase.IsValidFolder(p) || !ValidateAsset(p)) continue;
                if (AssetDatabase.GetMainAssetTypeAtPath(p) == typeof(SceneAsset)) hasScene = true;
                else hasNonScene = true;
            }
        }

        internal static void MoveAssetToBundle(AssetInfo asset, string bundleName, string variantName)
        {
            if (asset == null) return;
            MoveAssetToBundle(asset.fullAssetName, bundleName, variantName);
        }

        internal static void MoveAssetToBundle(string assetPath, string bundleName, string variantName)
        {
            if (string.IsNullOrEmpty(assetPath)) return;
            s_MoveData.Add(new ABMoveData
            {
                assetName = assetPath,
                bundleName = bundleName ?? string.Empty,
                variantName = variantName ?? string.Empty,
            });
        }

        internal static void ExecuteAssetMove(bool forceAct = true)
        {
            if (DataSourceIsReadOnly)
            {
                s_MoveData.Clear();
                return;
            }

            int count = s_MoveData.Count;
            if (count == 0)
            {
                if (forceAct)
                {
                    DataSource.RemoveUnusedAssetBundleNames();
                }
                return;
            }

            bool prevAutoRefresh = EditorPrefs.GetBool("kAutoRefresh", true);
            EditorPrefs.SetBool("kAutoRefresh", false);
            try
            {
                AssetDatabase.StartAssetEditing();
                try
                {
                    for (int i = 0; i < count; i++)
                    {
                        ABMoveData move = s_MoveData[i];
                        DataSource.SetAssetBundleNameAndVariant(move.assetName, move.bundleName, move.variantName);
                    }
                }
                finally
                {
                    AssetDatabase.StopAssetEditing();
                }

                s_MoveData.Clear();
                DataSource.RemoveUnusedAssetBundleNames();
            }
            finally
            {
                EditorPrefs.SetBool("kAutoRefresh", prevAutoRefresh);
            }
        }

        private static void QueueForUpdate(BundleInfo bundle)
        {
            if (bundle == null) return;
            for (int i = 0; i < s_BundlesToUpdate.Count; i++)
            {
                if (ReferenceEquals(s_BundlesToUpdate[i], bundle))
                {
                    return;
                }
            }
            s_BundlesToUpdate.Add(bundle);
        }

        private static bool IsAncestorOf(BundleInfo possibleAncestor, BundleInfo node)
        {
            BundleFolderInfo cur = node as BundleFolderInfo ?? node?.m_Parent;
            while (cur != null)
            {
                if (ReferenceEquals(cur, possibleAncestor)) return true;
                cur = cur.m_Parent;
            }
            return false;
        }

        internal static string SanitizeBundleToken(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "newbundle";
            string lower = raw.ToLowerInvariant().Trim();
            char[] chars = new char[lower.Length];
            int len = 0;
            for (int i = 0; i < lower.Length; i++)
            {
                char ch = lower[i];
                if (ch == '.' || ch == '/' || ch == '\\' || char.IsWhiteSpace(ch))
                {
                    chars[len++] = '_';
                }
                else
                {
                    chars[len++] = ch;
                }
            }
            string cleaned = new string(chars, 0, len).Trim('_');
            return string.IsNullOrEmpty(cleaned) ? "newbundle" : cleaned;
        }

        private static string GetUniqueName(BundleFolderInfo folder, string baseName)
        {
            if (folder.GetChild(baseName) == null)
            {
                return baseName;
            }
            int suffix = 1;
            while (true)
            {
                string candidate = baseName + suffix;
                if (folder.GetChild(candidate) == null)
                {
                    return candidate;
                }
                suffix++;
            }
        }

        internal static Texture2D GetFolderIcon()
        {
            if (s_FolderIcon == null)
            {
                s_FolderIcon = EditorGUIUtility.FindTexture("Folder Icon");
            }
            return s_FolderIcon;
        }

        internal static Texture2D GetBundleIcon()
        {
            if (s_BundleIcon == null)
            {
                s_BundleIcon = LoadPackageIcon(UnboundBasicIconPath, UnityBasicIconGuid, "Prefab Icon");
            }
            return s_BundleIcon;
        }

        internal static Texture2D GetSceneIcon()
        {
            if (s_SceneIcon == null)
            {
                s_SceneIcon = LoadPackageIcon(UnboundSceneIconPath, UnitySceneIconGuid, "SceneAsset Icon");
            }
            return s_SceneIcon;
        }

        private static Texture2D LoadPackageIcon(string preferredPath, string fallbackGuid, string builtinFallback)
        {
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(preferredPath);
            if (tex != null) return tex;

            string guidPath = AssetDatabase.GUIDToAssetPath(fallbackGuid);
            if (!string.IsNullOrEmpty(guidPath))
            {
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(guidPath);
                if (tex != null) return tex;
            }

            return EditorGUIUtility.FindTexture(builtinFallback);
        }
    }
}
