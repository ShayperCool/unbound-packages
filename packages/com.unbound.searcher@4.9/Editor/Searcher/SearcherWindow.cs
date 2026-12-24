// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnityEditor.Searcher
{
    [PublicAPI]
    public class SearcherWindow : EditorWindow
    {
        [PublicAPI]
        public struct Alignment
        {
            [PublicAPI]
            public enum Horizontal
            {
                Left = 0,
                Center = 1,
                Right = 2
            }

            [PublicAPI]
            public enum Vertical
            {
                Top = 0,
                Center = 1,
                Bottom = 2
            }

            public readonly Vertical vertical;
            public readonly Horizontal horizontal;

            public Alignment(Vertical v, Horizontal h)
            {
                vertical = v;
                horizontal = h;
            }
        }

        private const float k_DefaultWidthWithoutDetails = 300f;
        private const float k_DefaultDetailsWidth = 200f;
        private const float k_DefaultHeight = 300f;
        private const float k_MinWidth = 300f;
        private const float k_MinHeight = 150f;

        private static Vector2 s_Size = Vector2.zero;
        private static Searcher s_PendingSearcher;
        private static Func<SearcherItem, bool> s_PendingItemSelectedDelegate;
        private static Action<Searcher.AnalyticsEvent> s_PendingAnalyticsDataDelegate;

        private Searcher m_Searcher;
        private Func<SearcherItem, bool> m_ItemSelectedDelegate;
        private Action<Searcher.AnalyticsEvent> m_AnalyticsDataDelegate;
        private SearcherControl m_SearcherControl;

        private VisualElement m_TitleLabel;
        private VisualElement m_Resizer;
        private bool m_IsMoving;
        private bool m_IsResizing;
        private Vector2 m_DragStartMousePos;
        private Rect m_DragStartWindowRect;
        private bool m_IsClosing;
        private bool m_LostFocusPending;

        private static string DefaultDatabaseDirectory => Application.dataPath + "/../Library/Searcher";

        public static void Show(
            EditorWindow host,
            IList<SearcherItem> items,
            string title,
            Func<SearcherItem, bool> itemSelectedDelegate,
            Vector2 displayPosition,
            Alignment align = default)
        {
            Show(host, items, title, DefaultDatabaseDirectory, itemSelectedDelegate, displayPosition, align);
        }

        public static void Show(
            EditorWindow host,
            IList<SearcherItem> items,
            string title,
            string directoryPath,
            Func<SearcherItem, bool> itemSelectedDelegate,
            Vector2 displayPosition,
            Alignment align = default)
        {
            var itemList = items != null ? new List<SearcherItem>(items) : new List<SearcherItem>();
            var db = SearcherDatabase.Create(itemList, directoryPath);
            var searcher = new Searcher(db, title);
            Show(host, searcher, itemSelectedDelegate, displayPosition, null, align);
        }

        public static void Show(
            EditorWindow host,
            IList<SearcherItem> items,
            ISearcherAdapter adapter,
            Func<SearcherItem, bool> itemSelectedDelegate,
            Vector2 displayPosition,
            Action<Searcher.AnalyticsEvent> analyticsDataDelegate,
            Alignment align = default)
        {
            Show(host, (IEnumerable<SearcherItem>)items, adapter, DefaultDatabaseDirectory, itemSelectedDelegate, displayPosition, analyticsDataDelegate, align);
        }

        public static void Show(
            EditorWindow host,
            IEnumerable<SearcherItem> items,
            ISearcherAdapter adapter,
            string directoryPath,
            Func<SearcherItem, bool> itemSelectedDelegate,
            Vector2 displayPosition,
            Action<Searcher.AnalyticsEvent> analyticsDataDelegate,
            Alignment align = default)
        {
            var itemList = items != null ? new List<SearcherItem>(items) : new List<SearcherItem>();
            var db = SearcherDatabase.Create(itemList, directoryPath);
            var searcher = new Searcher(db, adapter);
            Show(host, searcher, itemSelectedDelegate, displayPosition, analyticsDataDelegate, align);
        }

        public static void Show(
            EditorWindow host,
            Searcher searcher,
            Func<SearcherItem, bool> itemSelectedDelegate,
            Vector2 displayPosition,
            Action<Searcher.AnalyticsEvent> analyticsDataDelegate,
            Alignment align = default)
        {
            Vector2 size = GetWindowSize(searcher);
            Vector2 pos = displayPosition;

            if (host != null)
            {
                if (pos.x + size.x >= host.position.size.x)
                    pos.x -= size.x;

                if (pos.y + size.y >= host.position.size.y)
                    pos.y -= size.y;

                if (host.rootVisualElement != null)
                {
                    float resolvedTop = host.rootVisualElement.resolvedStyle.top;
                    if (!float.IsNaN(resolvedTop))
                        pos.y -= resolvedTop;
                }

                pos += host.position.position;
            }

            pos = GetPositionWithAlignment(pos, size, align);
            Show(host, searcher, itemSelectedDelegate, analyticsDataDelegate, new Rect(pos, size));
        }

        public static void Show(
            EditorWindow host,
            Searcher searcher,
            Func<SearcherItem, bool> itemSelectedDelegate,
            Action<Searcher.AnalyticsEvent> analyticsDataDelegate,
            Rect rect)
        {
            s_PendingSearcher = searcher;
            s_PendingItemSelectedDelegate = itemSelectedDelegate;
            s_PendingAnalyticsDataDelegate = analyticsDataDelegate;

            var window = CreateInstance<SearcherWindow>();
            window.position = rect;
            window.ShowPopup();
            window.Focus();
        }

        public static Vector2 GetPositionWithAlignment(Vector2 pos, Vector2 size, Alignment align)
        {
            float x = pos.x;
            switch (align.horizontal)
            {
                case Alignment.Horizontal.Center:
                    x -= size.x * 0.5f;
                    break;
                case Alignment.Horizontal.Right:
                    x -= size.x;
                    break;
            }

            float y = pos.y;
            switch (align.vertical)
            {
                case Alignment.Vertical.Center:
                    y -= size.y * 0.5f;
                    break;
                case Alignment.Vertical.Bottom:
                    y -= size.y;
                    break;
            }

            return new Vector2(x, y);
        }

        private static Vector2 GetWindowSize(Searcher searcher)
        {
            if (s_Size != Vector2.zero)
                return s_Size;

            bool hasDetails = searcher != null && searcher.Adapter != null && searcher.Adapter.HasDetailsPanel;
            float width = k_DefaultWidthWithoutDetails + (hasDetails ? k_DefaultDetailsWidth : 0f);
            return new Vector2(width, k_DefaultHeight);
        }

        private void OnEnable()
        {
            if (s_PendingSearcher == null)
                return;

            m_Searcher = s_PendingSearcher;
            m_ItemSelectedDelegate = s_PendingItemSelectedDelegate;
            m_AnalyticsDataDelegate = s_PendingAnalyticsDataDelegate;

            // Clear static handoff fields immediately so closed windows and databases can be GC'd
            s_PendingSearcher = null;
            s_PendingItemSelectedDelegate = null;
            s_PendingAnalyticsDataDelegate = null;

            m_IsClosing = false;
            m_SearcherControl = new SearcherControl();
            m_SearcherControl.BatchSelectionCallback = SelectionBatchCallback;
            m_SearcherControl.Setup(
                m_Searcher,
                SelectionCallback,
                m_AnalyticsDataDelegate,
                m_Searcher.Adapter.OnSearchResultsFilter);

            rootVisualElement.style.flexGrow = 1f;
            rootVisualElement.Add(m_SearcherControl);
            rootVisualElement.RegisterCallback<KeyDownEvent>(OnDragKeyDown, TrickleDown.TrickleDown);

            m_TitleLabel = m_SearcherControl.Q<Label>("windowTitleLabel");
            if (m_TitleLabel != null)
            {
                m_TitleLabel.RegisterCallback<MouseDownEvent>(OnTitleMouseDown);
                m_TitleLabel.RegisterCallback<MouseMoveEvent>(OnTitleMouseMove);
                m_TitleLabel.RegisterCallback<MouseUpEvent>(OnTitleMouseUp);
            }

            m_Resizer = m_SearcherControl.Q<VisualElement>("windowResizer");
            if (m_Resizer != null)
            {
                m_Resizer.RegisterCallback<MouseDownEvent>(OnResizerMouseDown);
                m_Resizer.RegisterCallback<MouseMoveEvent>(OnResizerMouseMove);
                m_Resizer.RegisterCallback<MouseUpEvent>(OnResizerMouseUp);
            }
        }

        private void OnDisable()
        {
            m_IsClosing = true;
            FinishMoveOrResize(restoreOriginal: false);

            if (m_LostFocusPending)
            {
                EditorApplication.update -= OnLostFocusCloseOnce;
                m_LostFocusPending = false;
            }

            if (rootVisualElement != null)
            {
                rootVisualElement.UnregisterCallback<KeyDownEvent>(OnDragKeyDown, TrickleDown.TrickleDown);
            }

            if (m_TitleLabel != null)
            {
                m_TitleLabel.UnregisterCallback<MouseDownEvent>(OnTitleMouseDown);
                m_TitleLabel.UnregisterCallback<MouseMoveEvent>(OnTitleMouseMove);
                m_TitleLabel.UnregisterCallback<MouseUpEvent>(OnTitleMouseUp);
                m_TitleLabel = null;
            }

            if (m_Resizer != null)
            {
                m_Resizer.UnregisterCallback<MouseDownEvent>(OnResizerMouseDown);
                m_Resizer.UnregisterCallback<MouseMoveEvent>(OnResizerMouseMove);
                m_Resizer.UnregisterCallback<MouseUpEvent>(OnResizerMouseUp);
                m_Resizer = null;
            }

            if (m_SearcherControl != null)
            {
                m_SearcherControl.BatchSelectionCallback = null;
            }

            m_Searcher = null;
            m_ItemSelectedDelegate = null;
            m_AnalyticsDataDelegate = null;
            m_SearcherControl = null;
        }

        private void OnLostFocus()
        {
            FinishMoveOrResize(restoreOriginal: false);

            if (m_IsClosing || m_LostFocusPending)
                return;

            m_LostFocusPending = true;
            EditorApplication.update += OnLostFocusCloseOnce;
        }

        private void OnLostFocusCloseOnce()
        {
            EditorApplication.update -= OnLostFocusCloseOnce;
            m_LostFocusPending = false;

            if (this == null || m_IsClosing)
                return;

            m_IsClosing = true;
            var del = m_ItemSelectedDelegate;
            del?.Invoke(null);
            Close();
        }

        private void SelectionCallback(SearcherItem item)
        {
            if (m_IsClosing || (item != null && item.HasChildren))
                return;

            if (m_ItemSelectedDelegate == null || m_ItemSelectedDelegate(item))
            {
                m_IsClosing = true;
                Close();
            }
        }

        private void SelectionBatchCallback(IReadOnlyList<SearcherItem> items)
        {
            if (m_IsClosing || items == null)
                return;

            bool shouldClose = false;
            var del = m_ItemSelectedDelegate;
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (item != null && item.HasChildren)
                    continue;

                if (del == null || del(item))
                    shouldClose = true;
            }

            if (shouldClose && !m_IsClosing)
            {
                m_IsClosing = true;
                Close();
            }
        }

        private void OnTitleMouseDown(MouseDownEvent evt)
        {
            if (evt.button != 0)
                return;

            m_IsMoving = true;
            m_DragStartMousePos = GUIUtility.GUIToScreenPoint(evt.mousePosition);
            m_DragStartWindowRect = position;
            m_TitleLabel.CaptureMouse();
            evt.StopImmediatePropagation();
        }

        private void OnTitleMouseMove(MouseMoveEvent evt)
        {
            if (!m_IsMoving)
                return;

            Vector2 screenPos = GUIUtility.GUIToScreenPoint(evt.mousePosition);
            Vector2 delta = screenPos - m_DragStartMousePos;
            position = new Rect(m_DragStartWindowRect.position + delta, m_DragStartWindowRect.size);
            evt.StopImmediatePropagation();
        }

        private void OnTitleMouseUp(MouseUpEvent evt)
        {
            if (!m_IsMoving || evt.button != 0)
                return;

            FinishMoveOrResize(restoreOriginal: false);
            evt.StopImmediatePropagation();
        }

        private void OnResizerMouseDown(MouseDownEvent evt)
        {
            if (evt.button != 0)
                return;

            m_IsResizing = true;
            m_DragStartMousePos = GUIUtility.GUIToScreenPoint(evt.mousePosition);
            m_DragStartWindowRect = position;
            m_Resizer.CaptureMouse();
            evt.StopImmediatePropagation();
        }

        private void OnResizerMouseMove(MouseMoveEvent evt)
        {
            if (!m_IsResizing)
                return;

            Vector2 screenPos = GUIUtility.GUIToScreenPoint(evt.mousePosition);
            Vector2 delta = screenPos - m_DragStartMousePos;
            float newWidth = Mathf.Max(k_MinWidth, m_DragStartWindowRect.width + delta.x);
            float newHeight = Mathf.Max(k_MinHeight, m_DragStartWindowRect.height + delta.y);
            position = new Rect(m_DragStartWindowRect.position, new Vector2(newWidth, newHeight));
            s_Size = position.size;
            evt.StopImmediatePropagation();
        }

        private void OnResizerMouseUp(MouseUpEvent evt)
        {
            if (!m_IsResizing || evt.button != 0)
                return;

            FinishMoveOrResize(restoreOriginal: false);
            evt.StopImmediatePropagation();
        }

        private void OnDragKeyDown(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.Escape && (m_IsMoving || m_IsResizing))
            {
                FinishMoveOrResize(restoreOriginal: true);
                evt.StopImmediatePropagation();
                rootVisualElement?.focusController?.IgnoreEvent(evt);
            }
        }

        private void FinishMoveOrResize(bool restoreOriginal)
        {
            if (m_IsMoving)
            {
                m_IsMoving = false;
                if (m_TitleLabel != null && m_TitleLabel.HasMouseCapture())
                    m_TitleLabel.ReleaseMouse();
                if (restoreOriginal)
                    position = m_DragStartWindowRect;
            }

            if (m_IsResizing)
            {
                m_IsResizing = false;
                if (m_Resizer != null && m_Resizer.HasMouseCapture())
                    m_Resizer.ReleaseMouse();
                if (restoreOriginal)
                {
                    position = m_DragStartWindowRect;
                    s_Size = m_DragStartWindowRect.size;
                }
            }
        }
    }
}
