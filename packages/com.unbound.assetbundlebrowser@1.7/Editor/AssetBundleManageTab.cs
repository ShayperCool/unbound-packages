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
    /// Configure tab controller managing the 4-pane split layout:
    /// Bundle Tree, Bundle Details, sortable Asset List, and Asset Message List.
    /// </summary>
    [Serializable]
    internal class AssetBundleManageTab
    {
        private const float SplitterWidth = 3f;
        private const float SearchBarHeight = 20f;
        private const double UpdateThrottleSeconds = 0.1;

        [SerializeField]
        private float m_HorizontalSplitterPercent = 0.4f;

        [SerializeField]
        private float m_VerticalSplitterPercentRight = 0.7f;

        [SerializeField]
        private float m_VerticalSplitterPercentLeft = 0.85f;

        [SerializeField]
        private TreeViewState m_BundleTreeState;

        [SerializeField]
        private TreeViewState m_AssetListState;

        [SerializeField]
        private MultiColumnHeaderState m_AssetListMCHState;

        [NonSerialized]
        private EditorWindow m_Parent;

        [NonSerialized]
        private AssetBundleTree m_BundleTree;

        [NonSerialized]
        private AssetListTree m_AssetList;

        [NonSerialized]
        private BundleDetailList m_DetailsList;

        [NonSerialized]
        private MessageList m_MessageList;

        [NonSerialized]
        private SearchField m_SearchField;

        [NonSerialized]
        private Rect m_Position;

        [NonSerialized]
        private bool m_ResizingHorizontal;

        [NonSerialized]
        private bool m_ResizingVerticalLeft;

        [NonSerialized]
        private bool m_ResizingVerticalRight;

        [NonSerialized]
        private double m_LastUpdateTime;

        [NonSerialized]
        private GUIStyle m_CenteredMessageStyle;

        internal void OnEnable(Rect pos, EditorWindow parent)
        {
            m_Parent = parent;
            m_Position = pos;
            m_LastUpdateTime = EditorApplication.timeSinceStartup;

            if (m_BundleTreeState == null)
            {
                m_BundleTreeState = new TreeViewState();
            }
            if (m_AssetListState == null)
            {
                m_AssetListState = new TreeViewState();
            }
            if (m_AssetListMCHState == null)
            {
                m_AssetListMCHState = AssetListTree.CreateDefaultMultiColumnHeaderState();
            }

            m_DetailsList = new BundleDetailList();
            m_MessageList = new MessageList();
            m_SearchField = new SearchField();

            m_BundleTree = new AssetBundleTree(m_BundleTreeState, this);
            m_AssetList = new AssetListTree(m_AssetListState, m_AssetListMCHState, this);

            Model.EnsureInitialized();
            m_BundleTree.Reload();
            m_AssetList.Reload();
        }

        internal void Update()
        {
            double now = EditorApplication.timeSinceStartup;
            if (now - m_LastUpdateTime < UpdateThrottleSeconds)
            {
                return;
            }
            m_LastUpdateTime = now;

            bool needsRepaint = Model.Update();
            m_AssetList?.Update();

            if (needsRepaint && m_Parent != null)
            {
                m_BundleTree?.RefreshSelection();
                m_Parent.Repaint();
            }
        }

        internal void ForceReloadData()
        {
            Model.ForceReloadData(m_BundleTree);
            m_BundleTree?.RefreshSelection();
            m_AssetList?.Reload();
            m_Parent?.Repaint();
        }

        internal void UpdateSelectedBundles(IList<BundleInfo> bundles)
        {
            m_AssetList?.SetSelectedBundles(bundles);
            m_DetailsList?.SetItems(bundles);
        }

        internal void SetSelectedItems(IList<AssetInfo> assets)
        {
            m_MessageList?.SetItems(assets);
        }

        internal void OnGUI(Rect pos)
        {
            m_Position = pos;

            if (m_BundleTree == null || m_AssetList == null)
            {
                OnEnable(pos, m_Parent);
            }

            if (!Model.HasBundles)
            {
                DrawEmptyState(pos);
                return;
            }

            m_HorizontalSplitterPercent = Mathf.Clamp(m_HorizontalSplitterPercent, 0.1f, 0.9f);
            m_VerticalSplitterPercentLeft = Mathf.Clamp(m_VerticalSplitterPercentLeft, 0.25f, 0.98f);
            m_VerticalSplitterPercentRight = Mathf.Clamp(m_VerticalSplitterPercentRight, 0.2f, 0.98f);

            float splitX = pos.x + pos.width * m_HorizontalSplitterPercent;
            float leftWidth = Mathf.Max(0f, splitX - pos.x);
            float rightX = splitX + SplitterWidth;
            float rightWidth = Mathf.Max(0f, pos.xMax - rightX);

            float leftSplitY = pos.y + pos.height * m_VerticalSplitterPercentLeft;
            float rightSplitY = pos.y + pos.height * m_VerticalSplitterPercentRight;

            Rect leftTopRect = new Rect(pos.x, pos.y, leftWidth, Mathf.Max(0f, leftSplitY - pos.y));
            Rect leftBottomRect = new Rect(pos.x, leftSplitY + SplitterWidth, leftWidth, Mathf.Max(0f, pos.yMax - (leftSplitY + SplitterWidth)));

            Rect searchRect = new Rect(rightX + 2f, pos.y + 2f, Mathf.Max(0f, rightWidth - 4f), SearchBarHeight - 2f);
            float assetTop = pos.y + SearchBarHeight + 2f;
            Rect rightTopRect = new Rect(rightX, assetTop, rightWidth, Mathf.Max(0f, rightSplitY - assetTop));
            Rect rightBottomRect = new Rect(rightX, rightSplitY + SplitterWidth, rightWidth, Mathf.Max(0f, pos.yMax - (rightSplitY + SplitterWidth)));

            Rect hSplitterRect = new Rect(splitX, pos.y, SplitterWidth, pos.height);
            Rect vSplitterLeftRect = new Rect(pos.x, leftSplitY, leftWidth, SplitterWidth);
            Rect vSplitterRightRect = new Rect(rightX, rightSplitY, rightWidth, SplitterWidth);

            HandleSplitters(pos, hSplitterRect, vSplitterLeftRect, vSplitterRightRect);

            m_BundleTree.OnGUI(leftTopRect);
            m_DetailsList.OnGUI(leftBottomRect);

            string prevSearch = m_BundleTree.searchString ?? string.Empty;
            string nextSearch = m_SearchField.OnGUI(searchRect, prevSearch);
            if (!string.Equals(nextSearch, prevSearch, StringComparison.Ordinal))
            {
                m_BundleTree.searchString = nextSearch;
                m_AssetList.searchString = nextSearch;
            }

            m_AssetList.OnGUI(rightTopRect);
            m_MessageList.OnGUI(rightBottomRect);

            EditorGUI.DrawRect(hSplitterRect, new Color(0.15f, 0.15f, 0.15f, 1f));
            EditorGUI.DrawRect(vSplitterLeftRect, new Color(0.15f, 0.15f, 0.15f, 1f));
            EditorGUI.DrawRect(vSplitterRightRect, new Color(0.15f, 0.15f, 0.15f, 1f));
        }

        private void DrawEmptyState(Rect pos)
        {
            if (m_CenteredMessageStyle == null)
            {
                m_CenteredMessageStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = true,
                };
            }

            // Still allow TreeView to receive drag-and-drop & right-click context menus over the empty area
            m_BundleTree.OnGUI(pos);
            GUI.Label(pos, Model.EmptyMessageString, m_CenteredMessageStyle);
        }

        private void HandleSplitters(Rect total, Rect hRect, Rect vLeftRect, Rect vRightRect)
        {
            EditorGUIUtility.AddCursorRect(hRect, MouseCursor.ResizeHorizontal);
            EditorGUIUtility.AddCursorRect(vLeftRect, MouseCursor.ResizeVertical);
            EditorGUIUtility.AddCursorRect(vRightRect, MouseCursor.ResizeVertical);

            Event evt = Event.current;
            if (evt.type == EventType.MouseDown && evt.button == 0)
            {
                if (hRect.Contains(evt.mousePosition))
                {
                    m_ResizingHorizontal = true;
                    evt.Use();
                }
                else if (vLeftRect.Contains(evt.mousePosition))
                {
                    m_ResizingVerticalLeft = true;
                    evt.Use();
                }
                else if (vRightRect.Contains(evt.mousePosition))
                {
                    m_ResizingVerticalRight = true;
                    evt.Use();
                }
            }
            else if (evt.type == EventType.MouseDrag)
            {
                if (m_ResizingHorizontal && total.width > 1f)
                {
                    m_HorizontalSplitterPercent = Mathf.Clamp((evt.mousePosition.x - total.x) / total.width, 0.1f, 0.9f);
                    m_Parent?.Repaint();
                    evt.Use();
                }
                else if (m_ResizingVerticalLeft && total.height > 1f)
                {
                    m_VerticalSplitterPercentLeft = Mathf.Clamp((evt.mousePosition.y - total.y) / total.height, 0.25f, 0.98f);
                    m_Parent?.Repaint();
                    evt.Use();
                }
                else if (m_ResizingVerticalRight && total.height > 1f)
                {
                    m_VerticalSplitterPercentRight = Mathf.Clamp((evt.mousePosition.y - total.y) / total.height, 0.2f, 0.98f);
                    m_Parent?.Repaint();
                    evt.Use();
                }
            }
            else if (evt.type == EventType.MouseUp)
            {
                m_ResizingHorizontal = false;
                m_ResizingVerticalLeft = false;
                m_ResizingVerticalRight = false;
            }
        }
    }
}
