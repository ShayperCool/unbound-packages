// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
#if UNITY_2022_3_OR_NEWER
using UnityEngine.UIElements;
#endif

namespace Unity.Android.Logcat
{
    internal class AndroidLogcatLayoutViewerWindow : EditorWindow
    {
        private const string kSessionDeviceIdKey = "AndroidLogcatLayoutViewerWindow_DeviceId";
        private const string kLayoutUxmlGuid = "98fe747bb25d5924a9d4e54c375d2ca6";
        private const string kLayoutUxmlRelativePath = "Editor/UI/Layouts/AndroidLogcatLayoutViewer.uxml";

        private AndroidLogcatRuntimeBase m_Runtime;
        private IAndroidLogcatDevice m_SelectedDevice;
        private AndroidLogcatDeviceSelection m_DeviceSelection;
        private AndroidLogcatQueryLayout.LoadResult m_LastLayout;
        private readonly List<AndroidLogcatQueryLayout.LayoutNode> m_RootNodes = new List<AndroidLogcatQueryLayout.LayoutNode>();
        private readonly Dictionary<int, AndroidLogcatQueryLayout.LayoutNode> m_NodesById = new Dictionary<int, AndroidLogcatQueryLayout.LayoutNode>();
        private AndroidLogcatQueryLayout.LayoutNode m_SelectedNode;
        private Texture2D m_ScreenshotTexture;
        private string m_StatusMessage = string.Empty;

#if UNITY_2022_3_OR_NEWER
        private TextField m_DisplaySizeField;
        private TextField m_OverridenDisplaySizeField;
        private IMGUIContainer m_LayoutImageContainer;
        private TreeView m_LayoutNodesTree;
        private MultiColumnListView m_NodeValuesList;
        private readonly List<KeyValuePair<string, string>> m_SelectedAttributes = new List<KeyValuePair<string, string>>();
#endif

        internal static void ShowWindow(AndroidLogcatRuntimeBase runtime = null, IAndroidLogcatDevice initialDevice = null)
        {
            var win = GetWindow<AndroidLogcatLayoutViewerWindow>("Layout Viewer");
            win.minSize = new Vector2(640f, 420f);
            win.m_Runtime = runtime ?? AndroidLogcatManager.instance.Runtime;
            if (initialDevice != null)
                win.SetDevice(initialDevice);
            win.Show();
        }

        private void OnEnable()
        {
            var runtime = m_Runtime ?? AndroidLogcatManager.instance.Runtime;
            m_Runtime = runtime;
            if (runtime != null && runtime.IsInitialized)
            {
                m_DeviceSelection = new AndroidLogcatDeviceSelection(runtime, SetDevice, includeIpOption: true);
                runtime.QueryLayout.LayoutLoaded += OnLayoutLoaded;
                runtime.CaptureScreenshot.ScreenshotCaptured += OnScreenshotCaptured;

                var savedId = SessionState.GetString(kSessionDeviceIdKey, string.Empty);
                if (!string.IsNullOrEmpty(savedId))
                    m_SelectedDevice = runtime.DeviceQuery.GetDevice(savedId);
                if (m_SelectedDevice == null)
                    m_SelectedDevice = runtime.DeviceQuery.SelectedDevice ?? runtime.DeviceQuery.FirstConnectedDevice;
            }
        }

        private void OnDisable()
        {
            if (m_Runtime != null && m_Runtime.IsInitialized)
            {
                m_Runtime.QueryLayout.LayoutLoaded -= OnLayoutLoaded;
                m_Runtime.CaptureScreenshot.ScreenshotCaptured -= OnScreenshotCaptured;
            }

            if (m_ScreenshotTexture != null)
            {
                DestroyImmediate(m_ScreenshotTexture);
                m_ScreenshotTexture = null;
            }
        }

        private void SetDevice(IAndroidLogcatDevice device)
        {
            m_SelectedDevice = device;
            SessionState.SetString(kSessionDeviceIdKey, device != null ? device.Id : string.Empty);
            Repaint();
        }

        private void OnLayoutLoaded(AndroidLogcatQueryLayout.LoadResult result)
        {
            m_LastLayout = result;
            m_RootNodes.Clear();
            m_NodesById.Clear();
            m_SelectedNode = null;

            if (result == null || !string.IsNullOrEmpty(result.Error))
            {
                m_StatusMessage = result != null ? result.Error : "Layout query failed.";
                RefreshUI();
                return;
            }

            try
            {
                AndroidLogcatQueryLayout.ParseNodes(m_RootNodes, out _, result.RawLayout);
                IndexNodes(m_RootNodes);
                m_StatusMessage = $"Loaded {m_NodesById.Count} layout nodes.";
            }
            catch (Exception ex)
            {
                m_StatusMessage = $"XML parse error: {ex.Message}";
            }

            RefreshUI();
        }

        private void OnScreenshotCaptured(AndroidLogcatCaptureScreenshot.CaptureResult result)
        {
            if (result != null && result.Success)
            {
                m_ScreenshotTexture = AndroidLogcatCaptureScreenshot.LoadTexture(result.PngBytes, m_ScreenshotTexture);
                Repaint();
            }
        }

        private void IndexNodes(List<AndroidLogcatQueryLayout.LayoutNode> list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                var node = list[i];
                m_NodesById[node.Id] = node;
                if (node.Childs.Count > 0)
                    IndexNodes(node.Childs);
            }
        }

#if UNITY_2022_3_OR_NEWER
        public void CreateGUI()
        {
            var root = rootVisualElement;
            root.Clear();

            if (!AndroidBridge.AndroidExtensionsInstalled)
            {
                root.Add(new HelpBox("Android Logcat requires Android support to be installed.", HelpBoxMessageType.Info));
                return;
            }

            var toolbar = new IMGUIContainer(DrawToolbar);
            toolbar.style.flexShrink = 0;
            root.Add(toolbar);

            var uxml = AndroidLogcatUtilities.LoadPackageAsset<VisualTreeAsset>(kLayoutUxmlRelativePath, kLayoutUxmlGuid);
            if (uxml != null)
            {
                uxml.CloneTree(root);
            }

            m_DisplaySizeField = root.Q<TextField>("DisplaySize");
            m_OverridenDisplaySizeField = root.Q<TextField>("OverridenDisplaySize");
            m_LayoutImageContainer = root.Q<IMGUIContainer>("LayoutImage");
            m_LayoutNodesTree = root.Q<TreeView>("LayoutNodes");
            m_NodeValuesList = root.Q<MultiColumnListView>("NodeValues");

            if (m_LayoutImageContainer != null)
                m_LayoutImageContainer.onGUIHandler = DrawLayoutPreview;

            if (m_LayoutNodesTree != null)
            {
                m_LayoutNodesTree.makeItem = () => new Label();
                m_LayoutNodesTree.bindItem = (ve, index) =>
                {
                    var label = ve as Label;
                    var node = m_LayoutNodesTree.GetItemDataForIndex<AndroidLogcatQueryLayout.LayoutNode>(index);
                    if (label != null && node != null)
                    {
                        label.text = string.IsNullOrEmpty(node.ResourceId)
                            ? node.ClassName
                            : $"{node.ClassName} ({node.ResourceId})";
                    }
                };
                m_LayoutNodesTree.selectionChanged += selected =>
                {
                    m_SelectedNode = null;
                    foreach (var item in selected)
                    {
                        m_SelectedNode = item as AndroidLogcatQueryLayout.LayoutNode;
                        break;
                    }
                    UpdateSelectedAttributes();
                    m_LayoutImageContainer?.MarkDirtyRepaint();
                };
            }

            if (m_NodeValuesList != null)
            {
                var nameCol = m_NodeValuesList.columns["Name"];
                if (nameCol != null)
                {
                    nameCol.makeCell = () => new Label();
                    nameCol.bindCell = (ve, idx) =>
                    {
                        if (ve is Label lbl && idx >= 0 && idx < m_SelectedAttributes.Count)
                            lbl.text = m_SelectedAttributes[idx].Key;
                    };
                }

                var valCol = m_NodeValuesList.columns["Value"];
                if (valCol != null)
                {
                    valCol.makeCell = () => new Label();
                    valCol.bindCell = (ve, idx) =>
                    {
                        if (ve is Label lbl && idx >= 0 && idx < m_SelectedAttributes.Count)
                            lbl.text = m_SelectedAttributes[idx].Value;
                    };
                }
            }

            RefreshUI();
        }

        private void RefreshUI()
        {
            if (m_DisplaySizeField != null)
            {
                m_DisplaySizeField.value = m_LastLayout != null
                    ? $"{(int)m_LastLayout.DisplaySize.x}x{(int)m_LastLayout.DisplaySize.y}"
                    : string.Empty;
            }

            if (m_OverridenDisplaySizeField != null)
            {
                m_OverridenDisplaySizeField.value = (m_LastLayout != null && m_LastLayout.OverridenDisplaySize.HasValue)
                    ? $"{(int)m_LastLayout.OverridenDisplaySize.Value.x}x{(int)m_LastLayout.OverridenDisplaySize.Value.y}"
                    : "None";
            }

            if (m_LayoutNodesTree != null)
            {
                var treeItems = BuildTreeItems(m_RootNodes);
                m_LayoutNodesTree.SetRootItems(treeItems);
                m_LayoutNodesTree.Rebuild();
                m_LayoutNodesTree.ExpandAll();
            }

            UpdateSelectedAttributes();
            m_LayoutImageContainer?.MarkDirtyRepaint();
        }

        private static List<TreeViewItemData<AndroidLogcatQueryLayout.LayoutNode>> BuildTreeItems(List<AndroidLogcatQueryLayout.LayoutNode> nodes)
        {
            var result = new List<TreeViewItemData<AndroidLogcatQueryLayout.LayoutNode>>(nodes.Count);
            for (int i = 0; i < nodes.Count; i++)
            {
                var n = nodes[i];
                var children = n.Childs.Count > 0 ? BuildTreeItems(n.Childs) : null;
                result.Add(new TreeViewItemData<AndroidLogcatQueryLayout.LayoutNode>(n.Id, n, children));
            }
            return result;
        }

        private void UpdateSelectedAttributes()
        {
            m_SelectedAttributes.Clear();
            if (m_SelectedNode != null)
            {
                foreach (var kv in m_SelectedNode.Values)
                    m_SelectedAttributes.Add(kv);
            }

            if (m_NodeValuesList != null)
            {
                m_NodeValuesList.itemsSource = m_SelectedAttributes;
                m_NodeValuesList.Rebuild();
            }
        }
#else
        private void RefreshUI()
        {
            Repaint();
        }

        private void OnGUI()
        {
            if (!AndroidBridge.AndroidExtensionsInstalled)
            {
                EditorGUILayout.HelpBox("Android Logcat requires Android support to be installed.", MessageType.Info);
                return;
            }
            DrawToolbar();
            DrawLayoutPreview();
        }
#endif

        private void DrawToolbar()
        {
            var runtime = m_Runtime ?? AndroidLogcatManager.instance.Runtime;
            bool connected = m_SelectedDevice != null && m_SelectedDevice.State == IAndroidLogcatDevice.DeviceState.Connected;

            GUILayout.BeginHorizontal(EditorStyles.toolbar);
            m_DeviceSelection?.OnGUI(m_SelectedDevice, GUILayout.Width(180f));
            using (new EditorGUI.DisabledScope(!connected || runtime == null || !runtime.IsInitialized))
            {
                if (GUILayout.Button("Query Layout", EditorStyles.toolbarButton, GUILayout.Width(95f)))
                {
                    m_StatusMessage = "Querying device layout...";
                    runtime.QueryLayout.QueryAsync(m_SelectedDevice);
                    runtime.CaptureScreenshot.CaptureAsync(m_SelectedDevice);
                }
            }

            using (new EditorGUI.DisabledScope(m_LastLayout == null || string.IsNullOrEmpty(m_LastLayout.RawLayout)))
            {
                if (GUILayout.Button("Save XML...", EditorStyles.toolbarButton, GUILayout.Width(80f)))
                {
                    var settings = runtime.UserSettings.LayoutSettings;
                    var path = EditorUtility.SaveFilePanel("Save Layout XML", settings.LastLayoutSaveLocation, "layout", "xml");
                    if (!string.IsNullOrEmpty(path))
                    {
                        File.WriteAllText(path, m_LastLayout.RawLayout);
                        settings.LastLayoutSaveLocation = Path.GetDirectoryName(path);
                    }
                }
            }

            GUILayout.FlexibleSpace();
            GUILayout.Label(m_StatusMessage, EditorStyles.miniLabel);
            GUILayout.EndHorizontal();
        }

        private void DrawLayoutPreview()
        {
            var rect = GUILayoutUtility.GetRect(10f, 10f, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            EditorGUI.DrawRect(rect, new Color(0.12f, 0.12f, 0.12f, 1f));

            if (m_LastLayout == null)
            {
                GUI.Label(rect, "Click Query Layout to inspect the device UI hierarchy.", EditorStyles.centeredGreyMiniLabel);
                return;
            }

            var displaySize = m_LastLayout.DisplaySizeRotated;
            if (displaySize.x <= 0f || displaySize.y <= 0f)
                return;

            float aspect = displaySize.x / displaySize.y;
            float drawW = rect.width;
            float drawH = drawW / aspect;
            if (drawH > rect.height)
            {
                drawH = rect.height;
                drawW = drawH * aspect;
            }

            var uiWindow = new Rect(
                rect.x + (rect.width - drawW) * 0.5f,
                rect.y + (rect.height - drawH) * 0.5f,
                drawW,
                drawH);

            if (m_ScreenshotTexture != null)
                GUI.DrawTexture(uiWindow, m_ScreenshotTexture, ScaleMode.StretchToFill);
            else
                EditorGUI.DrawRect(uiWindow, new Color(0.18f, 0.18f, 0.18f, 1f));

            if (m_SelectedNode != null && m_SelectedNode.Bounds.width > 0f && m_SelectedNode.Bounds.height > 0f)
            {
                var highlight = m_SelectedNode.BoundsToScreen(displaySize, uiWindow);
                DrawRectOutline(highlight, new Color(1f, 0.3f, 0.2f, 1f), 2f);
            }
        }

        private static void DrawRectOutline(Rect rect, Color color, float thickness)
        {
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, thickness), color);
            EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, thickness, rect.height), color);
            EditorGUI.DrawRect(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
        }
    }
}
