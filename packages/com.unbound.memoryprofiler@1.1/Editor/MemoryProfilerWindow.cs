// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Unity.EditorCoroutines.Editor;
using Unity.MemoryProfiler.Editor.UI;
using Unity.Profiling.Memory;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Unity.MemoryProfiler.Editor
{
    internal enum WorkbenchTab
    {
        Summary = 0,
        UnityObjects = 1,
        AllOfMemory = 2,
        MemoryMap = 3,
        Comparison = 4
    }

    /// <summary>
    /// Primary Memory Profiler EditorWindow providing snapshot capture, file management,
    /// Summary / Unity Objects / All Of Memory / Memory Map / Comparison views,
    /// References / Shortest Path To Root, and Selection Details inspection.
    /// </summary>
    internal sealed class MemoryProfilerWindow : EditorWindow
    {
        const string k_WindowTitle = "Memory Profiler";
        const string k_UxmlPath = "Packages/com.unbound.memoryprofiler/Editor/UI/Workbench/MemoryProfilerView.uxml";
        const string k_UssPath = "Packages/com.unbound.memoryprofiler/Editor/UI/Workbench/MemoryProfilerView.uss";
        const string k_LightIconPath = "Packages/com.unbound.memoryprofiler/Editor/UI/Icons/Memory Profiler.png";
        const string k_DarkIconPath = "Packages/com.unbound.memoryprofiler/Editor/UI/Icons/d_Memory Profiler.png";

        sealed class AnalysisRowViewHolder
        {
            public Label NameLabel;
            public Label TypeLabel;
            public Label CountLabel;
            public Label SizeLabel;
        }

        sealed class SnapshotFileRowViewHolder
        {
            public Label NameLabel;
            public Label MetaLabel;
        }

        SnapshotFileRepository m_Repository;
        CachedSnapshot m_SnapshotA;
        CachedSnapshot m_SnapshotB;
        CachedSnapshot m_PendingComparisonSnapA;
        SnapshotComparisonResult m_ComparisonResult;

        AsyncWorkerCoroutineDummyObject m_CoroutineHost;
        EditorCoroutine m_LoadCoroutine;

        WorkbenchTab m_ActiveTab = WorkbenchTab.Summary;
        MemoryTableMode m_TableMode = MemoryTableMode.Allocated;
        bool m_GroupedUnityObjects = true;
        bool m_CompareMode;
        string m_SearchQuery = string.Empty;
        AnalysisTableRow m_SelectedRow;

        readonly List<AnalysisTableRow> m_CurrentRows = new List<AnalysisTableRow>();
        readonly List<SnapshotComparisonRow> m_CurrentComparisonRows = new List<SnapshotComparisonRow>();
        readonly StringBuilder m_FormatScratch = new StringBuilder(256);

        // UIElements references (cleared in OnDisable to prevent any retained tree references)
        Label m_TargetLabel;
        Label m_StatusLabel;
        Button m_CaptureButton;
        Button m_MemoryMapTabButton;
        Button m_CompareTabButton;
        ListView m_SnapshotListView;
        VisualElement m_MainContentContainer;
        VisualElement m_ReferencesContainer;
        VisualElement m_DetailsContainer;
        TextField m_SearchField;
        bool m_GuiInitialized;

        [MenuItem("Window/Analysis/Memory Profiler", false, 4)]
        internal static void ShowWindow()
        {
            var window = GetWindow<MemoryProfilerWindow>();
            window.Show();
            window.Focus();
        }

        void OnEnable()
        {
            Texture2D icon = LoadWindowIcon();
            titleContent = icon != null ? new GUIContent(k_WindowTitle, icon) : new GUIContent(k_WindowTitle);
            minSize = new Vector2(500f, 500f);

            m_CoroutineHost = new AsyncWorkerCoroutineDummyObject();
            MemoryProfilerSettings.SettingsChanged += OnSettingsChanged;
            EditorApplication.update += OnEditorUpdate;
            MemoryProfilerAnalytics.RecordOpenView("Window", "MemoryProfilerWindow", 1, 0f);
        }

        void OnDisable()
        {
            EditorApplication.update -= OnEditorUpdate;
            MemoryProfilerSettings.SettingsChanged -= OnSettingsChanged;

            StopActiveLoadCoroutine();
            DisposeLoadedSnapshots();

            if (m_Repository != null)
            {
                m_Repository.FilesChanged -= OnSnapshotFilesChanged;
                m_Repository.Dispose();
                m_Repository = null;
            }

            m_CoroutineHost = null;
            m_CurrentRows.Clear();
            m_CurrentComparisonRows.Clear();
            m_SelectedRow = null;

            m_TargetLabel = null;
            m_StatusLabel = null;
            m_CaptureButton = null;
            m_MemoryMapTabButton = null;
            m_CompareTabButton = null;
            m_SnapshotListView = null;
            m_MainContentContainer = null;
            m_ReferencesContainer = null;
            m_DetailsContainer = null;
            m_SearchField = null;
            m_GuiInitialized = false;
        }

        void OnEditorUpdate()
        {
            m_Repository?.PollChanges();
        }

        void OnSettingsChanged()
        {
            if (!m_GuiInitialized)
                return;
            UpdateTabVisibility();
            RebuildActiveAnalysisView();
            RefreshSelectionDetails();
        }

        void EnsureRepository()
        {
            if (m_Repository != null)
                return;
            m_Repository = new SnapshotFileRepository();
            m_Repository.FilesChanged += OnSnapshotFilesChanged;
        }

        void OnSnapshotFilesChanged()
        {
            m_SnapshotListView?.Rebuild();
        }

        void CreateGUI()
        {
            EnsureRepository();

            var root = rootVisualElement;
            root.Clear();

            var styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(k_UssPath);
            if (styleSheet != null)
                root.styleSheets.Add(styleSheet);

            var template = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(k_UxmlPath);
            if (template != null)
                template.CloneTree(root);

            BuildWorkbenchHierarchy(root);
            m_GuiInitialized = true;
            UpdateTabVisibility();
            RebuildActiveAnalysisView();
            RefreshSelectionDetails();
        }

        void BuildWorkbenchHierarchy(VisualElement root)
        {
            root.style.flexDirection = FlexDirection.Column;
            root.style.flexGrow = 1f;

            // 1. Capture & Actions Toolbar
            var toolbar = root.Q<VisualElement>("capture-toolbar") ?? CreateContainer(root, "capture-toolbar");
            toolbar.Clear();
            toolbar.style.flexDirection = FlexDirection.Row;
            toolbar.style.alignItems = Align.Center;
            toolbar.style.paddingLeft = 6f;
            toolbar.style.paddingRight = 6f;
            toolbar.style.paddingTop = 4f;
            toolbar.style.paddingBottom = 4f;
            toolbar.style.borderBottomWidth = 1f;
            toolbar.style.borderBottomColor = new Color(0.22f, 0.22f, 0.22f, 1f);

            m_TargetLabel = new Label($"Target: {m_Repository.GetActiveTargetLabel()}");
            m_TargetLabel.style.marginRight = 8f;
            toolbar.Add(m_TargetLabel);

            m_CaptureButton = new Button(OnCaptureClicked) { text = "Capture New Snapshot" };
            toolbar.Add(m_CaptureButton);

            var optionsBtn = new Button(ShowCaptureOptionsMenu) { text = "Capture Options" };
            optionsBtn.style.marginLeft = 4f;
            toolbar.Add(optionsBtn);

            var importBtn = new Button(OnImportClicked) { text = "Import" };
            importBtn.style.marginLeft = 4f;
            toolbar.Add(importBtn);

            var callstacksBtn = new Button(() => CallstacksTreeWindow.ShowWithSnapshot(m_SnapshotA)) { text = "Callstacks" };
            callstacksBtn.style.marginLeft = 4f;
            toolbar.Add(callstacksBtn);

            var exportBtn = new Button(OnExportCsvClicked) { text = "Export CSV" };
            exportBtn.style.marginLeft = 4f;
            toolbar.Add(exportBtn);

            m_StatusLabel = new Label("Ready");
            m_StatusLabel.style.marginLeft = 10f;
            m_StatusLabel.style.flexGrow = 1f;
            m_StatusLabel.style.unityTextAlign = TextAnchor.MiddleRight;
            toolbar.Add(m_StatusLabel);

            // 2. Main Split Body: Left (Snapshots) | Center (Analysis) | Right (Details & References)
            var body = root.Q<VisualElement>("workbench-body") ?? CreateContainer(root, "workbench-body");
            body.Clear();
            body.style.flexDirection = FlexDirection.Row;
            body.style.flexGrow = 1f;

            // Left: Snapshots Panel
            var leftPanel = new VisualElement { name = "snapshots-panel" };
            leftPanel.style.width = 210f;
            leftPanel.style.minWidth = 170f;
            leftPanel.style.flexDirection = FlexDirection.Column;
            leftPanel.style.borderRightWidth = 1f;
            leftPanel.style.borderRightColor = new Color(0.22f, 0.22f, 0.22f, 1f);
            leftPanel.style.paddingLeft = 6f;
            leftPanel.style.paddingRight = 6f;
            leftPanel.style.paddingTop = 6f;

            var snapHeader = new VisualElement();
            snapHeader.style.flexDirection = FlexDirection.Row;
            snapHeader.style.alignItems = Align.Center;
            snapHeader.style.marginBottom = 4f;
            var snapTitle = new Label("Snapshots") { style = { unityFontStyleAndWeight = FontStyle.Bold, flexGrow = 1f } };
            snapHeader.Add(snapTitle);
            snapHeader.Add(new Button(OpenSnapshotsFolder) { text = "Folder" });
            snapHeader.Add(new Button(() => m_Repository.Refresh()) { text = "Refresh" });
            leftPanel.Add(snapHeader);

            m_SnapshotListView = new ListView(
                (IList)m_Repository.Files,
                itemHeight: 34f,
                makeItem: MakeSnapshotFileRow,
                bindItem: BindSnapshotFileRow);
            m_SnapshotListView.style.flexGrow = 1f;
            m_SnapshotListView.selectionType = SelectionType.Multiple;
            m_SnapshotListView.itemsChosen += OnSnapshotChosen;
            leftPanel.Add(m_SnapshotListView);

            var snapActions = new VisualElement();
            snapActions.style.flexDirection = FlexDirection.Row;
            snapActions.style.marginTop = 4f;
            snapActions.style.marginBottom = 4f;
            snapActions.Add(new Button(OnOpenSelectedSnapshotClicked) { text = "Open" });
            snapActions.Add(new Button(OnCompareSelectedSnapshotsClicked) { text = "Compare" });
            snapActions.Add(new Button(OnDeleteSelectedSnapshotClicked) { text = "Delete" });
            leftPanel.Add(snapActions);
            body.Add(leftPanel);

            // Center: Tabs + Controls + Main Content
            var centerPanel = new VisualElement { name = "analysis-panel" };
            centerPanel.style.flexGrow = 1f;
            centerPanel.style.flexDirection = FlexDirection.Column;
            centerPanel.style.paddingLeft = 8f;
            centerPanel.style.paddingRight = 8f;
            centerPanel.style.paddingTop = 6f;

            var tabBar = new VisualElement { name = "analysis-tab-bar" };
            tabBar.style.flexDirection = FlexDirection.Row;
            tabBar.style.marginBottom = 6f;
            tabBar.Add(new Button(() => SelectTab(WorkbenchTab.Summary)) { text = "Summary" });
            tabBar.Add(new Button(() => SelectTab(WorkbenchTab.UnityObjects)) { text = "Unity Objects" });
            tabBar.Add(new Button(() => SelectTab(WorkbenchTab.AllOfMemory)) { text = "All Of Memory" });
            m_MemoryMapTabButton = new Button(() => SelectTab(WorkbenchTab.MemoryMap)) { text = "Memory Map" };
            tabBar.Add(m_MemoryMapTabButton);
            m_CompareTabButton = new Button(() => SelectTab(WorkbenchTab.Comparison)) { text = "Compare" };
            tabBar.Add(m_CompareTabButton);
            centerPanel.Add(tabBar);

            var filterBar = new VisualElement { name = "filter-bar" };
            filterBar.style.flexDirection = FlexDirection.Row;
            filterBar.style.alignItems = Align.Center;
            filterBar.style.marginBottom = 6f;

            m_SearchField = new TextField("Filter");
            m_SearchField.style.flexGrow = 1f;
            m_SearchField.RegisterValueChangedCallback(evt =>
            {
                m_SearchQuery = evt.newValue ?? string.Empty;
                RebuildActiveAnalysisView();
            });
            filterBar.Add(m_SearchField);

            var modeField = new EnumField("Mode", m_TableMode);
            modeField.style.width = 190f;
            modeField.RegisterValueChangedCallback(evt =>
            {
                if (evt.newValue is MemoryTableMode nextMode)
                {
                    m_TableMode = nextMode;
                    RebuildActiveAnalysisView();
                }
            });
            filterBar.Add(modeField);

            var groupedToggle = new Toggle("Grouped") { value = m_GroupedUnityObjects };
            groupedToggle.RegisterValueChangedCallback(evt =>
            {
                m_GroupedUnityObjects = evt.newValue;
                RebuildActiveAnalysisView();
            });
            filterBar.Add(groupedToggle);
            centerPanel.Add(filterBar);

            m_MainContentContainer = new VisualElement { name = "main-content" };
            m_MainContentContainer.style.flexGrow = 1f;
            centerPanel.Add(m_MainContentContainer);
            body.Add(centerPanel);

            // Right: Selection Details & References Panel
            var rightPanel = new VisualElement { name = "details-panel" };
            rightPanel.style.width = 270f;
            rightPanel.style.minWidth = 210f;
            rightPanel.style.flexDirection = FlexDirection.Column;
            rightPanel.style.borderLeftWidth = 1f;
            rightPanel.style.borderLeftColor = new Color(0.22f, 0.22f, 0.22f, 1f);
            rightPanel.style.paddingLeft = 8f;
            rightPanel.style.paddingRight = 8f;
            rightPanel.style.paddingTop = 6f;

            rightPanel.Add(new Label("Selection Details") { style = { unityFontStyleAndWeight = FontStyle.Bold, marginBottom = 4f } });
            m_DetailsContainer = new ScrollView { name = "selection-details-scroll" };
            m_DetailsContainer.style.flexGrow = 1f;
            rightPanel.Add(m_DetailsContainer);

            rightPanel.Add(new Label("References & Path To Root") { style = { unityFontStyleAndWeight = FontStyle.Bold, marginTop = 8f, marginBottom = 4f } });
            m_ReferencesContainer = new ScrollView { name = "references-scroll" };
            m_ReferencesContainer.style.flexGrow = 1f;
            rightPanel.Add(m_ReferencesContainer);

            body.Add(rightPanel);
        }

        static VisualElement CreateContainer(VisualElement parent, string name)
        {
            var ve = new VisualElement { name = name };
            parent.Add(ve);
            return ve;
        }

        void UpdateTabVisibility()
        {
            if (m_MemoryMapTabButton != null)
                m_MemoryMapTabButton.style.display = MemoryProfilerSettings.ShowMemoryMapView ? DisplayStyle.Flex : DisplayStyle.None;
            if (m_CompareTabButton != null)
                m_CompareTabButton.style.display = (m_CompareMode || m_SnapshotB != null) ? DisplayStyle.Flex : DisplayStyle.None;
        }

        void SelectTab(WorkbenchTab tab)
        {
            m_ActiveTab = tab;
            MemoryProfilerAnalytics.RecordOpenView("Tab", tab.ToString(), 1, 0f);
            RebuildActiveAnalysisView();
        }

        void RebuildActiveAnalysisView()
        {
            if (m_MainContentContainer == null)
                return;

            m_MainContentContainer.Clear();
            m_CurrentRows.Clear();
            m_CurrentComparisonRows.Clear();

            if (m_ActiveTab == WorkbenchTab.Comparison)
            {
                BuildComparisonView();
                return;
            }

            if (m_SnapshotA == null)
            {
                var empty = new Label("Capture a snapshot or select an existing .snap file from the Snapshots panel to inspect memory usage.");
                empty.style.whiteSpace = WhiteSpace.Normal;
                empty.style.marginTop = 20f;
                m_MainContentContainer.Add(empty);
                return;
            }

            switch (m_ActiveTab)
            {
                case WorkbenchTab.Summary:
                    BuildSummaryView(m_SnapshotA);
                    break;
                case WorkbenchTab.UnityObjects:
                    m_CurrentRows.AddRange(m_SnapshotA.BuildUnityObjectsRows(m_GroupedUnityObjects, m_SearchQuery));
                    BuildAnalysisTableView(m_CurrentRows);
                    break;
                case WorkbenchTab.AllOfMemory:
                    m_CurrentRows.AddRange(m_SnapshotA.BuildAllOfMemoryRows(MemoryProfilerSettings.ShowReservedMemoryBreakdown, m_SearchQuery));
                    BuildAnalysisTableView(m_CurrentRows);
                    break;
                case WorkbenchTab.MemoryMap:
                    m_CurrentRows.AddRange(m_SnapshotA.BuildMemoryMapRows(m_SearchQuery));
                    BuildAnalysisTableView(m_CurrentRows);
                    break;
            }
        }

        void BuildSummaryView(CachedSnapshot snap)
        {
            var scroll = new ScrollView();
            scroll.style.flexGrow = 1f;

            scroll.Add(new Label($"Snapshot: {snap.FileName}") { style = { unityFontStyleAndWeight = FontStyle.Bold, fontSize = 14 } });
            scroll.Add(new Label($"Captured (UTC): {snap.Metadata.RecordDateUtc:u} | Format v{snap.Metadata.FormatVersion} | File: {MemorySize.FormatBytes((ulong)snap.Metadata.FileSizeBytes)}"));

            if (!string.IsNullOrEmpty(snap.Metadata.UserDescription))
            {
                var descLabel = new Label(snap.Metadata.UserDescription);
                descLabel.style.whiteSpace = WhiteSpace.Normal;
                descLabel.style.marginTop = 6f;
                descLabel.style.marginBottom = 8f;
                scroll.Add(descLabel);
            }

            ulong totalCommitted = Math.Max(1UL, snap.TotalMemory.Committed);
            bool normalized = MemoryProfilerSettings.MemoryUsageSummaryNormalized;
            var normToggle = new Toggle("Normalize Summary Bars (%)") { value = normalized };
            normToggle.RegisterValueChangedCallback(evt =>
            {
                // Setter fires SettingsChanged -> OnSettingsChanged() -> RebuildActiveAnalysisView() once.
                MemoryProfilerSettings.MemoryUsageSummaryNormalized = evt.newValue;
            });
            scroll.Add(normToggle);

            AddSummaryRow(scroll, "Total Allocated / Resident", snap.TotalMemory, totalCommitted, normalized, new Color(0.32f, 0.56f, 0.88f, 1f));
            AddSummaryRow(scroll, "Native Memory", snap.NativeMemory, totalCommitted, normalized, new Color(0.28f, 0.72f, 0.48f, 1f));
            AddSummaryRow(scroll, "Managed Heap", snap.ManagedMemory, totalCommitted, normalized, new Color(0.86f, 0.58f, 0.24f, 1f));
            AddSummaryRow(scroll, "Graphics", snap.GraphicsMemory, totalCommitted, normalized, new Color(0.68f, 0.36f, 0.82f, 1f));
            AddSummaryRow(scroll, "Audio", snap.AudioMemory, totalCommitted, normalized, new Color(0.24f, 0.68f, 0.78f, 1f));
            AddSummaryRow(scroll, "Executables & Mapped", snap.ExecutablesAndMappedMemory, totalCommitted, normalized, new Color(0.62f, 0.62f, 0.62f, 1f));
            AddSummaryRow(scroll, "Untracked / Reserved", snap.UntrackedOrReservedMemory, totalCommitted, normalized, new Color(0.75f, 0.35f, 0.35f, 1f));

            scroll.Add(new Label("Top Issues") { style = { unityFontStyleAndWeight = FontStyle.Bold, marginTop = 12f, marginBottom = 4f } });
            if (snap.TopIssues.Count == 0)
            {
                scroll.Add(new Label("No potential memory issues detected in this snapshot."));
            }
            else
            {
                for (int i = 0; i < snap.TopIssues.Count; i++)
                {
                    var issue = snap.TopIssues[i];
                    var box = new VisualElement();
                    box.style.marginBottom = 6f;
                    box.style.paddingLeft = 8f;
                    box.style.paddingTop = 4f;
                    box.style.paddingBottom = 4f;
                    box.style.borderLeftWidth = 3f;
                    box.style.borderLeftColor = issue.Severity == "Warning"
                        ? new Color(0.92f, 0.68f, 0.2f, 1f)
                        : new Color(0.35f, 0.65f, 0.95f, 1f);
                    box.Add(new Label($"[{issue.Severity}] {issue.Title} ({MemorySize.FormatBytes(issue.AffectedSize.Committed)})")
                    {
                        style = { unityFontStyleAndWeight = FontStyle.Bold }
                    });
                    var desc = new Label(issue.Description) { style = { whiteSpace = WhiteSpace.Normal } };
                    box.Add(desc);
                    scroll.Add(box);
                }
            }

            m_MainContentContainer.Add(scroll);
        }

        static void AddSummaryRow(VisualElement parent, string title, MemorySize size, ulong totalCommitted, bool normalized, Color barColor)
        {
            var container = new VisualElement();
            container.style.marginTop = 4f;
            container.style.marginBottom = 4f;

            double pct = (size.Committed * 100.0) / totalCommitted;
            string valueText = normalized
                ? $"{pct:F1}% ({MemorySize.FormatBytes(size.Committed)})"
                : $"Allocated: {MemorySize.FormatBytes(size.Committed)} | Resident: {MemorySize.FormatBytes(size.Resident)}";

            var header = new VisualElement { style = { flexDirection = FlexDirection.Row } };
            header.Add(new Label(title) { style = { flexGrow = 1f } });
            header.Add(new Label(valueText));
            container.Add(header);

            var track = new VisualElement();
            track.style.height = 8f;
            track.style.backgroundColor = new Color(0.18f, 0.18f, 0.18f, 1f);
            track.style.marginTop = 2f;
            var fill = new VisualElement();
            fill.style.height = 8f;
            fill.style.width = Length.Percent((float)Math.Min(100.0, Math.Max(0.0, pct)));
            fill.style.backgroundColor = barColor;
            track.Add(fill);
            container.Add(track);

            parent.Add(container);
        }

        void BuildAnalysisTableView(List<AnalysisTableRow> rows)
        {
            var listView = new ListView(
                rows,
                itemHeight: 22f,
                makeItem: MakeAnalysisRowElement,
                bindItem: (ve, idx) => BindAnalysisRowElement(ve, idx));
            listView.style.flexGrow = 1f;
            listView.selectionType = SelectionType.Single;
            listView.selectionChanged += selected =>
            {
                m_SelectedRow = null;
                foreach (var obj in selected)
                {
                    if (obj is AnalysisTableRow row)
                    {
                        m_SelectedRow = row;
                        break;
                    }
                }
                RefreshSelectionDetails();
            };
            m_MainContentContainer.Add(listView);
        }

        static VisualElement MakeAnalysisRowElement()
        {
            var row = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center } };
            var nameLabel = new Label { name = "name", style = { flexGrow = 1f, overflow = Overflow.Hidden } };
            var typeLabel = new Label { name = "type", style = { width = 140f, overflow = Overflow.Hidden } };
            var countLabel = new Label { name = "count", style = { width = 56f, unityTextAlign = TextAnchor.MiddleRight } };
            var sizeLabel = new Label { name = "size", style = { width = 135f, unityTextAlign = TextAnchor.MiddleRight } };
            row.Add(nameLabel);
            row.Add(typeLabel);
            row.Add(countLabel);
            row.Add(sizeLabel);
            row.userData = new AnalysisRowViewHolder
            {
                NameLabel = nameLabel,
                TypeLabel = typeLabel,
                CountLabel = countLabel,
                SizeLabel = sizeLabel
            };
            return row;
        }

        void BindAnalysisRowElement(VisualElement element, int index)
        {
            if (index < 0 || index >= m_CurrentRows.Count)
                return;
            var holder = element.userData as AnalysisRowViewHolder;
            if (holder == null)
                return;
            var row = m_CurrentRows[index];

            holder.NameLabel.text = row.Name;
            holder.TypeLabel.text = row.TypeName;
            m_FormatScratch.Clear();
            m_FormatScratch.Append(row.ItemCount);
            holder.CountLabel.text = m_FormatScratch.ToString();

            m_FormatScratch.Clear();
            switch (m_TableMode)
            {
                case MemoryTableMode.Resident:
                    MemorySize.AppendFormattedBytes(m_FormatScratch, row.Size.Resident);
                    break;
                case MemoryTableMode.AllocatedAndResident:
                    MemorySize.AppendFormattedBytes(m_FormatScratch, row.Size.Committed);
                    m_FormatScratch.Append(" / ");
                    MemorySize.AppendFormattedBytes(m_FormatScratch, row.Size.Resident);
                    break;
                default:
                    MemorySize.AppendFormattedBytes(m_FormatScratch, row.Size.Committed);
                    break;
            }
            holder.SizeLabel.text = m_FormatScratch.ToString();
            m_FormatScratch.Clear();
            m_FormatScratch.Append("Allocated: ").Append(row.Size.Committed).Append(" B | Resident: ").Append(row.Size.Resident).Append(" B");
            holder.SizeLabel.tooltip = m_FormatScratch.ToString();
        }

        void BuildComparisonView()
        {
            if (m_SnapshotA == null || m_SnapshotB == null)
            {
                m_MainContentContainer.Add(new Label("Select two snapshots in the Snapshots panel and click Compare."));
                return;
            }

            m_ComparisonResult = SnapshotComparisonEngine.Compare(m_SnapshotA, m_SnapshotB, true, m_SearchQuery);
            m_CurrentComparisonRows.AddRange(m_ComparisonResult.Rows);

            var header = new Label(
                $"Compare A ({m_SnapshotA.FileName}) -> B ({m_SnapshotB.FileName}) | "
                + $"Delta Allocated: {MemorySize.FormatSignedDelta(m_ComparisonResult.TotalCommittedDelta)} | "
                + $"Delta Resident: {MemorySize.FormatSignedDelta(m_ComparisonResult.TotalResidentDelta)}");
            header.style.marginBottom = 6f;
            header.style.unityFontStyleAndWeight = FontStyle.Bold;
            m_MainContentContainer.Add(header);

            var listView = new ListView(
                m_CurrentComparisonRows,
                itemHeight: 22f,
                makeItem: MakeAnalysisRowElement,
                bindItem: (ve, idx) =>
                {
                    if (idx < 0 || idx >= m_CurrentComparisonRows.Count) return;
                    var holder = ve.userData as AnalysisRowViewHolder;
                    if (holder == null) return;
                    var r = m_CurrentComparisonRows[idx];
                    m_FormatScratch.Clear();
                    m_FormatScratch.Append('[').Append(r.Status).Append("] ").Append(r.Name);
                    holder.NameLabel.text = m_FormatScratch.ToString();
                    holder.TypeLabel.text = r.TypeName;
                    m_FormatScratch.Clear();
                    m_FormatScratch.Append(r.CountA).Append("->").Append(r.CountB);
                    holder.CountLabel.text = m_FormatScratch.ToString();
                    holder.SizeLabel.text = MemorySize.FormatSignedDelta(r.CommittedDelta);
                });
            listView.style.flexGrow = 1f;
            m_MainContentContainer.Add(listView);
        }

        void RefreshSelectionDetails()
        {
            if (m_DetailsContainer == null || m_ReferencesContainer == null)
                return;

            m_DetailsContainer.Clear();
            m_ReferencesContainer.Clear();

            if (m_SelectedRow == null)
            {
                m_DetailsContainer.Add(new Label("Select an item to inspect its metadata and memory impact."));
                return;
            }

            m_DetailsContainer.Add(new Label(m_SelectedRow.Name) { style = { unityFontStyleAndWeight = FontStyle.Bold } });
            m_DetailsContainer.Add(new Label($"Type: {m_SelectedRow.TypeName}"));
            m_DetailsContainer.Add(new Label($"Allocated: {MemorySize.FormatBytes(m_SelectedRow.Size.Committed)} ({m_SelectedRow.Size.Committed:N0} B)"));
            m_DetailsContainer.Add(new Label($"Resident: {MemorySize.FormatBytes(m_SelectedRow.Size.Resident)} ({m_SelectedRow.Size.Resident:N0} B)"));
            if (m_SelectedRow.Address != 0UL)
                m_DetailsContainer.Add(new Label($"Address: {StringTools.FormatHexAddress(m_SelectedRow.Address)}"));
            if (m_SelectedRow.InstanceId != 0)
                m_DetailsContainer.Add(new Label($"Instance ID: {m_SelectedRow.InstanceId}"));

            var btnRow = new VisualElement { style = { flexDirection = FlexDirection.Row, marginTop = 6f } };
            btnRow.Add(new Button(CopySelectedItemTitle) { text = "Copy Title" });
            if (m_SelectedRow.InstanceId != 0 || !string.IsNullOrEmpty(m_SelectedRow.Name))
            {
                btnRow.Add(new Button(() => EditorAssetFinderUtility.SelectInEditor(
                    m_SelectedRow.InstanceId,
                    m_SelectedRow.Name,
                    m_SelectedRow.TypeName)) { text = "Select in Editor" });
            }
            m_DetailsContainer.Add(btnRow);

            if (m_SnapshotA != null && m_SelectedRow.SourceIndex.Valid && MemoryProfilerSettings.EnableRootsAndImpact)
            {
                var impact = m_SnapshotA.ComputeImpact(m_SelectedRow.SourceIndex);
                m_DetailsContainer.Add(new Label("Memory Impact") { style = { unityFontStyleAndWeight = FontStyle.Bold, marginTop = 8f } });
                m_DetailsContainer.Add(new Label($"Self: {MemorySize.FormatBytes(impact.SelfSize.Committed)}"));
                m_DetailsContainer.Add(new Label($"Referenced Share: {MemorySize.FormatBytes(impact.ReferencedImpactSize.Committed)}"));
                m_DetailsContainer.Add(new Label($"Total Impact: {MemorySize.FormatBytes(impact.TotalImpactSize.Committed)}"));
                m_DetailsContainer.Add(new Label($"Lifetime: {(impact.IsAssetLifetime ? "Asset" : "Scene / Runtime")}"));

                var pathResult = m_SnapshotA.FindShortestPathToRoot(m_SelectedRow.SourceIndex);
                m_ReferencesContainer.Add(new Label($"Root Category: {pathResult.RootStrength} ({pathResult.RootLabel})")
                {
                    style = { unityFontStyleAndWeight = FontStyle.Bold }
                });
                for (int i = 0; i < pathResult.NativePath.Count; i++)
                    m_ReferencesContainer.Add(new Label($"  -> {m_SnapshotA.FormatNodeLabel(pathResult.NativePath[i])}"));

                if (pathResult.ManagedPath.Count > 0)
                {
                    m_ReferencesContainer.Add(new Label("Managed Shell Path:") { style = { unityFontStyleAndWeight = FontStyle.Bold, marginTop = 4f } });
                    for (int i = 0; i < pathResult.ManagedPath.Count; i++)
                        m_ReferencesContainer.Add(new Label($"  -> {m_SnapshotA.FormatNodeLabel(pathResult.ManagedPath[i])}"));
                }

                var incoming = m_SnapshotA.GetIncomingReferences(m_SelectedRow.SourceIndex);
                var outgoing = m_SnapshotA.GetOutgoingReferences(m_SelectedRow.SourceIndex);
                m_ReferencesContainer.Add(new Label($"Referenced By ({incoming.Count}) | References ({outgoing.Count})") { style = { marginTop = 6f } });
            }
        }

        void CopySelectedItemTitle()
        {
            if (m_SelectedRow == null)
                return;
            switch (MemoryProfilerSettings.DefaultCopySelectedItemTitleOption)
            {
                case CopySelectedItemTitleOption.NameOnly:
                    EditorGUIUtility.systemCopyBuffer = m_SelectedRow.Name;
                    break;
                case CopySelectedItemTitleOption.TypeOnly:
                    EditorGUIUtility.systemCopyBuffer = m_SelectedRow.TypeName;
                    break;
                default:
                    EditorGUIUtility.systemCopyBuffer = $"{m_SelectedRow.Name} ({m_SelectedRow.TypeName})";
                    break;
            }
        }

        static VisualElement MakeSnapshotFileRow()
        {
            var container = new VisualElement { style = { flexDirection = FlexDirection.Column, justifyContent = Justify.Center } };
            var nameLabel = new Label { name = "snap-name", style = { unityFontStyleAndWeight = FontStyle.Bold } };
            var metaLabel = new Label { name = "snap-meta", style = { fontSize = 10 } };
            container.Add(nameLabel);
            container.Add(metaLabel);
            container.userData = new SnapshotFileRowViewHolder
            {
                NameLabel = nameLabel,
                MetaLabel = metaLabel
            };
            return container;
        }

        void BindSnapshotFileRow(VisualElement ve, int index)
        {
            if (m_Repository == null || index < 0 || index >= m_Repository.Files.Count)
                return;
            var holder = ve.userData as SnapshotFileRowViewHolder;
            if (holder == null)
                return;
            var file = m_Repository.Files[index];
            holder.NameLabel.text = file.DisplayName;
            holder.MetaLabel.text = $"{MemorySize.FormatBytes((ulong)file.SizeBytes)} | {file.LastWriteUtc:MM-dd HH:mm}";
        }

        void OnSnapshotChosen(IEnumerable<object> chosen)
        {
            foreach (var item in chosen)
            {
                if (item is SnapshotFileModel model)
                {
                    LoadSnapshotAsync(model.FullPath, asSecond: false);
                    break;
                }
            }
        }

        void OnOpenSelectedSnapshotClicked()
        {
            if (m_SnapshotListView?.selectedItem is SnapshotFileModel model)
                LoadSnapshotAsync(model.FullPath, asSecond: false);
        }

        void OnCompareSelectedSnapshotsClicked()
        {
            if (m_SnapshotListView == null)
                return;
            var selected = new List<SnapshotFileModel>();
            foreach (var obj in m_SnapshotListView.selectedItems)
            {
                if (obj is SnapshotFileModel m)
                    selected.Add(m);
            }
            if (selected.Count >= 2)
            {
                m_CompareMode = true;
                LoadComparisonSnapshotsAsync(selected[0].FullPath, selected[1].FullPath);
            }
        }

        void OnDeleteSelectedSnapshotClicked()
        {
            if (m_SnapshotListView?.selectedItem is SnapshotFileModel model)
            {
                if (m_SnapshotA != null && string.Equals(m_SnapshotA.FilePath, model.FullPath, StringComparison.Ordinal))
                {
                    m_SnapshotA.Dispose();
                    m_SnapshotA = null;
                }
                if (m_SnapshotB != null && string.Equals(m_SnapshotB.FilePath, model.FullPath, StringComparison.Ordinal))
                {
                    m_SnapshotB.Dispose();
                    m_SnapshotB = null;
                }
                m_Repository.DeleteSnapshot(model);
                RebuildActiveAnalysisView();
            }
        }

        void OnCaptureClicked()
        {
            EnsureRepository();
            if (m_StatusLabel != null)
                m_StatusLabel.text = "Capturing snapshot...";

            m_Repository.CaptureSnapshot(
                beforeCaptureEditor: DisposeLoadedSnapshots,
                onCompleted: (path, ok) =>
                {
                    if (m_StatusLabel != null)
                        m_StatusLabel.text = ok ? $"Captured {Path.GetFileName(path)}" : "Capture failed";
                    if (ok && !string.IsNullOrEmpty(path))
                        LoadSnapshotAsync(path, asSecond: false);
                });
        }

        void ShowCaptureOptionsMenu()
        {
            var menu = new GenericMenu();
            CaptureFlags flags = MemoryProfilerSettings.SnapshotCaptureFlags;

            AddFlagToggle(menu, "Managed Objects", flags, CaptureFlags.ManagedObjects);
            AddFlagToggle(menu, "Native Objects", flags, CaptureFlags.NativeObjects);
            AddFlagToggle(menu, "Native Allocations", flags, CaptureFlags.NativeAllocations);
            AddFlagToggle(menu, "Native Allocation Sites", flags, CaptureFlags.NativeAllocationSites);
            AddFlagToggle(menu, "Native Stack Traces", flags, CaptureFlags.NativeStackTraces);
            menu.AddSeparator(string.Empty);
            menu.AddItem(new GUIContent("Capture Screenshot"), MemoryProfilerSettings.CaptureWithScreenshot,
                () => MemoryProfilerSettings.CaptureWithScreenshot = !MemoryProfilerSettings.CaptureWithScreenshot);
            menu.AddItem(new GUIContent("Run GC Before Editor Capture"), MemoryProfilerSettings.GCCollectWhenCapturingEditor,
                () => MemoryProfilerSettings.GCCollectWhenCapturingEditor = !MemoryProfilerSettings.GCCollectWhenCapturingEditor);
            menu.AddItem(new GUIContent("Close Open Snapshots Before Capture"), MemoryProfilerSettings.CloseSnapshotsWhenCapturingEditor,
                () => MemoryProfilerSettings.CloseSnapshotsWhenCapturingEditor = !MemoryProfilerSettings.CloseSnapshotsWhenCapturingEditor);
            menu.AddSeparator(string.Empty);
            menu.AddItem(new GUIContent("Open Preferences..."), false,
                () => SettingsService.OpenUserPreferences(MemoryProfilerSettingsProvider.PreferencesPath));

            menu.ShowAsContext();
        }

        static void AddFlagToggle(GenericMenu menu, string label, CaptureFlags current, CaptureFlags flag)
        {
            bool enabled = (current & flag) != 0;
            menu.AddItem(new GUIContent(label), enabled, () =>
            {
                CaptureFlags next = MemoryProfilerSettings.SnapshotCaptureFlags;
                next = (next & flag) != 0 ? (next & ~flag) : (next | flag);
                MemoryProfilerSettings.SnapshotCaptureFlags = next;
            });
        }

        void OnImportClicked()
        {
            EnsureRepository();
            string path = EditorUtility.OpenFilePanel("Import Memory Snapshot", MemoryProfilerSettings.LastImportPath, "snap,memsnap,memsnap2,memsnap3");
            if (string.IsNullOrEmpty(path))
                return;

            var sw = System.Diagnostics.Stopwatch.StartNew();
            string imported = m_Repository.ImportSnapshot(path);
            sw.Stop();
            MemoryProfilerAnalytics.RecordImport("File", (float)sw.Elapsed.TotalSeconds);

            if (!string.IsNullOrEmpty(imported))
                LoadSnapshotAsync(imported, asSecond: false);
        }

        void OnExportCsvClicked()
        {
            if (m_CurrentRows.Count == 0)
                return;
            string outPath = EditorUtility.SaveFilePanel("Export Analysis Table CSV", string.Empty, "memory-analysis.csv", "csv");
            if (!string.IsNullOrEmpty(outPath))
                ExportUtility.ExportAnalysisRowsToCsv(outPath, m_CurrentRows);
        }

        static void OpenSnapshotsFolder()
        {
            string dir = PathHelpers.GetResolvedSnapshotStorageDirectory();
            if (!string.IsNullOrEmpty(dir))
            {
                if (!Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
                EditorUtility.RevealInFinder(dir);
            }
        }

        void LoadSnapshotAsync(string filePath, bool asSecond)
        {
            StopActiveLoadCoroutine();
            m_LoadCoroutine = EditorCoroutineUtility.StartCoroutine(LoadSnapshotRoutine(filePath, asSecond), m_CoroutineHost);
        }

        void LoadComparisonSnapshotsAsync(string pathA, string pathB)
        {
            StopActiveLoadCoroutine();
            m_LoadCoroutine = EditorCoroutineUtility.StartCoroutine(LoadComparisonRoutine(pathA, pathB), m_CoroutineHost);
        }

        IEnumerator LoadSnapshotRoutine(string filePath, bool asSecond)
        {
            if (m_StatusLabel != null)
                m_StatusLabel.text = $"Loading {Path.GetFileName(filePath)}...";
            yield return null;

            var sw = System.Diagnostics.Stopwatch.StartNew();
            CachedSnapshot loaded = null;
            bool ok = false;
            try
            {
                loaded = new CachedSnapshot(filePath);
                ok = true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Memory Profiler failed to open snapshot '{filePath}': {ex.Message}");
            }
            sw.Stop();

            MemoryProfilerAnalytics.RecordLoad("Single", (float)sw.Elapsed.TotalSeconds, ok, ok ? 1 : 0, 1, Path.GetFileName(filePath));
            if (ok)
            {
                if (asSecond)
                {
                    m_SnapshotB?.Dispose();
                    m_SnapshotB = loaded;
                }
                else
                {
                    m_SnapshotA?.Dispose();
                    m_SnapshotA = loaded;
                }
                if (m_StatusLabel != null)
                    m_StatusLabel.text = $"Loaded {loaded.FileName}";
                UpdateTabVisibility();
                RebuildActiveAnalysisView();
            }
            else if (m_StatusLabel != null)
            {
                m_StatusLabel.text = "Failed to load snapshot";
            }

            m_LoadCoroutine = null;
        }

        IEnumerator LoadComparisonRoutine(string pathA, string pathB)
        {
            if (m_StatusLabel != null)
                m_StatusLabel.text = "Loading comparison snapshots...";
            yield return null;

            CachedSnapshot snapA = null;
            CachedSnapshot snapB = null;
            bool ok = false;
            try
            {
                snapA = new CachedSnapshot(pathA);
                m_PendingComparisonSnapA = snapA;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Memory Profiler failed to open baseline snapshot '{pathA}': {ex.Message}");
                snapA?.Dispose();
                m_PendingComparisonSnapA = null;
                if (m_StatusLabel != null)
                    m_StatusLabel.text = "Failed to load baseline snapshot";
                m_LoadCoroutine = null;
                yield break;
            }

            yield return null;

            try
            {
                snapB = new CachedSnapshot(pathB);
                ok = true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Memory Profiler failed to open comparison snapshot '{pathB}': {ex.Message}");
                snapB?.Dispose();
                snapA.Dispose();
                m_PendingComparisonSnapA = null;
                if (m_StatusLabel != null)
                    m_StatusLabel.text = "Failed to load comparison snapshot";
                m_LoadCoroutine = null;
                yield break;
            }

            if (ok)
            {
                m_PendingComparisonSnapA = null;
                DisposeLoadedSnapshots();
                m_SnapshotA = snapA;
                m_SnapshotB = snapB;
                m_ActiveTab = WorkbenchTab.Comparison;
                if (m_StatusLabel != null)
                    m_StatusLabel.text = $"Comparing {snapA.FileName} vs {snapB.FileName}";
                UpdateTabVisibility();
                RebuildActiveAnalysisView();
            }

            m_LoadCoroutine = null;
        }

        void StopActiveLoadCoroutine()
        {
            if (m_LoadCoroutine != null)
            {
                EditorCoroutineUtility.StopCoroutine(m_LoadCoroutine);
                m_LoadCoroutine = null;
            }
            if (m_PendingComparisonSnapA != null)
            {
                m_PendingComparisonSnapA.Dispose();
                m_PendingComparisonSnapA = null;
            }
        }

        void DisposeLoadedSnapshots()
        {
            m_SnapshotA?.Dispose();
            m_SnapshotA = null;
            m_SnapshotB?.Dispose();
            m_SnapshotB = null;
            m_ComparisonResult = null;
        }

        static Texture2D LoadWindowIcon()
        {
            string path = EditorGUIUtility.isProSkin ? k_DarkIconPath : k_LightIconPath;
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
