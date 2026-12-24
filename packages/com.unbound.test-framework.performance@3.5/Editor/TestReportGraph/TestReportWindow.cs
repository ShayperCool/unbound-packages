// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Unity.PerformanceTesting.Data;
using Unity.PerformanceTesting.Editor.UIElements;
using Unity.PerformanceTesting.Runtime;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;
using DataSampleGroup = Unity.PerformanceTesting.Data.SampleGroup;

namespace Unity.PerformanceTesting.Editor
{
    internal class TestReportWindow : EditorWindow
    {
        private const string ReportShaderName = "Unlit/TestReportShader";
        private const double FilePollIntervalSeconds = 3.0;
        private static readonly char[] s_CsvSpecialChars = { ',', '"', '\n', '\r' };

        public Color m_colorWhite = Color.white;
        public Color m_colorBarBackground = new Color(0.18f, 0.18f, 0.18f, 1.0f);
        public Color m_colorBoxAndWhiskerBackground = new Color(0.14f, 0.14f, 0.14f, 1.0f);
        public Color m_colorBar = new Color(0.28f, 0.56f, 0.85f, 1.0f);
        public Color m_colorStandardLine = new Color(0.75f, 0.75f, 0.75f, 0.8f);
        public Color m_colorMedianLine = new Color(0.95f, 0.72f, 0.20f, 1.0f);
        public Color m_colorMedianText = new Color(0.95f, 0.72f, 0.20f, 1.0f);
        public Color m_colorWarningText = new Color(0.95f, 0.35f, 0.25f, 1.0f);
        public Color m_toolbarSeparator = new Color(0.12f, 0.12f, 0.12f, 1.0f);
        public string searchString = string.Empty;

        [NonSerialized] private Run m_Run;
        [NonSerialized] private PerformanceTestResult m_SelectedTest;
        [NonSerialized] private int m_SelectedSampleGroupIndex;
        [NonSerialized] private SampleGroupAdditionalData m_SelectedGroupData;
        [NonSerialized] private ToolbarWithSearch m_Toolbar;
        [NonSerialized] private TreeViewState m_TreeViewState;
        [NonSerialized] private TestListTable m_TestListTable;
        [NonSerialized] private Material m_GraphMaterial;
        [NonSerialized] private DateTime m_LastLoadedWriteTimeUtc;
        [NonSerialized] private double m_LastPollEditorTime;
        [NonSerialized] private bool m_HasNewData;
        [NonSerialized] private Vector2 m_DetailsScroll;
        [NonSerialized] private string[] m_SampleGroupNames = Array.Empty<string>();
        [NonSerialized] private Action m_OnRefresh;
        [NonSerialized] private Action m_OnClear;
        [NonSerialized] private Action m_OnExportCsv;

        [MenuItem("Window/General/Performance Test Report", false, 202)]
        public static void OpenWindow()
        {
            var window = GetWindow<TestReportWindow>("Performance Test Report");
            window.minSize = new Vector2(640f, 480f);
            window.Show();
        }

        private void OnEnable()
        {
            minSize = new Vector2(640f, 480f);
            m_Toolbar = new ToolbarWithSearch();
            m_OnRefresh = LoadResults;
            m_OnClear = ClearResults;
            m_OnExportCsv = ExportCsv;
            m_TreeViewState = new TreeViewState();
            m_TestListTable = new TestListTable(m_TreeViewState, TestListTable.CreateHeader(), OnTestSelected);
            EnsureGraphMaterial();
            LoadResults();
        }

        private void OnDisable()
        {
            DestroyGraphMaterial();
        }

        private void OnDestroy()
        {
            DestroyGraphMaterial();
        }

        private void Update()
        {
            double now = EditorApplication.timeSinceStartup;
            if (now - m_LastPollEditorTime < FilePollIntervalSeconds)
                return;

            m_LastPollEditorTime = now;
            string path = PerformanceTestRunSaver.DefaultResultsJsonPath;
            if (!File.Exists(path))
                return;

            DateTime writeTime = File.GetLastWriteTimeUtc(path);
            if (writeTime > m_LastLoadedWriteTimeUtc)
            {
                m_HasNewData = true;
                Repaint();
            }
        }

        private void OnGUI()
        {
            if (m_Toolbar == null)
                m_Toolbar = new ToolbarWithSearch();
            if (m_OnRefresh == null)
            {
                m_OnRefresh = LoadResults;
                m_OnClear = ClearResults;
                m_OnExportCsv = ExportCsv;
            }
            if (m_TestListTable == null)
                m_TestListTable = new TestListTable(m_TreeViewState ?? new TreeViewState(), TestListTable.CreateHeader(), OnTestSelected);

            bool hasResults = m_Run != null && m_Run.Results != null && m_Run.Results.Count > 0;
            string newSearch = m_Toolbar.OnGUI(
                searchString,
                m_HasNewData,
                hasResults,
                m_OnRefresh,
                m_OnClear,
                m_OnExportCsv);

            if (!string.Equals(newSearch, searchString, StringComparison.Ordinal))
            {
                searchString = newSearch;
                m_TestListTable.SetSearchFilter(searchString);
            }

            Rect sepRect = GUILayoutUtility.GetRect(position.width, 1f, GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(sepRect, m_toolbarSeparator);

            if (!hasResults)
            {
                EditorGUILayout.HelpBox(
                    "No performance test results found at '" + PerformanceTestRunSaver.DefaultResultsJsonPath +
                    "'. Run [Performance] tests to generate results.",
                    MessageType.Info);
                return;
            }

            float tableHeight = Mathf.Max(140f, position.height * 0.42f);
            Rect tableRect = GUILayoutUtility.GetRect(
                0f,
                position.width,
                tableHeight,
                tableHeight,
                GUILayout.ExpandWidth(true));
            m_TestListTable.OnGUI(tableRect);

            EditorGUILayout.Space(4f);
            DrawSelectedTestDetails();
        }

        private void LoadResults()
        {
            m_HasNewData = false;
            m_SelectedTest = null;
            m_SelectedSampleGroupIndex = 0;
            m_SelectedGroupData = null;
            m_SampleGroupNames = Array.Empty<string>();

            string path = PerformanceTestRunSaver.DefaultResultsJsonPath;
            if (!File.Exists(path))
            {
                m_Run = null;
                m_LastLoadedWriteTimeUtc = DateTime.MinValue;
                m_TestListTable?.SetData(null, searchString);
                Repaint();
                return;
            }

            try
            {
                m_LastLoadedWriteTimeUtc = File.GetLastWriteTimeUtc(path);
                string json = File.ReadAllText(path);
                m_Run = JsonUtility.FromJson<Run>(json);
                m_TestListTable?.SetData(m_Run?.Results, searchString);
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to load performance test report from '{path}': {ex.Message}");
                m_Run = null;
                m_TestListTable?.SetData(null, searchString);
            }

            Repaint();
        }

        private void ClearResults()
        {
            string path = PerformanceTestRunSaver.DefaultResultsJsonPath;
            if (File.Exists(path))
            {
                try
                {
                    File.Delete(path);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"Failed to delete '{path}': {ex.Message}");
                }
            }

            m_Run = null;
            m_SelectedTest = null;
            m_SelectedGroupData = null;
            m_SelectedSampleGroupIndex = 0;
            m_SampleGroupNames = Array.Empty<string>();
            m_HasNewData = false;
            m_LastLoadedWriteTimeUtc = DateTime.MinValue;
            m_TestListTable?.SetData(null, searchString);
            Repaint();
        }

        private void ExportCsv()
        {
            if (m_Run == null || m_Run.Results == null || m_Run.Results.Count == 0)
                return;

            string savePath = EditorUtility.SaveFilePanel(
                "Export Performance Test Results as CSV",
                Application.dataPath,
                "PerformanceTestResults.csv",
                "csv");

            if (string.IsNullOrEmpty(savePath))
                return;

            try
            {
                string csv = BuildCsv(m_Run);
                File.WriteAllText(savePath, csv, new UTF8Encoding(false));
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to export CSV to '{savePath}': {ex.Message}");
            }
        }

        internal static string BuildCsv(Run run)
        {
            var sb = new StringBuilder(1024);
            sb.AppendLine("Test Name,Sample Group,Unit,Increase Is Better,Sample Count,Min,Median,Max,Average,Standard Deviation,Sum");

            if (run?.Results == null)
                return sb.ToString();

            for (int r = 0; r < run.Results.Count; r++)
            {
                var res = run.Results[r];
                if (res?.SampleGroups == null)
                    continue;

                for (int g = 0; g < res.SampleGroups.Count; g++)
                {
                    var sg = res.SampleGroups[g];
                    if (sg == null)
                        continue;

                    int sampleCount = sg.Samples != null ? sg.Samples.Count : 0;
                    sb.Append(EscapeCsv(res.Name)).Append(',');
                    sb.Append(EscapeCsv(sg.Name)).Append(',');
                    sb.Append(EscapeCsv(sg.Unit.ToString())).Append(',');
                    sb.Append(sg.IncreaseIsBetter ? "Yes" : "No").Append(',');
                    sb.Append(sampleCount.ToString(CultureInfo.InvariantCulture)).Append(',');
                    sb.Append(sg.Min.ToString("R", CultureInfo.InvariantCulture)).Append(',');
                    sb.Append(sg.Median.ToString("R", CultureInfo.InvariantCulture)).Append(',');
                    sb.Append(sg.Max.ToString("R", CultureInfo.InvariantCulture)).Append(',');
                    sb.Append(sg.Average.ToString("R", CultureInfo.InvariantCulture)).Append(',');
                    sb.Append(sg.StandardDeviation.ToString("R", CultureInfo.InvariantCulture)).Append(',');
                    sb.AppendLine(sg.Sum.ToString("R", CultureInfo.InvariantCulture));
                }
            }

            return sb.ToString();
        }

        private static string EscapeCsv(string field)
        {
            if (string.IsNullOrEmpty(field))
                return string.Empty;

            if (field.IndexOfAny(s_CsvSpecialChars) >= 0)
                return "\"" + field.Replace("\"", "\"\"") + "\"";

            return field;
        }

        private void OnTestSelected(PerformanceTestResult selected)
        {
            m_SelectedTest = selected;
            m_SelectedSampleGroupIndex = 0;

            if (selected?.SampleGroups != null && selected.SampleGroups.Count > 0)
            {
                m_SampleGroupNames = new string[selected.SampleGroups.Count];
                for (int i = 0; i < selected.SampleGroups.Count; i++)
                    m_SampleGroupNames[i] = selected.SampleGroups[i]?.Name ?? ("Group " + i);

                m_SelectedGroupData = new SampleGroupAdditionalData(selected.SampleGroups[0]);
            }
            else
            {
                m_SampleGroupNames = Array.Empty<string>();
                m_SelectedGroupData = null;
            }

            Repaint();
        }

        private void DrawSelectedTestDetails()
        {
            if (m_SelectedTest == null)
            {
                EditorGUILayout.LabelField("Select a performance test to inspect sample statistics and charts.", EditorStyles.centeredGreyMiniLabel);
                return;
            }

            using (var scroll = new EditorGUILayout.ScrollViewScope(m_DetailsScroll))
            {
                m_DetailsScroll = scroll.scrollPosition;

                EditorGUILayout.LabelField(m_SelectedTest.Name ?? m_SelectedTest.MethodName, EditorStyles.boldLabel);

                if (m_SelectedTest.SampleGroups == null || m_SelectedTest.SampleGroups.Count == 0)
                {
                    EditorGUILayout.HelpBox("This test did not record any sample groups.", MessageType.Info);
                    return;
                }

                int nextIdx = EditorGUILayout.Popup("Sample Group", m_SelectedSampleGroupIndex, m_SampleGroupNames);
                if (nextIdx != m_SelectedSampleGroupIndex)
                {
                    m_SelectedSampleGroupIndex = nextIdx;
                    m_SelectedGroupData = new SampleGroupAdditionalData(m_SelectedTest.SampleGroups[nextIdx]);
                }

                var sg = m_SelectedTest.SampleGroups[m_SelectedSampleGroupIndex];
                if (m_SelectedGroupData == null || m_SelectedGroupData.SampleGroup != sg)
                    m_SelectedGroupData = new SampleGroupAdditionalData(sg);

                string unitSuffix = Utils.GetShortUnitName(sg.Unit);
                using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
                {
                    DrawStatColumn("Samples", (sg.Samples?.Count ?? 0).ToString(CultureInfo.InvariantCulture));
                    DrawStatColumn("Min", FormatStat(sg.Min, unitSuffix));
                    DrawStatColumn("Median", FormatStat(sg.Median, unitSuffix));
                    DrawStatColumn("Max", FormatStat(sg.Max, unitSuffix));
                    DrawStatColumn("Avg", FormatStat(sg.Average, unitSuffix));
                    DrawStatColumn("StdDev", FormatStat(sg.StandardDeviation, unitSuffix));
                    DrawStatColumn("Sum", FormatStat(sg.Sum, unitSuffix));
                }

                Rect graphRect = GUILayoutUtility.GetRect(
                    200f,
                    Mathf.Max(140f, position.height * 0.25f),
                    GUILayout.ExpandWidth(true));
                DrawSampleBarGraph(graphRect, m_SelectedGroupData);

                EditorGUILayout.Space(4f);
                Rect whiskerRect = GUILayoutUtility.GetRect(200f, 44f, GUILayout.ExpandWidth(true));
                DrawBoxAndWhiskerPlot(whiskerRect, m_SelectedGroupData);
            }
        }

        private static void DrawStatColumn(string title, string value)
        {
            using (new EditorGUILayout.VerticalScope())
            {
                EditorGUILayout.LabelField(title, EditorStyles.miniBoldLabel, GUILayout.MinWidth(55f));
                EditorGUILayout.LabelField(value, EditorStyles.miniLabel, GUILayout.MinWidth(55f));
            }
        }

        private static string FormatStat(double value, string unitSuffix)
        {
            return string.IsNullOrEmpty(unitSuffix)
                ? value.ToString("0.000", CultureInfo.InvariantCulture)
                : value.ToString("0.000", CultureInfo.InvariantCulture) + " " + unitSuffix;
        }

        private void DrawSampleBarGraph(Rect rect, SampleGroupAdditionalData data)
        {
            if (Event.current.type != EventType.Repaint)
                return;

            EnsureGraphMaterial();
            var sg = data?.SampleGroup;
            if (sg == null || sg.Samples == null || sg.Samples.Count == 0 || m_GraphMaterial == null)
                return;

            GUI.BeginClip(rect);
            try
            {
                GL.PushMatrix();
                m_GraphMaterial.SetPass(0);
                GL.LoadPixelMatrix(0f, rect.width, rect.height, 0f);

                DrawGlQuad(0f, 0f, rect.width, rect.height, m_colorBarBackground);

                int count = sg.Samples.Count;
                double maxVal = sg.Max > 0.0 ? sg.Max : 1.0;
                double minVal = Math.Min(0.0, sg.Min);
                double span = maxVal - minVal;
                if (span <= 0.0 || double.IsInfinity(span) || double.IsNaN(span))
                    span = 1.0;

                float padX = 6f;
                float padY = 6f;
                float innerW = Mathf.Max(1f, rect.width - padX * 2f);
                float innerH = Mathf.Max(1f, rect.height - padY * 2f);
                float barStep = innerW / count;
                float barW = Mathf.Max(1f, barStep - (barStep > 3f ? 1f : 0f));

                GL.Begin(GL.QUADS);
                GL.Color(m_colorBar);
                for (int i = 0; i < count; i++)
                {
                    double norm = (sg.Samples[i] - minVal) / span;
                    float h = Mathf.Clamp((float)(norm * innerH), 1f, innerH);
                    float x0 = padX + i * barStep;
                    float x1 = x0 + barW;
                    float y1 = rect.height - padY;
                    float y0 = y1 - h;

                    GL.Vertex3(x0, y0, 0f);
                    GL.Vertex3(x1, y0, 0f);
                    GL.Vertex3(x1, y1, 0f);
                    GL.Vertex3(x0, y1, 0f);
                }
                GL.End();

                // Draw median line overlay.
                double medianNorm = (sg.Median - minVal) / span;
                float medianY = rect.height - padY - Mathf.Clamp((float)(medianNorm * innerH), 0f, innerH);
                DrawGlLine(padX, medianY, rect.width - padX, medianY, m_colorMedianLine);

                GL.PopMatrix();
            }
            finally
            {
                GUI.EndClip();
            }
        }

        private void DrawBoxAndWhiskerPlot(Rect rect, SampleGroupAdditionalData data)
        {
            if (Event.current.type != EventType.Repaint)
                return;

            EnsureGraphMaterial();
            var sg = data?.SampleGroup;
            if (sg == null || sg.Samples == null || sg.Samples.Count == 0 || m_GraphMaterial == null)
                return;

            GUI.BeginClip(rect);
            try
            {
                GL.PushMatrix();
                m_GraphMaterial.SetPass(0);
                GL.LoadPixelMatrix(0f, rect.width, rect.height, 0f);

                DrawGlQuad(0f, 0f, rect.width, rect.height, m_colorBoxAndWhiskerBackground);

                float padX = 12f;
                float innerW = Mathf.Max(1f, rect.width - padX * 2f);
                float midY = rect.height * 0.5f;
                float boxHalfH = Mathf.Max(4f, rect.height * 0.28f);

                double range = sg.Max - sg.Min;
                float MapX(double val)
                {
                    if (range <= 0.0 || double.IsInfinity(range) || double.IsNaN(range))
                        return padX + innerW * 0.5f;
                    double t = (val - sg.Min) / range;
                    return padX + Mathf.Clamp01((float)t) * innerW;
                }

                float xLow = MapX(data.LowerWhisker);
                float xQ1 = MapX(data.Q1);
                float xMed = MapX(sg.Median);
                float xQ3 = MapX(data.Q3);
                float xHigh = MapX(data.UpperWhisker);

                // Whisker horizontal stems and end caps.
                DrawGlLine(xLow, midY, xQ1, midY, m_colorStandardLine);
                DrawGlLine(xQ3, midY, xHigh, midY, m_colorStandardLine);
                DrawGlLine(xLow, midY - boxHalfH * 0.6f, xLow, midY + boxHalfH * 0.6f, m_colorStandardLine);
                DrawGlLine(xHigh, midY - boxHalfH * 0.6f, xHigh, midY + boxHalfH * 0.6f, m_colorStandardLine);

                // Interquartile box [Q1, Q3].
                DrawGlQuad(xQ1, midY - boxHalfH, Mathf.Max(2f, xQ3 - xQ1), boxHalfH * 2f, m_colorBar);

                // Median vertical bar.
                DrawGlLine(xMed, midY - boxHalfH, xMed, midY + boxHalfH, m_colorMedianLine);

                GL.PopMatrix();
            }
            finally
            {
                GUI.EndClip();
            }
        }

        private static void DrawGlQuad(float x, float y, float w, float h, Color color)
        {
            GL.Begin(GL.QUADS);
            GL.Color(color);
            GL.Vertex3(x, y, 0f);
            GL.Vertex3(x + w, y, 0f);
            GL.Vertex3(x + w, y + h, 0f);
            GL.Vertex3(x, y + h, 0f);
            GL.End();
        }

        private static void DrawGlLine(float x0, float y0, float x1, float y1, Color color)
        {
            GL.Begin(GL.LINES);
            GL.Color(color);
            GL.Vertex3(x0, y0, 0f);
            GL.Vertex3(x1, y1, 0f);
            GL.End();
        }

        private void EnsureGraphMaterial()
        {
            if (m_GraphMaterial != null)
                return;

            var shader = Shader.Find(ReportShaderName);
            if (shader != null)
            {
                m_GraphMaterial = new Material(shader)
                {
                    hideFlags = HideFlags.HideAndDontSave
                };
            }
        }

        private void DestroyGraphMaterial()
        {
            if (m_GraphMaterial != null)
            {
                DestroyImmediate(m_GraphMaterial);
                m_GraphMaterial = null;
            }
        }
    }
}
