// Copyright (c) 2026 Unbound Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using AssetBundleBrowser.AssetBundleDataSource;
using AssetBundleBrowser.AssetBundleModel;
using UnityEditor;
using UnityEngine;

namespace AssetBundleBrowser
{
    /// <summary>
    /// Main AssetBundle Browser EditorWindow hosting Configure, Build, and Inspect tabs
    /// and extensible <see cref="ABDataSource"/> provider switching.
    /// </summary>
    public class AssetBundleBrowserMain : EditorWindow, IHasCustomMenu, ISerializationCallbackReceiver
    {
        private const float ToolbarHeight = 28f;
        private const float DataSourceBarHeight = 22f;

        internal enum Mode
        {
            Browser,
            Builder,
            Inspect,
        }

        private static readonly string[] s_ModeLabels =
        {
            "Configure",
            "Build",
            "Inspect",
        };

        [SerializeField]
        private Mode m_Mode;

        [SerializeField]
        private int m_DataSourceIndex;

        [SerializeField]
        internal AssetBundleManageTab m_ManageTab;

        [SerializeField]
        internal AssetBundleBuildTab m_BuildTab;

        [SerializeField]
        internal AssetBundleInspectTab m_InspectTab;

        [SerializeField]
        internal bool multiDataSource = false;

        [NonSerialized]
        private List<ABDataSource> m_DataSourceList;

        [NonSerialized]
        private Texture2D m_RefreshTexture;

        [NonSerialized]
        private GUIContent m_RefreshContent;

        public AssetBundleBrowserMain()
        {
        }

        [MenuItem("Window/AssetBundle Browser", priority = 2050)]
        private static void ShowWindow()
        {
            var window = GetWindow<AssetBundleBrowserMain>();
            window.titleContent = new GUIContent("AssetBundles");
            window.Show();
        }

        public virtual void AddItemsToMenu(GenericMenu menu)
        {
            if (menu == null)
            {
                return;
            }

            menu.AddItem(new GUIContent("Custom Sources"), multiDataSource, FlipDataSource);
        }

        private void FlipDataSource()
        {
            multiDataSource = !multiDataSource;
            Repaint();
        }

        public void OnBeforeSerialize()
        {
        }

        public void OnAfterDeserialize()
        {
        }

        private void OnEnable()
        {
            if (m_ManageTab == null)
            {
                m_ManageTab = new AssetBundleManageTab();
            }
            if (m_BuildTab == null)
            {
                m_BuildTab = new AssetBundleBuildTab();
            }
            if (m_InspectTab == null)
            {
                m_InspectTab = new AssetBundleInspectTab();
            }

            m_RefreshTexture = EditorGUIUtility.FindTexture("Refresh");
            m_RefreshContent = m_RefreshTexture != null
                ? new GUIContent(m_RefreshTexture, "Refresh data")
                : new GUIContent("Refresh");

            InitDataSources();

            Rect subPos = GetSubWindowArea();
            m_ManageTab.OnEnable(subPos, this);
            m_InspectTab.OnEnable(subPos);
            m_BuildTab.OnEnable(this, m_InspectTab);
        }

        private void OnDisable()
        {
            m_BuildTab?.OnDisable();
            m_InspectTab?.OnDisable();
        }

        private void Update()
        {
            if (m_Mode == Mode.Browser)
            {
                m_ManageTab?.Update();
            }
        }

        private void InitDataSources()
        {
            m_DataSourceList = ABDataSourceProviderUtility.CreateAllDataSources();
            if (m_DataSourceList.Count > 1)
            {
                multiDataSource = true;
                if (m_DataSourceIndex < 0 || m_DataSourceIndex >= m_DataSourceList.Count)
                {
                    m_DataSourceIndex = 0;
                }
                Model.DataSource = m_DataSourceList[m_DataSourceIndex];
            }
            else
            {
                multiDataSource = false;
            }
        }

        private Rect GetSubWindowArea()
        {
            float topOffset = ToolbarHeight + (multiDataSource ? DataSourceBarHeight : 0f);
            return new Rect(
                0f,
                topOffset,
                position.width,
                Mathf.Max(0f, position.height - topOffset));
        }

        private void OnGUI()
        {
            DrawModeToolbar();

            if (multiDataSource)
            {
                DrawDataSourceBar();
            }

            Rect subPos = GetSubWindowArea();
            switch (m_Mode)
            {
                case Mode.Browser:
                    m_ManageTab?.OnGUI(subPos);
                    break;
                case Mode.Builder:
                    m_BuildTab?.OnGUI(subPos);
                    break;
                case Mode.Inspect:
                    m_InspectTab?.OnGUI(subPos);
                    break;
            }
        }

        private void DrawModeToolbar()
        {
            EditorGUILayout.BeginHorizontal(GUILayout.Height(ToolbarHeight));

            if (m_Mode == Mode.Browser || m_Mode == Mode.Inspect)
            {
                if (GUILayout.Button(m_RefreshContent, GUILayout.Width(30f), GUILayout.Height(22f)))
                {
                    if (m_Mode == Mode.Browser)
                    {
                        m_ManageTab?.ForceReloadData();
                    }
                    else if (m_Mode == Mode.Inspect)
                    {
                        m_InspectTab?.RefreshBundles();
                    }
                }
            }
            else
            {
                GUILayout.Space(34f);
            }

            GUILayout.FlexibleSpace();

            float toolbarWidth = Mathf.Clamp(position.width - 80f, 180f, 360f);
            Mode nextMode = (Mode)GUILayout.Toolbar((int)m_Mode, s_ModeLabels, GUILayout.Width(toolbarWidth), GUILayout.Height(22f));
            if (nextMode != m_Mode)
            {
                m_Mode = nextMode;
            }

            GUILayout.FlexibleSpace();
            GUILayout.Space(34f);
            EditorGUILayout.EndHorizontal();
        }

        private void DrawDataSourceBar()
        {
            if (m_DataSourceList == null || m_DataSourceList.Count == 0)
            {
                InitDataSources();
            }

            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar, GUILayout.Height(DataSourceBarHeight));
            GUILayout.Label("Bundle Data Source:", EditorStyles.miniLabel, GUILayout.ExpandWidth(false));

            ABDataSource active = Model.DataSource;
            string buttonLabel = active != null
                ? active.Name + " (" + active.ProviderName + ")"
                : "Default (Built-in)";

            if (GUILayout.Button(buttonLabel, EditorStyles.toolbarPopup, GUILayout.MinWidth(180f)))
            {
                var menu = new GenericMenu();
                for (int i = 0; i < m_DataSourceList.Count; i++)
                {
                    int idx = i;
                    ABDataSource ds = m_DataSourceList[i];
                    string label = ds.Name + " (" + ds.ProviderName + ")";
                    menu.AddItem(new GUIContent(label), idx == m_DataSourceIndex, () => SelectDataSource(idx));
                }
                menu.ShowAsContext();
            }

            if (active != null && active.IsReadOnly())
            {
                GUILayout.Space(8f);
                GUILayout.Label("Read Only", EditorStyles.miniBoldLabel, GUILayout.ExpandWidth(false));
            }

            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
        }

        private void SelectDataSource(int index)
        {
            if (m_DataSourceList == null || index < 0 || index >= m_DataSourceList.Count)
            {
                return;
            }

            m_DataSourceIndex = index;
            Model.DataSource = m_DataSourceList[index];
            m_ManageTab?.ForceReloadData();
        }
    }
}
