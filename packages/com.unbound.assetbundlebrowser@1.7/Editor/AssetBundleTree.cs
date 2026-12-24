// Copyright (c) 2026 Unbound Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using System.IO;
using AssetBundleBrowser.AssetBundleModel;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace AssetBundleBrowser
{
    /// <summary>
    /// TreeView row item wrapping a <see cref="BundleInfo"/> node.
    /// </summary>
    internal sealed class BundleTreeItem : TreeViewItem
    {
        internal readonly BundleInfo bundle;

        internal BundleTreeItem(BundleInfo b, int depth, Texture2D itemIcon)
            : base(b != null ? b.nameHashCode : 0, depth, b != null ? b.displayName : string.Empty)
        {
            bundle = b;
            icon = itemIcon;
        }
    }

    /// <summary>
    /// Left-pane hierarchical AssetBundle TreeView with inline rename, context menus,
    /// severity badges, search filtering, and drag-and-drop editing.
    /// </summary>
    internal sealed class AssetBundleTree : TreeView
    {
        private static readonly Color s_VariantFolderTint = new Color(0.65f, 0.65f, 0.65f, 1f);
        private const string DragDataKey = "AssetBundleBrowser.BundleDrag";

        private readonly AssetBundleManageTab m_Controller;
        private readonly List<BundleInfo> m_SelectedScratch = new List<BundleInfo>();
        private bool m_ContextOnItem;

        internal AssetBundleTree(TreeViewState state, AssetBundleManageTab controller) : base(state)
        {
            m_Controller = controller;
            showBorder = true;
        }

        protected override bool CanMultiSelect(TreeViewItem item) => true;

        protected override bool CanRename(TreeViewItem item)
        {
            if (Model.DataSourceIsReadOnly) return false;
            return item != null && item.displayName != null;
        }

        protected override TreeViewItem BuildRoot()
        {
            BundleTreeItem root = Model.CreateBundleTreeView();
            if (root.children == null)
            {
                root.children = new List<TreeViewItem>();
            }
            SetupDepthsFromParentsAndChildren(root);
            return root;
        }

        protected override bool DoesItemMatchSearch(TreeViewItem item, string search)
        {
            if (string.IsNullOrEmpty(search)) return true;
            if (item is BundleTreeItem bti && bti.bundle != null)
            {
                return bti.bundle.DoesItemMatchSearch(search);
            }
            return base.DoesItemMatchSearch(item, search);
        }

        protected override void RowGUI(RowGUIArgs args)
        {
            var bti = args.item as BundleTreeItem;
            if (bti == null || bti.bundle == null)
            {
                base.RowGUI(args);
                return;
            }

            Color prevColor = GUI.color;
            if (bti.bundle is BundleVariantFolderInfo)
            {
                GUI.color = s_VariantFolderTint;
            }

            MessageType severity = bti.bundle.HighestMessageLevel();
            Texture2D severityIcon = MessageSystem.GetIcon(severity);

            Rect rowRect = args.rowRect;
            if (severityIcon != null)
            {
                Rect iconRect = new Rect(rowRect.xMax - 18f, rowRect.y + 1f, 16f, 16f);
                GUI.DrawTexture(iconRect, severityIcon, ScaleMode.ScaleToFit);
                args.rowRect = new Rect(rowRect.x, rowRect.y, Mathf.Max(0f, rowRect.width - 20f), rowRect.height);
            }

            base.RowGUI(args);
            GUI.color = prevColor;
        }

        protected override void SelectionChanged(IList<int> selectedIds)
        {
            m_SelectedScratch.Clear();
            if (selectedIds != null)
            {
                for (int i = 0; i < selectedIds.Count; i++)
                {
                    if (FindItem(selectedIds[i], rootItem) is BundleTreeItem item && item.bundle != null)
                    {
                        m_SelectedScratch.Add(item.bundle);
                    }
                }
            }
            m_Controller.UpdateSelectedBundles(m_SelectedScratch);
        }

        internal void RefreshSelection()
        {
            SelectionChanged(GetSelection());
        }

        protected override void KeyEvent()
        {
            if (Model.DataSourceIsReadOnly) return;

            Event evt = Event.current;
            if (evt.type == EventType.KeyDown &&
                (evt.keyCode == KeyCode.Delete || evt.keyCode == KeyCode.Backspace))
            {
                IList<int> sel = GetSelection();
                if (sel != null && sel.Count > 0)
                {
                    DeleteSelectedBundles();
                    evt.Use();
                }
            }
        }

        protected override void RenameEnded(RenameEndedArgs args)
        {
            if (!args.acceptedRename || string.IsNullOrEmpty(args.newName))
            {
                return;
            }

            if (FindItem(args.itemID, rootItem) is BundleTreeItem item)
            {
                if (Model.HandleBundleRename(item, args.newName))
                {
                    ReloadAndSelect(item.bundle.nameHashCode, false);
                }
            }
        }

        protected override void ContextClicked()
        {
            if (m_ContextOnItem)
            {
                m_ContextOnItem = false;
                return;
            }

            var menu = new GenericMenu();
            if (!Model.DataSourceIsReadOnly)
            {
                menu.AddItem(new GUIContent("Add new bundle"), false, () => CreateNewBundle(null));
                menu.AddItem(new GUIContent("Add new folder"), false, () => CreateNewFolder(null));
            }
            menu.AddItem(new GUIContent("Reload all data"), false, () => m_Controller.ForceReloadData());
            menu.ShowAsContext();
        }

        protected override void ContextClickedItem(int id)
        {
            m_ContextOnItem = true;

            var selectedBundles = CollectSelectedBundles();
            if (selectedBundles.Count == 0)
            {
                if (FindItem(id, rootItem) is BundleTreeItem single && single.bundle != null)
                {
                    selectedBundles.Add(single.bundle);
                }
            }

            var menu = new GenericMenu();
            if (Model.DataSourceIsReadOnly)
            {
                menu.AddItem(new GUIContent("Reload all data"), false, () => m_Controller.ForceReloadData());
                menu.ShowAsContext();
                return;
            }

            if (selectedBundles.Count == 1)
            {
                BundleInfo target = selectedBundles[0];
                if (target is BundleFolderConcreteInfo folder)
                {
                    menu.AddItem(new GUIContent("Add new bundle"), false, () => CreateNewBundle(folder));
                    menu.AddItem(new GUIContent("Add new folder"), false, () => CreateNewFolder(folder));
                    menu.AddItem(new GUIContent("Rename"), false, () => BeginRenameById(id));
                    menu.AddItem(new GUIContent("Delete"), false, () => DeleteBundles(selectedBundles));
                }
                else if (target is BundleVariantFolderInfo variantFolder)
                {
                    menu.AddItem(new GUIContent("Add new variant"), false, () => CreateNewVariant(variantFolder));
                    menu.AddItem(new GUIContent("Rename"), false, () => BeginRenameById(id));
                    menu.AddItem(new GUIContent("Delete"), false, () => DeleteBundles(selectedBundles));
                }
                else if (target is BundleVariantDataInfo)
                {
                    menu.AddItem(new GUIContent("Rename"), false, () => BeginRenameById(id));
                    menu.AddItem(new GUIContent("Delete"), false, () => DeleteBundles(selectedBundles));
                }
                else if (target is BundleDataInfo dataInfo)
                {
                    menu.AddItem(new GUIContent("Convert to variant"), false, () => ConvertToVariant(dataInfo));
                    menu.AddItem(new GUIContent("Rename"), false, () => BeginRenameById(id));
                    menu.AddItem(new GUIContent("Delete"), false, () => DeleteBundles(selectedBundles));
                }

                if (HasDuplicatedAssets(target))
                {
                    menu.AddSeparator(string.Empty);
                    menu.AddItem(
                        new GUIContent("Move duplicates to new bundle"),
                        false,
                        () =>
                        {
                            Model.HandleDedupeBundles(selectedBundles, false);
                            ReloadAndSelect(0, false);
                        });
                }
            }
            else if (selectedBundles.Count > 1)
            {
                menu.AddItem(new GUIContent("Delete"), false, () => DeleteBundles(selectedBundles));

                bool anyDup = false;
                for (int i = 0; i < selectedBundles.Count; i++)
                {
                    if (HasDuplicatedAssets(selectedBundles[i]))
                    {
                        anyDup = true;
                        break;
                    }
                }

                if (anyDup)
                {
                    menu.AddSeparator(string.Empty);
                    menu.AddItem(
                        new GUIContent("Move duplicates to new bundle"),
                        false,
                        () =>
                        {
                            Model.HandleDedupeBundles(selectedBundles, false);
                            ReloadAndSelect(0, false);
                        });
                    menu.AddItem(
                        new GUIContent("Move shared duplicates to new bundle"),
                        false,
                        () =>
                        {
                            Model.HandleDedupeBundles(selectedBundles, true);
                            ReloadAndSelect(0, false);
                        });
                }
            }

            menu.ShowAsContext();
        }

        private static bool HasDuplicatedAssets(BundleInfo info)
        {
            if (info == null) return false;
            return info.HasMessageFlag(MessageSystem.MessageFlag.AssetsDuplicatedInMultBundles) ||
                   info.HasMessageFlag(MessageSystem.MessageFlag.WarningInChildren);
        }

        private List<BundleInfo> CollectSelectedBundles()
        {
            var list = new List<BundleInfo>();
            IList<int> ids = GetSelection();
            if (ids != null)
            {
                for (int i = 0; i < ids.Count; i++)
                {
                    if (FindItem(ids[i], rootItem) is BundleTreeItem bti && bti.bundle != null)
                    {
                        list.Add(bti.bundle);
                    }
                }
            }
            return list;
        }

        private void CreateNewBundle(BundleFolderInfo parent)
        {
            BundleInfo created = Model.CreateEmptyBundle(parent);
            if (created != null)
            {
                ReloadAndSelect(created.nameHashCode, true);
            }
        }

        private void CreateNewFolder(BundleFolderInfo parent)
        {
            BundleFolderConcreteInfo created = Model.CreateEmptyBundleFolder(parent);
            if (created != null)
            {
                ReloadAndSelect(created.nameHashCode, true);
            }
        }

        private void CreateNewVariant(BundleVariantFolderInfo parent)
        {
            BundleVariantDataInfo created = Model.CreateEmptyVariant(parent);
            if (created != null)
            {
                ReloadAndSelect(created.nameHashCode, true);
            }
        }

        private void ConvertToVariant(BundleDataInfo bundle)
        {
            BundleVariantDataInfo created = Model.HandleConvertToVariant(bundle);
            if (created != null)
            {
                ReloadAndSelect(created.nameHashCode, true);
            }
        }

        private void DeleteSelectedBundles()
        {
            DeleteBundles(CollectSelectedBundles());
        }

        private void DeleteBundles(List<BundleInfo> bundles)
        {
            if (bundles == null || bundles.Count == 0) return;
            Model.HandleBundleDelete(bundles);
            ReloadAndSelect(0, false);
        }

        private void BeginRenameById(int id)
        {
            TreeViewItem item = FindItem(id, rootItem);
            if (item != null)
            {
                BeginRename(item);
            }
        }

        internal void ReloadAndSelect(int hashCode, bool rename)
        {
            Reload();
            if (hashCode != 0)
            {
                SetSelection(new List<int> { hashCode }, TreeViewSelectionOptions.RevealAndFrame);
                RefreshSelection();
                if (rename)
                {
                    BeginRenameById(hashCode);
                }
            }
            else
            {
                SetSelection(new List<int>());
                RefreshSelection();
            }
        }

        protected override bool CanStartDrag(CanStartDragArgs args)
        {
            if (Model.DataSourceIsReadOnly) return false;
            return args.draggedItemIDs != null && args.draggedItemIDs.Count > 0;
        }

        protected override void SetupDragAndDrop(SetupDragAndDropArgs args)
        {
            if (Model.DataSourceIsReadOnly) return;

            var draggedBundles = new List<BundleInfo>();
            for (int i = 0; i < args.draggedItemIDs.Count; i++)
            {
                if (FindItem(args.draggedItemIDs[i], rootItem) is BundleTreeItem bti && bti.bundle != null)
                {
                    if (bti.bundle is BundleVariantDataInfo)
                    {
                        return;
                    }
                    draggedBundles.Add(bti.bundle);
                }
            }

            if (draggedBundles.Count == 0) return;

            DragAndDrop.PrepareStartDrag();
            DragAndDrop.SetGenericData(DragDataKey, draggedBundles);
            DragAndDrop.paths = Array.Empty<string>();
            DragAndDrop.objectReferences = Array.Empty<UnityEngine.Object>();
            DragAndDrop.StartDrag(draggedBundles.Count == 1 ? draggedBundles[0].displayName : "Bundles");
        }

        protected override DragAndDropVisualMode HandleDragAndDrop(DragAndDropArgs args)
        {
            if (Model.DataSourceIsReadOnly)
            {
                return DragAndDropVisualMode.Rejected;
            }

            var draggedBundles = DragAndDrop.GetGenericData(DragDataKey) as List<BundleInfo>;
            if (draggedBundles != null && draggedBundles.Count > 0)
            {
                return HandleBundleDrag(draggedBundles, args);
            }

            string[] paths = DragAndDrop.paths;
            if (paths != null && paths.Length > 0)
            {
                return HandleAssetDrag(paths, args);
            }

            return DragAndDropVisualMode.None;
        }

        private DragAndDropVisualMode HandleBundleDrag(List<BundleInfo> draggedBundles, DragAndDropArgs args)
        {
            // Reject dragging variant children or mixed scene + non-scene items
            bool hasScene = false;
            bool hasNonScene = false;
            for (int i = 0; i < draggedBundles.Count; i++)
            {
                BundleInfo b = draggedBundles[i];
                if (b is BundleVariantDataInfo) return DragAndDropVisualMode.Rejected;
                if (b is BundleDataInfo data && data.ConcreteAssets.Count > 0)
                {
                    if (data.isSceneBundle) hasScene = true;
                    else hasNonScene = true;
                }
            }

            var parentItem = args.parentItem as BundleTreeItem;
            BundleInfo target = parentItem?.bundle;

            if (target is BundleDataInfo targetData)
            {
                if (hasScene && hasNonScene) return DragAndDropVisualMode.Rejected;
                if (targetData.ConcreteAssets.Count > 0)
                {
                    if (targetData.isSceneBundle && hasNonScene) return DragAndDropVisualMode.Rejected;
                    if (!targetData.isSceneBundle && hasScene) return DragAndDropVisualMode.Rejected;
                }
                if (args.performDrop)
                {
                    Model.HandleBundleMerge(draggedBundles, targetData);
                    ReloadAndSelect(targetData.nameHashCode, false);
                }
                return DragAndDropVisualMode.Move;
            }

            if (target is BundleVariantFolderInfo)
            {
                return DragAndDropVisualMode.Rejected;
            }

            var targetFolder = target as BundleFolderConcreteInfo;
            if (args.performDrop)
            {
                Model.HandleBundleReparent(draggedBundles, targetFolder);
                ReloadAndSelect(0, false);
            }
            return DragAndDropVisualMode.Move;
        }

        private DragAndDropVisualMode HandleAssetDrag(string[] paths, DragAndDropArgs args)
        {
            var validPaths = new List<string>(paths.Length);
            bool hasScene = false;
            bool hasNonScene = false;

            for (int i = 0; i < paths.Length; i++)
            {
                string p = paths[i];
                if (AssetDatabase.IsValidFolder(p))
                {
                    validPaths.Add(p);
                    Model.ScanFolderForSceneMix(p, ref hasScene, ref hasNonScene);
                }
                else if (Model.ValidateAsset(p))
                {
                    validPaths.Add(p);
                    if (AssetDatabase.GetMainAssetTypeAtPath(p) == typeof(SceneAsset)) hasScene = true;
                    else hasNonScene = true;
                }
            }

            if (validPaths.Count == 0 || (hasScene && hasNonScene))
            {
                return DragAndDropVisualMode.Rejected;
            }

            var parentItem = args.parentItem as BundleTreeItem;
            BundleInfo target = parentItem?.bundle;

            if (target is BundleVariantFolderInfo)
            {
                return DragAndDropVisualMode.Rejected;
            }

            if (target is BundleDataInfo targetBundle)
            {
                if (targetBundle.ConcreteAssets.Count > 0)
                {
                    if (targetBundle.isSceneBundle && hasNonScene) return DragAndDropVisualMode.Rejected;
                    if (!targetBundle.isSceneBundle && hasScene) return DragAndDropVisualMode.Rejected;
                }

                if (args.performDrop)
                {
                    for (int i = 0; i < validPaths.Count; i++)
                    {
                        Model.MoveAssetToBundle(validPaths[i], targetBundle.m_Name.bundleName, targetBundle.m_Name.variant);
                    }
                    Model.ExecuteAssetMove();
                    Model.Rebuild();
                    ReloadAndSelect(targetBundle.nameHashCode, false);
                }
                return DragAndDropVisualMode.Copy;
            }

            var targetFolder = target as BundleFolderConcreteInfo;
            if (args.performDrop)
            {
                if (validPaths.Count == 1)
                {
                    CreateSingleBundleFromPaths(validPaths, targetFolder);
                }
                else
                {
                    var menu = new GenericMenu();
                    menu.AddItem(
                        new GUIContent("Create 1 Bundle"),
                        false,
                        () => CreateSingleBundleFromPaths(validPaths, targetFolder));
                    menu.AddItem(
                        new GUIContent("Create " + validPaths.Count + " Bundles"),
                        false,
                        () => CreateMultipleBundlesFromPaths(validPaths, targetFolder));
                    menu.ShowAsContext();
                }
            }

            return DragAndDropVisualMode.Copy;
        }

        private void CreateSingleBundleFromPaths(List<string> paths, BundleFolderConcreteInfo folder)
        {
            string baseName = Path.GetFileNameWithoutExtension(paths[0]);
            BundleInfo bundle = Model.CreateEmptyBundle(folder, baseName);
            if (bundle == null) return;

            for (int i = 0; i < paths.Count; i++)
            {
                Model.MoveAssetToBundle(paths[i], bundle.m_Name.bundleName, bundle.m_Name.variant);
            }
            Model.ExecuteAssetMove();
            Model.Rebuild();
            ReloadAndSelect(bundle.nameHashCode, false);
        }

        private void CreateMultipleBundlesFromPaths(List<string> paths, BundleFolderConcreteInfo folder)
        {
            int lastHash = 0;
            for (int i = 0; i < paths.Count; i++)
            {
                string baseName = Path.GetFileNameWithoutExtension(paths[i]);
                BundleInfo bundle = Model.CreateEmptyBundle(folder, baseName);
                if (bundle != null)
                {
                    Model.MoveAssetToBundle(paths[i], bundle.m_Name.bundleName, bundle.m_Name.variant);
                    lastHash = bundle.nameHashCode;
                }
            }
            Model.ExecuteAssetMove();
            Model.Rebuild();
            ReloadAndSelect(lastHash, false);
        }
    }
}
