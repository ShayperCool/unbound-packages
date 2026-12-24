// Copyright (c) 2026 Unbound Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace AssetBundleBrowser
{
    /// <summary>
    /// TreeView row item representing either a tracked bundle file or a tracked bundle folder.
    /// </summary>
    internal sealed class InspectTreeItem : TreeViewItem
    {
        internal readonly string bundlePath;
        internal readonly string folderPath;
        internal readonly bool isFolder;
        internal readonly bool isTopLevel;

        internal InspectTreeItem(int id, int depth, string name, string bPath, string fPath, bool folder, bool topLevel)
            : base(id, depth, name)
        {
            bundlePath = bPath;
            folderPath = fPath;
            isFolder = folder;
            isTopLevel = topLevel;
        }
    }

    /// <summary>
    /// Left-pane Inspect tab TreeView listing added AssetBundle files and folders with remove buttons.
    /// </summary>
    internal sealed class InspectBundleTree : TreeView
    {
        private readonly AssetBundleInspectTab m_Tab;

        internal InspectBundleTree(TreeViewState state, AssetBundleInspectTab tab) : base(state)
        {
            m_Tab = tab;
            showBorder = true;
        }

        protected override bool CanMultiSelect(TreeViewItem item) => false;

        protected override TreeViewItem BuildRoot()
        {
            var root = new InspectTreeItem(-1, -1, "root", string.Empty, string.Empty, true, false);
            int nextId = 1;

            IReadOnlyList<string> paths = m_Tab.BundlePaths;
            for (int i = 0; i < paths.Count; i++)
            {
                string p = paths[i];
                if (string.IsNullOrEmpty(p)) continue;
                var item = new InspectTreeItem(nextId++, 0, Path.GetFileName(p), p, null, false, true);
                root.AddChild(item);
            }

            IReadOnlyList<AssetBundleInspectTab.InspectTabData.BundleFolderData> folders = m_Tab.BundleFolders;
            for (int f = 0; f < folders.Count; f++)
            {
                var folder = folders[f];
                if (folder == null || string.IsNullOrEmpty(folder.path)) continue;

                string folderName = Path.GetFileName(folder.path.TrimEnd('/', '\\'));
                if (string.IsNullOrEmpty(folderName)) folderName = folder.path;

                var folderItem = new InspectTreeItem(nextId++, 0, folderName, string.Empty, folder.path, true, true);
                List<string> discovered = m_Tab.EnumerateFolderBundles(folder);
                for (int c = 0; c < discovered.Count; c++)
                {
                    string childPath = discovered[c];
                    string relName = GetRelativeDisplayName(folder.path, childPath);
                    var childItem = new InspectTreeItem(nextId++, 1, relName, childPath, folder.path, false, false);
                    folderItem.AddChild(childItem);
                }

                root.AddChild(folderItem);
            }

            if (!root.hasChildren)
            {
                root.children = new List<TreeViewItem>();
            }

            SetupDepthsFromParentsAndChildren(root);
            return root;
        }

        protected override void RowGUI(RowGUIArgs args)
        {
            var item = args.item as InspectTreeItem;
            if (item == null)
            {
                base.RowGUI(args);
                return;
            }

            Rect rowRect = args.rowRect;
            if (item.isTopLevel)
            {
                Rect removeRect = new Rect(rowRect.xMax - 20f, rowRect.y + 1f, 18f, rowRect.height - 2f);
                if (GUI.Button(removeRect, "-", EditorStyles.miniButton))
                {
                    if (item.isFolder)
                    {
                        m_Tab.RemoveBundleFolder(item.folderPath);
                    }
                    else
                    {
                        m_Tab.RemoveBundlePath(item.bundlePath);
                    }
                    GUIUtility.ExitGUI();
                    return;
                }
                args.rowRect = new Rect(rowRect.x, rowRect.y, Mathf.Max(0f, rowRect.width - 22f), rowRect.height);
            }

            base.RowGUI(args);
        }

        protected override void SelectionChanged(IList<int> selectedIds)
        {
            if (selectedIds == null || selectedIds.Count == 0)
            {
                m_Tab.SelectBundle(null, null);
                return;
            }

            if (FindItem(selectedIds[0], rootItem) is InspectTreeItem item && !item.isFolder)
            {
                m_Tab.SelectBundle(item.bundlePath, item.folderPath);
            }
            else
            {
                m_Tab.SelectBundle(null, null);
            }
        }

        private static string GetRelativeDisplayName(string folderRoot, string fullFilePath)
        {
            string normRoot = folderRoot.Replace("\\", "/").TrimEnd('/');
            string normFile = fullFilePath.Replace("\\", "/");
            if (normFile.StartsWith(normRoot + "/", StringComparison.OrdinalIgnoreCase))
            {
                return normFile.Substring(normRoot.Length + 1);
            }
            return Path.GetFileName(fullFilePath);
        }
    }
}
