// Copyright (c) 2026 Unbound Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using AssetBundleBrowser.AssetBundleModel;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace AssetBundleBrowser
{
    /// <summary>
    /// TreeView item representing an explicit or implicit asset inside the selected bundle(s).
    /// </summary>
    internal sealed class AssetTreeItem : TreeViewItem
    {
        internal readonly AssetInfo asset;
        internal Color itemColor;

        internal AssetTreeItem() : base(-1, -1, "root")
        {
            asset = null;
            itemColor = Color.white;
        }

        internal AssetTreeItem(AssetInfo a)
            : base(a != null ? a.fullAssetName.GetHashCode() : 0, 0, a != null ? a.displayName : string.Empty)
        {
            asset = a;
            itemColor = a != null ? a.GetColor() : Color.white;
            if (a != null && !string.IsNullOrEmpty(a.fullAssetName))
            {
                icon = AssetDatabase.GetCachedIcon(a.fullAssetName) as Texture2D;
            }
        }
    }

    /// <summary>
    /// Four-column sortable Asset list panel (Asset, Bundle, Size, Message) for the Configure tab.
    /// </summary>
    internal sealed class AssetListTree : TreeView
    {
        private enum SortColumn
        {
            Asset = 0,
            Bundle = 1,
            Size = 2,
            Message = 3,
        }

        private readonly AssetBundleManageTab m_Controller;
        private readonly List<BundleInfo> m_SourceBundles = new List<BundleInfo>();
        private readonly List<AssetTreeItem> m_SortBuffer = new List<AssetTreeItem>();

        internal AssetListTree(TreeViewState state, MultiColumnHeaderState mchState, AssetBundleManageTab controller)
            : base(state, new MultiColumnHeader(mchState))
        {
            m_Controller = controller;
            showBorder = true;
            showAlternatingRowBackgrounds = true;
            multiColumnHeader.sortingChanged += OnSortingChanged;
        }

        internal static MultiColumnHeaderState CreateDefaultMultiColumnHeaderState()
        {
            var columns = new[]
            {
                new MultiColumnHeaderState.Column
                {
                    headerContent = new GUIContent("Asset", "Short name of asset. Select to inspect full path."),
                    headerTextAlignment = TextAlignment.Left,
                    sortedAscending = true,
                    sortingArrowAlignment = TextAlignment.Right,
                    width = 220f,
                    minWidth = 80f,
                    autoResize = true,
                    allowToggleVisibility = false,
                },
                new MultiColumnHeaderState.Column
                {
                    headerContent = new GUIContent("Bundle", "Explicit bundle name or 'auto' for implicit dependencies."),
                    headerTextAlignment = TextAlignment.Left,
                    sortedAscending = true,
                    sortingArrowAlignment = TextAlignment.Right,
                    width = 140f,
                    minWidth = 60f,
                    autoResize = true,
                    allowToggleVisibility = true,
                },
                new MultiColumnHeaderState.Column
                {
                    headerContent = new GUIContent("Size", "Uncompressed source asset size on disk."),
                    headerTextAlignment = TextAlignment.Left,
                    sortedAscending = true,
                    sortingArrowAlignment = TextAlignment.Right,
                    width = 75f,
                    minWidth = 50f,
                    autoResize = false,
                    allowToggleVisibility = true,
                },
                new MultiColumnHeaderState.Column
                {
                    headerContent = new GUIContent("!", "Diagnostic message severity."),
                    headerTextAlignment = TextAlignment.Center,
                    sortedAscending = true,
                    sortingArrowAlignment = TextAlignment.Right,
                    width = 30f,
                    minWidth = 24f,
                    maxWidth = 36f,
                    autoResize = false,
                    allowToggleVisibility = true,
                },
            };

            return new MultiColumnHeaderState(columns);
        }

        internal void SetSelectedBundles(IList<BundleInfo> bundles)
        {
            m_SourceBundles.Clear();
            if (bundles != null)
            {
                for (int i = 0; i < bundles.Count; i++)
                {
                    if (bundles[i] != null)
                    {
                        m_SourceBundles.Add(bundles[i]);
                    }
                }
            }
            Reload();
            m_Controller.SetSelectedItems(null);
        }

        internal void Update()
        {
            bool anyDirty = false;
            for (int i = 0; i < m_SourceBundles.Count; i++)
            {
                if (m_SourceBundles[i].dirty)
                {
                    anyDirty = true;
                    break;
                }
            }
            if (anyDirty)
            {
                Reload();
            }
        }

        protected override TreeViewItem BuildRoot()
        {
            var root = new AssetTreeItem();
            var seenPaths = new HashSet<string>(StringComparer.Ordinal);

            for (int i = 0; i < m_SourceBundles.Count; i++)
            {
                var tempNode = new AssetTreeItem();
                m_SourceBundles[i].AddAssetsToNode(tempNode);
                if (tempNode.hasChildren)
                {
                    for (int c = 0; c < tempNode.children.Count; c++)
                    {
                        if (tempNode.children[c] is AssetTreeItem item &&
                            item.asset != null &&
                            seenPaths.Add(item.asset.fullAssetName))
                        {
                            root.AddChild(item);
                        }
                    }
                }
            }

            if (!root.hasChildren)
            {
                root.children = new List<TreeViewItem>();
            }
            else
            {
                SortChildren(root);
            }

            return root;
        }

        protected override bool DoesItemMatchSearch(TreeViewItem item, string search)
        {
            if (string.IsNullOrEmpty(search)) return true;
            if (item is AssetTreeItem ati && ati.asset != null)
            {
                return ati.asset.displayName.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                       ati.asset.fullAssetName.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                       ati.asset.bundleName.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
            }
            return base.DoesItemMatchSearch(item, search);
        }

        protected override void RowGUI(RowGUIArgs args)
        {
            var ati = args.item as AssetTreeItem;
            if (ati == null || ati.asset == null)
            {
                base.RowGUI(args);
                return;
            }

            Color prevColor = GUI.color;
            GUI.color = ati.itemColor;

            int visibleCount = args.GetNumVisibleColumns();
            for (int i = 0; i < visibleCount; i++)
            {
                Rect cellRect = args.GetCellRect(i);
                CenterRectUsingSingleLineHeight(ref cellRect);
                int colIdx = args.GetColumn(i);

                switch ((SortColumn)colIdx)
                {
                    case SortColumn.Asset:
                        if (ati.icon != null)
                        {
                            Rect iconRect = new Rect(cellRect.x + 2f, cellRect.y, 16f, 16f);
                            GUI.DrawTexture(iconRect, ati.icon, ScaleMode.ScaleToFit);
                            cellRect.xMin += 20f;
                        }
                        DefaultGUI.Label(cellRect, ati.asset.displayName, args.selected, args.focused);
                        break;

                    case SortColumn.Bundle:
                        DefaultGUI.Label(cellRect, ati.asset.bundleName, args.selected, args.focused);
                        break;

                    case SortColumn.Size:
                        DefaultGUI.Label(cellRect, ati.asset.GetSizeString(), args.selected, args.focused);
                        break;

                    case SortColumn.Message:
                        Texture2D msgIcon = MessageSystem.GetIcon(ati.asset.HighestMessageLevel());
                        if (msgIcon != null)
                        {
                            Rect iconRect = new Rect(cellRect.x + (cellRect.width - 16f) * 0.5f, cellRect.y, 16f, 16f);
                            GUI.DrawTexture(iconRect, msgIcon, ScaleMode.ScaleToFit);
                        }
                        break;
                }
            }

            GUI.color = prevColor;
        }

        protected override void SelectionChanged(IList<int> selectedIds)
        {
            var selectedAssets = new List<AssetInfo>();
            var selectedObjects = new List<UnityEngine.Object>();

            if (selectedIds != null)
            {
                for (int i = 0; i < selectedIds.Count; i++)
                {
                    if (FindItem(selectedIds[i], rootItem) is AssetTreeItem ati && ati.asset != null)
                    {
                        selectedAssets.Add(ati.asset);
                        UnityEngine.Object obj = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(ati.asset.fullAssetName);
                        if (obj != null)
                        {
                            selectedObjects.Add(obj);
                        }
                    }
                }
            }

            if (selectedObjects.Count > 0)
            {
                Selection.objects = selectedObjects.ToArray();
                EditorGUIUtility.PingObject(selectedObjects[0]);
            }

            m_Controller.SetSelectedItems(selectedAssets);
        }

        protected override void DoubleClickedItem(int id)
        {
            if (FindItem(id, rootItem) is AssetTreeItem ati && ati.asset != null)
            {
                UnityEngine.Object obj = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(ati.asset.fullAssetName);
                if (obj != null)
                {
                    Selection.activeObject = obj;
                    EditorGUIUtility.PingObject(obj);
                }
            }
        }

        protected override void KeyEvent()
        {
            if (Model.DataSourceIsReadOnly) return;

            Event evt = Event.current;
            if (evt.type == EventType.KeyDown &&
                (evt.keyCode == KeyCode.Delete || evt.keyCode == KeyCode.Backspace))
            {
                RemoveSelectedExplicitAssets();
                evt.Use();
            }
        }

        protected override void ContextClickedItem(int id)
        {
            if (Model.DataSourceIsReadOnly) return;

            var removable = CollectSelectedExplicitAssets();
            if (removable.Count == 0) return;

            var menu = new GenericMenu();
            menu.AddItem(
                new GUIContent(removable.Count == 1 ? "Remove asset from bundle" : "Remove assets from bundle"),
                false,
                () => RemoveExplicitAssets(removable));
            menu.ShowAsContext();
        }

        protected override DragAndDropVisualMode HandleDragAndDrop(DragAndDropArgs args)
        {
            if (Model.DataSourceIsReadOnly || m_SourceBundles.Count != 1)
            {
                return DragAndDropVisualMode.Rejected;
            }

            var targetBundle = m_SourceBundles[0] as BundleDataInfo;
            if (targetBundle == null)
            {
                return DragAndDropVisualMode.Rejected;
            }

            string[] paths = DragAndDrop.paths;
            if (paths == null || paths.Length == 0)
            {
                return DragAndDropVisualMode.None;
            }

            var valid = new List<string>(paths.Length);
            bool hasScene = false;
            bool hasNonScene = false;

            for (int i = 0; i < paths.Length; i++)
            {
                string p = paths[i];
                if (AssetDatabase.IsValidFolder(p))
                {
                    valid.Add(p);
                    Model.ScanFolderForSceneMix(p, ref hasScene, ref hasNonScene);
                }
                else if (Model.ValidateAsset(p))
                {
                    valid.Add(p);
                    if (AssetDatabase.GetMainAssetTypeAtPath(p) == typeof(SceneAsset)) hasScene = true;
                    else hasNonScene = true;
                }
            }

            if (valid.Count == 0 || (hasScene && hasNonScene))
            {
                return DragAndDropVisualMode.Rejected;
            }

            if (targetBundle.ConcreteAssets.Count > 0)
            {
                if (targetBundle.isSceneBundle && hasNonScene) return DragAndDropVisualMode.Rejected;
                if (!targetBundle.isSceneBundle && hasScene) return DragAndDropVisualMode.Rejected;
            }

            if (args.performDrop)
            {
                for (int i = 0; i < valid.Count; i++)
                {
                    Model.MoveAssetToBundle(valid[i], targetBundle.m_Name.bundleName, targetBundle.m_Name.variant);
                }
                Model.ExecuteAssetMove();
                m_Controller.ForceReloadData();
            }

            return DragAndDropVisualMode.Copy;
        }

        private List<AssetInfo> CollectSelectedExplicitAssets()
        {
            var list = new List<AssetInfo>();
            IList<int> sel = GetSelection();
            if (sel != null)
            {
                for (int i = 0; i < sel.Count; i++)
                {
                    if (FindItem(sel[i], rootItem) is AssetTreeItem ati &&
                        ati.asset != null &&
                        !ati.asset.IsImplicit)
                    {
                        list.Add(ati.asset);
                    }
                }
            }
            return list;
        }

        private void RemoveSelectedExplicitAssets()
        {
            RemoveExplicitAssets(CollectSelectedExplicitAssets());
        }

        private void RemoveExplicitAssets(List<AssetInfo> assets)
        {
            if (assets == null || assets.Count == 0) return;

            for (int i = 0; i < assets.Count; i++)
            {
                Model.MoveAssetToBundle(assets[i], string.Empty, string.Empty);
            }
            Model.ExecuteAssetMove();
            m_Controller.ForceReloadData();
        }

        private void OnSortingChanged(MultiColumnHeader header)
        {
            if (rootItem != null && rootItem.hasChildren)
            {
                SortChildren(rootItem);
                Repaint();
            }
        }

        private void SortChildren(TreeViewItem root)
        {
            if (root == null || !root.hasChildren || root.children.Count <= 1) return;

            int sortedCol = multiColumnHeader.sortedColumnIndex;
            if (sortedCol < 0) return;
            bool ascending = multiColumnHeader.IsSortedAscending(sortedCol);
            var col = (SortColumn)sortedCol;

            m_SortBuffer.Clear();
            for (int i = 0; i < root.children.Count; i++)
            {
                if (root.children[i] is AssetTreeItem ati)
                {
                    m_SortBuffer.Add(ati);
                }
            }

            m_SortBuffer.Sort((a, b) => CompareItems(a, b, col, ascending));

            root.children.Clear();
            for (int i = 0; i < m_SortBuffer.Count; i++)
            {
                root.children.Add(m_SortBuffer[i]);
            }
            m_SortBuffer.Clear();
        }

        private static int CompareItems(AssetTreeItem a, AssetTreeItem b, SortColumn col, bool ascending)
        {
            int cmp;
            switch (col)
            {
                case SortColumn.Asset:
                    cmp = string.Compare(a.asset.displayName, b.asset.displayName, StringComparison.OrdinalIgnoreCase);
                    break;
                case SortColumn.Bundle:
                    cmp = string.Compare(a.asset.bundleName, b.asset.bundleName, StringComparison.OrdinalIgnoreCase);
                    break;
                case SortColumn.Size:
                    cmp = a.asset.fileSize.CompareTo(b.asset.fileSize);
                    break;
                case SortColumn.Message:
                    cmp = ((int)a.asset.HighestMessageLevel()).CompareTo((int)b.asset.HighestMessageLevel());
                    break;
                default:
                    cmp = 0;
                    break;
            }
            return ascending ? cmp : -cmp;
        }
    }
}
