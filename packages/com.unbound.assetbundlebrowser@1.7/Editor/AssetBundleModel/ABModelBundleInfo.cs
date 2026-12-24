// Copyright (c) 2026 Unbound Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace AssetBundleBrowser.AssetBundleModel
{
    /// <summary>
    /// Parsed hierarchical bundle name: <c>[folder0/.../folderN/]shortName[.variant]</c>.
    /// </summary>
    internal sealed class BundleNameData
    {
        internal string fullNativeName { get; private set; }
        internal string bundleName { get; private set; }
        internal string shortName { get; private set; }
        internal string variant { get; private set; }
        internal readonly List<string> pathTokens = new List<string>(4);

        internal BundleNameData(string name)
        {
            SetName(name);
        }

        internal BundleNameData(string pathPrefix, string name)
        {
            string combined = string.IsNullOrEmpty(pathPrefix) ? name : pathPrefix + "/" + name;
            SetName(combined);
        }

        internal void SetName(string name)
        {
            pathTokens.Clear();
            if (string.IsNullOrEmpty(name))
            {
                fullNativeName = string.Empty;
                bundleName = string.Empty;
                shortName = string.Empty;
                variant = string.Empty;
                return;
            }

            int lastDot = name.LastIndexOf('.');
            if (lastDot >= 0)
            {
                bundleName = name.Substring(0, lastDot);
                variant = name.Substring(lastDot + 1);
            }
            else
            {
                bundleName = name;
                variant = string.Empty;
            }

            fullNativeName = string.IsNullOrEmpty(variant) ? bundleName : bundleName + "." + variant;

            int start = 0;
            int slashIdx = bundleName.IndexOf('/');
            while (slashIdx >= 0)
            {
                if (slashIdx > start)
                {
                    pathTokens.Add(bundleName.Substring(start, slashIdx - start));
                }
                start = slashIdx + 1;
                slashIdx = bundleName.IndexOf('/', start);
            }

            shortName = start < bundleName.Length ? bundleName.Substring(start) : string.Empty;
        }

        internal void SetBundleName(string newBundleName, string newVariant)
        {
            string full = string.IsNullOrEmpty(newVariant)
                ? (newBundleName ?? string.Empty)
                : (newBundleName ?? string.Empty) + "." + newVariant;
            SetName(full);
        }

        internal void SetVariant(string newVariant)
        {
            SetBundleName(bundleName, newVariant);
        }

        internal void PartialNameChange(string newToken, int indexFromEnd)
        {
            if (indexFromEnd == 0)
            {
                string prefix = BuildFolderPrefix();
                string nextBase = string.IsNullOrEmpty(prefix) ? newToken : prefix + "/" + newToken;
                SetBundleName(nextBase, variant);
                return;
            }

            int tokenIdx = pathTokens.Count - indexFromEnd;
            if (tokenIdx >= 0 && tokenIdx < pathTokens.Count)
            {
                pathTokens[tokenIdx] = newToken;
                string prefix = BuildFolderPrefix();
                string nextBase = string.IsNullOrEmpty(prefix) ? shortName : prefix + "/" + shortName;
                SetBundleName(nextBase, variant);
            }
        }

        private string BuildFolderPrefix()
        {
            if (pathTokens.Count == 0) return string.Empty;
            if (pathTokens.Count == 1) return pathTokens[0];
            return string.Join("/", pathTokens);
        }
    }

    /// <summary>
    /// Base class for all nodes in the AssetBundle Browser hierarchy (bundles, variants, folders).
    /// </summary>
    internal abstract class BundleInfo
    {
        internal BundleNameData m_Name;
        internal BundleFolderInfo m_Parent;
        internal bool m_Dirty;
        internal bool m_DoneUpdating;
        protected long m_TotalSize;
        protected MessageSystem.MessageState m_BundleMessages;
        protected readonly HashSet<string> m_BundleDependencies = new HashSet<string>(StringComparer.Ordinal);

        protected BundleInfo(string name, BundleFolderInfo parent)
        {
            m_Name = new BundleNameData(name);
            m_Parent = parent;
        }

        internal virtual string displayName => m_Name.shortName;
        internal int nameHashCode => m_Name.fullNativeName.GetHashCode();
        internal virtual bool dirty => m_Dirty;
        internal virtual bool doneUpdating => m_DoneUpdating;
        internal virtual long TotalSize() => m_TotalSize;
        internal virtual bool isSceneBundle => false;

        internal virtual MessageType HighestMessageLevel()
        {
            return m_BundleMessages.HighestMessageLevel();
        }

        internal virtual void SetMessageFlag(MessageSystem.MessageFlag flag, bool on)
        {
            m_BundleMessages.SetFlag(flag, on);
        }

        internal virtual bool HasMessageFlag(MessageSystem.MessageFlag flag)
        {
            return m_BundleMessages.IsSet(flag);
        }

        internal virtual List<MessageSystem.Message> GetMessages()
        {
            var list = new List<MessageSystem.Message>(4);
            AppendMessages(list);
            return list;
        }

        internal virtual void AppendMessages(List<MessageSystem.Message> output)
        {
            m_BundleMessages.AppendMessages(output);
        }

        internal virtual HashSet<string> GetDependencies()
        {
            return m_BundleDependencies;
        }

        internal abstract void RefreshAssetList();
        internal abstract void RefreshEmptyStatus();
        internal abstract void RefreshDuplication();
        internal abstract bool Update();
        internal abstract void AddAssetsToNode(AssetTreeItem node);
        internal abstract BundleTreeItem CreateTreeView(int depth);
        internal abstract bool HandleRename(string newName, int reverseDepth);
        internal abstract void HandleDelete(bool isRootOfDelete, string forcedNewName = "", string forcedNewVariant = "");
        internal abstract void HandleReparent(string parentName, BundleFolderInfo newParent = null);
        internal abstract bool DoesItemMatchSearch(string search);
        internal abstract void UnregisterAllDependentAssets();
    }

    /// <summary>
    /// Concrete AssetBundle node owning explicit and dependent assets.
    /// </summary>
    internal class BundleDataInfo : BundleInfo
    {
        protected readonly List<AssetInfo> m_ConcreteAssets = new List<AssetInfo>();
        protected readonly List<AssetInfo> m_DependentAssets = new List<AssetInfo>();
        protected readonly Dictionary<string, AssetInfo> m_DependentByPath = new Dictionary<string, AssetInfo>(StringComparer.Ordinal);
        protected bool m_IsSceneBundle;
        protected bool m_LoadedAssets;

        internal BundleDataInfo(string name, BundleFolderInfo parent) : base(name, parent)
        {
        }

        internal override bool isSceneBundle => m_IsSceneBundle;
        internal IReadOnlyList<AssetInfo> ConcreteAssets => m_ConcreteAssets;
        internal IReadOnlyList<AssetInfo> DependentAssets => m_DependentAssets;

        internal void EnsureAssetsLoaded()
        {
            if (!m_LoadedAssets)
            {
                RefreshAssetList();
            }
        }

        internal override void UnregisterAllDependentAssets()
        {
            for (int i = 0; i < m_DependentAssets.Count; i++)
            {
                Model.UnRegisterAsset(m_DependentAssets[i], m_Name.fullNativeName);
            }
        }

        internal override void RefreshAssetList()
        {
            UnregisterAllDependentAssets();
            m_ConcreteAssets.Clear();
            m_DependentAssets.Clear();
            m_DependentByPath.Clear();
            m_BundleDependencies.Clear();
            m_BundleMessages.Clear();
            m_TotalSize = 0L;
            m_IsSceneBundle = false;
            m_Dirty = false;
            m_LoadedAssets = true;

            string[] assetPaths = Model.DataSource.GetAssetPathsFromAssetBundle(m_Name.fullNativeName);
            if (assetPaths == null || assetPaths.Length == 0)
            {
                m_DoneUpdating = true;
                RefreshEmptyStatus();
                return;
            }

            m_DoneUpdating = false;
            Dictionary<string, AssetInfo> folderEntries = null;
            Dictionary<string, (bool hasScene, bool hasNonScene)> folderSceneMix = null;
            bool hasScene = false;
            bool hasNonScene = false;

            for (int i = 0; i < assetPaths.Length; i++)
            {
                string path = assetPaths[i];
                if (!Model.ValidateAsset(path))
                {
                    continue;
                }

                string explicitBundle = Model.DataSource.GetAssetBundleName(path);
                if (!string.IsNullOrEmpty(explicitBundle))
                {
                    var asset = new AssetInfo(path, m_Name.fullNativeName, false);
                    m_ConcreteAssets.Add(asset);
                    m_TotalSize += asset.fileSize;
                    if (asset.isScene) hasScene = true;
                    else hasNonScene = true;
                }
                else
                {
                    // Included via an ancestor folder assigned to this bundle
                    string ownerFolder = FindAssignedAncestorFolder(path);
                    AssetInfo folderAsset = null;
                    if (!string.IsNullOrEmpty(ownerFolder))
                    {
                        if (folderEntries == null)
                        {
                            folderEntries = new Dictionary<string, AssetInfo>(StringComparer.Ordinal);
                            folderSceneMix = new Dictionary<string, (bool, bool)>(StringComparer.Ordinal);
                        }
                        if (!folderEntries.TryGetValue(ownerFolder, out folderAsset))
                        {
                            folderAsset = new AssetInfo(ownerFolder, m_Name.fullNativeName, true);
                            folderEntries[ownerFolder] = folderAsset;
                            folderSceneMix[ownerFolder] = (false, false);
                            m_ConcreteAssets.Add(folderAsset);
                        }
                    }

                    if (!m_DependentByPath.TryGetValue(path, out AssetInfo depAsset))
                    {
                        depAsset = new AssetInfo(path, "auto", false, folderIncluded: true);
                        if (folderAsset != null)
                        {
                            depAsset.AddParent(folderAsset.fullAssetName);
                        }
                        m_DependentAssets.Add(depAsset);
                        m_DependentByPath[path] = depAsset;
                        m_TotalSize += depAsset.fileSize;
                        Model.RegisterAsset(depAsset, m_Name.fullNativeName);
                    }
                    else if (folderAsset != null)
                    {
                        depAsset.AddParent(folderAsset.fullAssetName);
                    }

                    if (depAsset.isScene) hasScene = true;
                    else hasNonScene = true;

                    if (!string.IsNullOrEmpty(ownerFolder) && folderSceneMix != null)
                    {
                        var mix = folderSceneMix[ownerFolder];
                        if (depAsset.isScene) mix.hasScene = true;
                        else mix.hasNonScene = true;
                        folderSceneMix[ownerFolder] = mix;
                    }
                }
            }

            m_IsSceneBundle = hasScene;

            if (hasScene && hasNonScene)
            {
                m_BundleMessages.SetFlag(MessageSystem.MessageFlag.SceneBundleConflict, true);
                for (int i = 0; i < m_ConcreteAssets.Count; i++)
                {
                    AssetInfo a = m_ConcreteAssets[i];
                    if (a.isFolder && folderSceneMix != null &&
                        folderSceneMix.TryGetValue(a.fullAssetName, out var mix) &&
                        mix.hasScene && mix.hasNonScene)
                    {
                        a.SetMessageFlag(MessageSystem.MessageFlag.DependencySceneConflict, true);
                    }
                    else
                    {
                        a.SetMessageFlag(MessageSystem.MessageFlag.SceneBundleConflict, true);
                    }
                }
            }

            RefreshEmptyStatus();
        }

        private static string FindAssignedAncestorFolder(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath))
            {
                return string.Empty;
            }

            int slash = assetPath.LastIndexOf('/');
            while (slash > 0)
            {
                string candidate = assetPath.Substring(0, slash);
                if (string.Equals(candidate, "Assets", StringComparison.OrdinalIgnoreCase))
                {
                    break;
                }

                string bundle = Model.DataSource.GetAssetBundleName(candidate);
                if (!string.IsNullOrEmpty(bundle))
                {
                    return candidate;
                }

                slash = candidate.LastIndexOf('/');
            }

            return string.Empty;
        }

        internal override void RefreshEmptyStatus()
        {
            bool empty = m_ConcreteAssets.Count == 0;
            m_BundleMessages.SetFlag(MessageSystem.MessageFlag.EmptyBundle, empty);
        }

        internal override void RefreshDuplication()
        {
            bool anyDup = false;
            for (int i = 0; i < m_DependentAssets.Count; i++)
            {
                AssetInfo dep = m_DependentAssets[i];
                bool duplicated = Model.IsAssetDuplicated(dep.fullAssetName);
                dep.SetMessageFlag(MessageSystem.MessageFlag.AssetsDuplicatedInMultBundles, duplicated);
                if (duplicated)
                {
                    anyDup = true;
                }
            }
            m_BundleMessages.SetFlag(MessageSystem.MessageFlag.AssetsDuplicatedInMultBundles, anyDup);
        }

        internal override bool Update()
        {
            if (!m_LoadedAssets)
            {
                RefreshAssetList();
            }

            if (m_DoneUpdating)
            {
                return true;
            }

            // Snapshot initial folder-included dependent assets so we gather their dependencies too.
            int initialFolderDepCount = m_DependentAssets.Count;

            for (int i = 0; i < m_ConcreteAssets.Count; i++)
            {
                AssetInfo asset = m_ConcreteAssets[i];
                if (!asset.isFolder)
                {
                    GatherDependenciesForAsset(asset);
                }
            }

            for (int i = 0; i < initialFolderDepCount; i++)
            {
                AssetInfo depAsset = m_DependentAssets[i];
                if (!depAsset.isFolder)
                {
                    GatherDependenciesForAsset(depAsset);
                }
            }

            m_DoneUpdating = true;
            return true;
        }

        private void GatherDependenciesForAsset(AssetInfo sourceAsset)
        {
            string[] deps = AssetDatabase.GetDependencies(sourceAsset.fullAssetName, true);
            if (deps == null || deps.Length == 0)
            {
                return;
            }

            for (int d = 0; d < deps.Length; d++)
            {
                string depPath = deps[d];
                if (string.IsNullOrEmpty(depPath) ||
                    string.Equals(depPath, sourceAsset.fullAssetName, StringComparison.Ordinal) ||
                    !Model.ValidateAsset(depPath))
                {
                    continue;
                }

                string implicitBundle = Model.DataSource.GetImplicitAssetBundleName(depPath);
                if (string.IsNullOrEmpty(implicitBundle))
                {
                    if (!m_DependentByPath.TryGetValue(depPath, out AssetInfo existing))
                    {
                        var depInfo = new AssetInfo(depPath, "auto", false);
                        depInfo.AddParent(sourceAsset.displayName);
                        m_DependentAssets.Add(depInfo);
                        m_DependentByPath[depPath] = depInfo;
                        m_TotalSize += depInfo.fileSize;
                        Model.RegisterAsset(depInfo, m_Name.fullNativeName);
                    }
                    else
                    {
                        existing.AddParent(sourceAsset.displayName);
                    }
                }
                else if (!string.Equals(implicitBundle, m_Name.bundleName, StringComparison.Ordinal) &&
                         !string.Equals(implicitBundle, m_Name.fullNativeName, StringComparison.Ordinal))
                {
                    m_BundleDependencies.Add(implicitBundle);
                }
            }
        }

        internal override void AddAssetsToNode(AssetTreeItem node)
        {
            if (node == null) return;
            for (int i = 0; i < m_ConcreteAssets.Count; i++)
            {
                node.AddChild(new AssetTreeItem(m_ConcreteAssets[i]));
            }
            for (int i = 0; i < m_DependentAssets.Count; i++)
            {
                node.AddChild(new AssetTreeItem(m_DependentAssets[i]));
            }
        }

        internal override BundleTreeItem CreateTreeView(int depth)
        {
            Texture2D icon = m_IsSceneBundle ? Model.GetSceneIcon() : Model.GetBundleIcon();
            return new BundleTreeItem(this, depth, icon);
        }

        protected void ApplyRenameAndMoveAssets(string newName, int tokenReverseDepth)
        {
            EnsureAssetsLoaded();
            UnregisterAllDependentAssets();
            m_Name.PartialNameChange(newName, tokenReverseDepth);

            for (int i = 0; i < m_ConcreteAssets.Count; i++)
            {
                Model.MoveAssetToBundle(m_ConcreteAssets[i], m_Name.bundleName, m_Name.variant);
            }

            m_LoadedAssets = false;
            m_DoneUpdating = false;
            m_Dirty = true;
        }

        internal override bool HandleRename(string newName, int reverseDepth)
        {
            string oldKey = displayName;

            if (reverseDepth == 0 && m_Parent != null && m_Parent.GetChild(newName) != null)
            {
                return false;
            }

            ApplyRenameAndMoveAssets(newName, reverseDepth);

            if (reverseDepth == 0 && m_Parent != null)
            {
                m_Parent.HandleChildRename(oldKey, displayName);
            }

            return true;
        }

        internal override void HandleDelete(bool isRootOfDelete, string forcedNewName = "", string forcedNewVariant = "")
        {
            EnsureAssetsLoaded();
            UnregisterAllDependentAssets();
            for (int i = 0; i < m_ConcreteAssets.Count; i++)
            {
                Model.MoveAssetToBundle(m_ConcreteAssets[i], forcedNewName, forcedNewVariant);
            }
            m_ConcreteAssets.Clear();
            m_DependentAssets.Clear();
            m_DependentByPath.Clear();

            if (isRootOfDelete && m_Parent != null)
            {
                m_Parent.HandleChildRename(displayName, string.Empty);
            }
        }

        internal override void HandleReparent(string parentName, BundleFolderInfo newParent = null)
        {
            EnsureAssetsLoaded();
            string oldKey = displayName;
            string newBase = string.IsNullOrEmpty(parentName) ? m_Name.shortName : parentName + "/" + m_Name.shortName;
            UnregisterAllDependentAssets();
            m_Name.SetBundleName(newBase, m_Name.variant);

            for (int i = 0; i < m_ConcreteAssets.Count; i++)
            {
                Model.MoveAssetToBundle(m_ConcreteAssets[i], m_Name.bundleName, m_Name.variant);
            }

            m_LoadedAssets = false;
            m_DoneUpdating = false;
            m_Dirty = true;

            if (newParent != null && newParent != m_Parent)
            {
                m_Parent?.HandleChildRename(oldKey, string.Empty);
                m_Parent = newParent;
                newParent.AddChild(this);
            }
        }

        internal override bool DoesItemMatchSearch(string search)
        {
            if (string.IsNullOrEmpty(search)) return true;
            if (m_Name.fullNativeName.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }
            for (int i = 0; i < m_ConcreteAssets.Count; i++)
            {
                if (m_ConcreteAssets[i].displayName.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            for (int i = 0; i < m_DependentAssets.Count; i++)
            {
                if (m_DependentAssets[i].displayName.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        internal bool HasAsset(string assetPath)
        {
            for (int i = 0; i < m_ConcreteAssets.Count; i++)
            {
                if (string.Equals(m_ConcreteAssets[i].fullAssetName, assetPath, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return m_DependentByPath.ContainsKey(assetPath);
        }
    }

    /// <summary>
    /// Variant child bundle belonging to a <see cref="BundleVariantFolderInfo"/>.
    /// </summary>
    internal sealed class BundleVariantDataInfo : BundleDataInfo
    {
        private static readonly HashSet<string> s_ScratchNamesA = new HashSet<string>(StringComparer.Ordinal);
        private static readonly HashSet<string> s_ScratchNamesB = new HashSet<string>(StringComparer.Ordinal);

        internal BundleVariantDataInfo(string name, BundleFolderInfo parent) : base(name, parent)
        {
        }

        internal override string displayName => m_Name.variant;

        internal override bool HandleRename(string newName, int reverseDepth)
        {
            if (reverseDepth == 0)
            {
                if (m_Parent != null && m_Parent.GetChild(newName) != null)
                {
                    return false;
                }

                EnsureAssetsLoaded();
                string oldKey = displayName;
                UnregisterAllDependentAssets();
                m_Name.SetVariant(newName);
                for (int i = 0; i < m_ConcreteAssets.Count; i++)
                {
                    Model.MoveAssetToBundle(m_ConcreteAssets[i], m_Name.bundleName, m_Name.variant);
                }
                m_LoadedAssets = false;
                m_DoneUpdating = false;
                m_Dirty = true;
                m_Parent?.HandleChildRename(oldKey, displayName);
                (m_Parent as BundleVariantFolderInfo)?.ValidateVariants();
                return true;
            }

            // Ancestor rename (variant folder or parent concrete folder): never check variant sibling collisions
            ApplyRenameAndMoveAssets(newName, reverseDepth - 1);
            return true;
        }

        internal bool FindContentMismatch(BundleVariantDataInfo other)
        {
            if (other == null) return false;

            s_ScratchNamesA.Clear();
            s_ScratchNamesB.Clear();

            CollectComparisonNames(this, s_ScratchNamesA);
            CollectComparisonNames(other, s_ScratchNamesB);

            bool mismatch = !s_ScratchNamesA.SetEquals(s_ScratchNamesB);
            m_BundleMessages.SetFlag(MessageSystem.MessageFlag.VariantBundleMismatch, mismatch);
            return mismatch;
        }

        private static void CollectComparisonNames(BundleVariantDataInfo info, HashSet<string> target)
        {
            for (int i = 0; i < info.m_ConcreteAssets.Count; i++)
            {
                AssetInfo concrete = info.m_ConcreteAssets[i];
                if (!concrete.isFolder)
                {
                    target.Add(concrete.displayName);
                }
            }

            for (int i = 0; i < info.m_DependentAssets.Count; i++)
            {
                AssetInfo dep = info.m_DependentAssets[i];
                if (dep.isFolderIncluded)
                {
                    target.Add(dep.displayName);
                }
            }
        }
    }

    /// <summary>
    /// Base class for folder nodes containing child <see cref="BundleInfo"/> entries.
    /// </summary>
    internal abstract class BundleFolderInfo : BundleInfo
    {
        protected readonly Dictionary<string, BundleInfo> m_Children = new Dictionary<string, BundleInfo>(StringComparer.Ordinal);
        protected readonly List<BundleInfo> m_ChildList = new List<BundleInfo>();

        protected BundleFolderInfo(string name, BundleFolderInfo parent) : base(name, parent)
        {
        }

        protected BundleFolderInfo(List<string> pathTokens, int depth, BundleFolderInfo parent)
            : base(JoinPrefix(pathTokens, depth), parent)
        {
        }

        private static string JoinPrefix(List<string> tokens, int depth)
        {
            if (tokens == null || depth <= 0) return string.Empty;
            int count = Math.Min(depth, tokens.Count);
            if (count == 1) return tokens[0];
            return string.Join("/", tokens.GetRange(0, count));
        }

        internal BundleInfo GetChild(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            return m_Children.TryGetValue(name, out BundleInfo child) ? child : null;
        }

        internal Dictionary<string, BundleInfo>.ValueCollection GetChildList()
        {
            return m_Children.Values;
        }

        internal IReadOnlyList<BundleInfo> Children => m_ChildList;
        internal int ChildCount => m_ChildList.Count;

        internal void AddChild(BundleInfo info)
        {
            if (info == null) return;
            string key = info.displayName;
            if (m_Children.TryGetValue(key, out BundleInfo existing))
            {
                if (ReferenceEquals(existing, info)) return;
                m_ChildList.Remove(existing);
            }
            m_Children[key] = info;
            m_ChildList.Add(info);
            info.m_Parent = this;
        }

        internal void ClearChildren()
        {
            UnregisterAllDependentAssets();
            m_Children.Clear();
            m_ChildList.Clear();
        }

        internal override void UnregisterAllDependentAssets()
        {
            for (int i = 0; i < m_ChildList.Count; i++)
            {
                m_ChildList[i].UnregisterAllDependentAssets();
            }
        }

        internal void HandleChildRename(string oldName, string newName)
        {
            if (!m_Children.TryGetValue(oldName, out BundleInfo child))
            {
                return;
            }
            m_Children.Remove(oldName);
            if (string.IsNullOrEmpty(newName))
            {
                m_ChildList.Remove(child);
            }
            else
            {
                m_Children[newName] = child;
            }
            RefreshEmptyStatus();
        }

        internal override void RefreshAssetList()
        {
            m_BundleDependencies.Clear();
            m_TotalSize = 0L;
            for (int i = 0; i < m_ChildList.Count; i++)
            {
                m_ChildList[i].RefreshAssetList();
            }
            RefreshEmptyStatus();
        }

        internal override void RefreshEmptyStatus()
        {
            bool empty = m_ChildList.Count == 0;
            if (!empty)
            {
                for (int i = 0; i < m_ChildList.Count; i++)
                {
                    BundleInfo c = m_ChildList[i];
                    if (c.HasMessageFlag(MessageSystem.MessageFlag.EmptyBundle) ||
                        c.HasMessageFlag(MessageSystem.MessageFlag.EmptyFolder))
                    {
                        empty = true;
                        break;
                    }
                }
            }
            m_BundleMessages.SetFlag(MessageSystem.MessageFlag.EmptyFolder, empty);
        }

        internal override void RefreshDuplication()
        {
            bool hasErrorChild = false;
            bool hasWarningChild = false;
            m_TotalSize = 0L;
            m_BundleDependencies.Clear();

            for (int i = 0; i < m_ChildList.Count; i++)
            {
                BundleInfo c = m_ChildList[i];
                c.RefreshDuplication();
                m_TotalSize += c.TotalSize();

                HashSet<string> childDeps = c.GetDependencies();
                if (childDeps != null && childDeps.Count > 0)
                {
                    foreach (string dep in childDeps)
                    {
                        m_BundleDependencies.Add(dep);
                    }
                }

                MessageType lvl = c.HighestMessageLevel();
                if (lvl == MessageType.Error) hasErrorChild = true;
                else if (lvl == MessageType.Warning) hasWarningChild = true;
            }

            m_BundleMessages.SetFlag(MessageSystem.MessageFlag.ErrorInChildren, hasErrorChild);
            m_BundleMessages.SetFlag(MessageSystem.MessageFlag.WarningInChildren, hasWarningChild);
            RefreshEmptyStatus();
        }

        internal override bool Update()
        {
            m_DoneUpdating = true;
            m_Dirty = false;
            for (int i = 0; i < m_ChildList.Count; i++)
            {
                BundleInfo c = m_ChildList[i];
                if (!c.Update())
                {
                    m_DoneUpdating = false;
                }
                if (c.dirty)
                {
                    m_Dirty = true;
                }
            }
            RefreshEmptyStatus();
            return m_DoneUpdating;
        }

        internal override void AddAssetsToNode(AssetTreeItem node)
        {
            for (int i = 0; i < m_ChildList.Count; i++)
            {
                m_ChildList[i].AddAssetsToNode(node);
            }
        }

        internal override bool HandleRename(string newName, int reverseDepth)
        {
            if (reverseDepth == 0 && m_Parent != null && m_Parent.GetChild(newName) != null)
            {
                return false;
            }

            string oldKey = displayName;
            m_Name.PartialNameChange(newName, reverseDepth);

            for (int i = 0; i < m_ChildList.Count; i++)
            {
                m_ChildList[i].HandleRename(newName, reverseDepth + 1);
            }

            if (reverseDepth == 0 && m_Parent != null)
            {
                m_Parent.HandleChildRename(oldKey, displayName);
            }
            return true;
        }

        internal override void HandleDelete(bool isRootOfDelete, string forcedNewName = "", string forcedNewVariant = "")
        {
            for (int i = m_ChildList.Count - 1; i >= 0; i--)
            {
                m_ChildList[i].HandleDelete(false, forcedNewName, forcedNewVariant);
            }
            m_Children.Clear();
            m_ChildList.Clear();

            if (isRootOfDelete && m_Parent != null)
            {
                m_Parent.HandleChildRename(displayName, string.Empty);
            }
        }

        internal override void HandleReparent(string parentName, BundleFolderInfo newParent = null)
        {
            string oldKey = displayName;
            string newFull = string.IsNullOrEmpty(parentName) ? m_Name.shortName : parentName + "/" + m_Name.shortName;
            m_Name.SetName(newFull);

            for (int i = 0; i < m_ChildList.Count; i++)
            {
                m_ChildList[i].HandleReparent(newFull, null);
            }

            if (newParent != null && newParent != m_Parent)
            {
                m_Parent?.HandleChildRename(oldKey, string.Empty);
                m_Parent = newParent;
                newParent.AddChild(this);
            }
        }

        internal override bool DoesItemMatchSearch(string search)
        {
            if (string.IsNullOrEmpty(search)) return true;
            if (displayName.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }
            for (int i = 0; i < m_ChildList.Count; i++)
            {
                if (m_ChildList[i].DoesItemMatchSearch(search))
                {
                    return true;
                }
            }
            return false;
        }
    }

    /// <summary>
    /// Concrete directory folder in the bundle hierarchy (separated by '/').
    /// </summary>
    internal sealed class BundleFolderConcreteInfo : BundleFolderInfo
    {
        internal BundleFolderConcreteInfo(string name, BundleFolderInfo parent) : base(name, parent)
        {
        }

        internal BundleFolderConcreteInfo(List<string> pathTokens, int depth, BundleFolderInfo parent)
            : base(pathTokens, depth, parent)
        {
        }

        internal override BundleTreeItem CreateTreeView(int depth)
        {
            var item = new BundleTreeItem(this, depth, Model.GetFolderIcon());
            for (int i = 0; i < m_ChildList.Count; i++)
            {
                item.AddChild(m_ChildList[i].CreateTreeView(depth + 1));
            }
            return item;
        }
    }

    /// <summary>
    /// Variant parent folder grouping multiple <see cref="BundleVariantDataInfo"/> siblings.
    /// </summary>
    internal sealed class BundleVariantFolderInfo : BundleFolderInfo
    {
        internal BundleVariantFolderInfo(string name, BundleFolderInfo parent) : base(name, parent)
        {
        }

        internal override bool isSceneBundle
        {
            get
            {
                for (int i = 0; i < m_ChildList.Count; i++)
                {
                    if (m_ChildList[i].isSceneBundle) return true;
                }
                return false;
            }
        }

        internal override BundleTreeItem CreateTreeView(int depth)
        {
            Texture2D icon = isSceneBundle ? Model.GetSceneIcon() : Model.GetBundleIcon();
            var item = new BundleTreeItem(this, depth, icon);
            for (int i = 0; i < m_ChildList.Count; i++)
            {
                item.AddChild(m_ChildList[i].CreateTreeView(depth + 1));
            }
            return item;
        }

        internal override void RefreshDuplication()
        {
            base.RefreshDuplication();
            ValidateVariants();
        }

        internal void ValidateVariants()
        {
            bool anyMismatch = false;
            if (m_ChildList.Count > 1)
            {
                var first = m_ChildList[0] as BundleVariantDataInfo;
                if (first != null)
                {
                    first.SetMessageFlag(MessageSystem.MessageFlag.VariantBundleMismatch, false);
                    for (int i = 1; i < m_ChildList.Count; i++)
                    {
                        var sibling = m_ChildList[i] as BundleVariantDataInfo;
                        if (sibling != null && sibling.FindContentMismatch(first))
                        {
                            anyMismatch = true;
                        }
                    }
                    if (anyMismatch)
                    {
                        first.SetMessageFlag(MessageSystem.MessageFlag.VariantBundleMismatch, true);
                    }
                }
            }
            else if (m_ChildList.Count == 1)
            {
                m_ChildList[0].SetMessageFlag(MessageSystem.MessageFlag.VariantBundleMismatch, false);
            }

            m_BundleMessages.SetFlag(MessageSystem.MessageFlag.VariantBundleMismatch, anyMismatch);
        }

        internal override bool HandleRename(string newName, int reverseDepth)
        {
            if (reverseDepth == 0 && m_Parent != null && m_Parent.GetChild(newName) != null)
            {
                return false;
            }

            string oldKey = displayName;
            m_Name.PartialNameChange(newName, reverseDepth);

            for (int i = 0; i < m_ChildList.Count; i++)
            {
                m_ChildList[i].HandleRename(newName, reverseDepth + 1);
            }

            if (reverseDepth == 0 && m_Parent != null)
            {
                m_Parent.HandleChildRename(oldKey, displayName);
            }
            return true;
        }

        internal override void HandleReparent(string parentName, BundleFolderInfo newParent = null)
        {
            string oldKey = displayName;
            string newFull = string.IsNullOrEmpty(parentName) ? m_Name.shortName : parentName + "/" + m_Name.shortName;
            m_Name.SetName(newFull);

            for (int i = 0; i < m_ChildList.Count; i++)
            {
                if (m_ChildList[i] is BundleVariantDataInfo variantChild)
                {
                    variantChild.EnsureAssetsLoaded();
                    variantChild.UnregisterAllDependentAssets();
                    variantChild.m_Name.SetBundleName(newFull, variantChild.m_Name.variant);
                    for (int a = 0; a < variantChild.ConcreteAssets.Count; a++)
                    {
                        Model.MoveAssetToBundle(variantChild.ConcreteAssets[a], variantChild.m_Name.bundleName, variantChild.m_Name.variant);
                    }
                    variantChild.m_Dirty = true;
                }
            }

            if (newParent != null && newParent != m_Parent)
            {
                m_Parent?.HandleChildRename(oldKey, string.Empty);
                m_Parent = newParent;
                newParent.AddChild(this);
            }
        }
    }
}
