// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnityEditor.Recorder
{
    public class RecorderWindow : EditorWindow
    {
        public const string MenuRoot = "Window/General/Recorder/";
        public const int MenuRootIndex = 1000;

        private RecorderControllerSettings m_ControllerSettings;
        private RecorderController m_Controller;
        private RecorderSettings m_SelectedRecorder;
        private Editor m_SelectedRecorderEditor;
        private Vector2 m_ListScrollPos;
        private Vector2 m_InspectorScrollPos;
        private bool m_PendingPlayModeStart;

        public RecorderWindow()
        {
        }

        [MenuItem(MenuRoot + "Recorder Window", false, MenuRootIndex)]
        internal static void ShowRecorderWindow()
        {
            var win = GetWindow<RecorderWindow>("Recorder");
            win.minSize = new Vector2(560, 320);
            win.Show();
        }

        private void OnEnable()
        {
            if (m_ControllerSettings == null)
                m_ControllerSettings = RecorderControllerSettings.GetGlobalSettings();

            EnsureController();
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private void OnDisable()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            DestroySelectedEditor();
            if (m_ControllerSettings != null)
                m_ControllerSettings.Save();
        }

        public void SetRecorderControllerSettings(RecorderControllerSettings settings)
        {
            if (IsRecording())
                StopRecording();

            m_ControllerSettings = settings ?? RecorderControllerSettings.GetGlobalSettings();
            m_Controller = new RecorderController(m_ControllerSettings);
            m_SelectedRecorder = null;
            DestroySelectedEditor();
            Repaint();
        }

        public void ApplyPreset(RecorderControllerSettingsPreset preset)
        {
            if (preset == null)
                return;

            EnsureSettings();
            preset.ApplyTo(m_ControllerSettings);
            m_ControllerSettings.Save();
            m_SelectedRecorder = null;
            DestroySelectedEditor();
            Repaint();
        }

        public void StartRecording()
        {
            EnsureController();
            if (IsRecording())
                return;

            if (!EditorApplication.isPlaying)
            {
                m_PendingPlayModeStart = true;
                EditorApplication.isPlaying = true;
                return;
            }

            m_Controller.PrepareRecording();
            m_Controller.StartRecording();
            Repaint();
        }

        public void StopRecording()
        {
            m_PendingPlayModeStart = false;
            if (m_Controller != null && m_Controller.IsRecording())
                m_Controller.StopRecording();
            Repaint();
        }

        public bool IsRecording()
        {
            return m_Controller != null && m_Controller.IsRecording();
        }

        private void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode && m_PendingPlayModeStart)
            {
                m_PendingPlayModeStart = false;
                EnsureController();
                m_Controller.PrepareRecording();
                m_Controller.StartRecording();
                Repaint();
            }
            else if (state == PlayModeStateChange.ExitingPlayMode)
            {
                m_PendingPlayModeStart = false;
                if (IsRecording())
                    StopRecording();
            }
        }

        private void OnGUI()
        {
            EnsureController();

            DrawTopToolbar();

            EditorGUILayout.BeginHorizontal();
            DrawRecorderListPane();
            DrawInspectorPane();
            EditorGUILayout.EndHorizontal();

            StatusBarHelper.DrawStatusBar(IsRecording() ? "Recording in progress..." : "Ready");
        }

        private void DrawTopToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            bool recording = IsRecording();
            if (GUILayout.Button(recording ? "STOP RECORDING" : "START RECORDING", EditorStyles.toolbarButton, GUILayout.Width(140)))
            {
                if (recording)
                    StopRecording();
                else
                    StartRecording();
            }

            EditorGUI.BeginDisabledGroup(recording);
            m_ControllerSettings.RecordMode = (RecordMode)EditorGUILayout.EnumPopup(m_ControllerSettings.RecordMode, EditorStyles.toolbarPopup, GUILayout.Width(110));
            m_ControllerSettings.FrameRatePlayback = (FrameRatePlayback)EditorGUILayout.EnumPopup(m_ControllerSettings.FrameRatePlayback, EditorStyles.toolbarPopup, GUILayout.Width(90));
            m_ControllerSettings.FrameRate = EditorGUILayout.FloatField(m_ControllerSettings.FrameRate, GUILayout.Width(50));
            m_ControllerSettings.CapFrameRate = GUILayout.Toggle(m_ControllerSettings.CapFrameRate, "Cap FPS", EditorStyles.toolbarButton, GUILayout.Width(65));
            m_ControllerSettings.ExitPlayMode = GUILayout.Toggle(m_ControllerSettings.ExitPlayMode, "Exit Play", EditorStyles.toolbarButton, GUILayout.Width(70));
            EditorGUI.EndDisabledGroup();

            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
        }

        private void DrawRecorderListPane()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(210));
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            GUILayout.Label("Recorder List", EditorStyles.boldLabel);
            GUILayout.FlexibleSpace();
            EditorGUI.BeginDisabledGroup(IsRecording());
            if (GUILayout.Button("+ Add", EditorStyles.toolbarDropDown, GUILayout.Width(55)))
                ShowAddRecorderMenu();
            EditorGUI.EndDisabledGroup();
            EditorGUILayout.EndHorizontal();

            m_ListScrollPos = EditorGUILayout.BeginScrollView(m_ListScrollPos);
            RecorderSettings toRemove = null;
            foreach (var rec in m_ControllerSettings.RecorderSettings)
            {
                if (rec == null)
                    continue;

                EditorGUILayout.BeginHorizontal();
                EditorGUI.BeginDisabledGroup(IsRecording());
                rec.Enabled = EditorGUILayout.Toggle(rec.Enabled, GUILayout.Width(18));
                EditorGUI.EndDisabledGroup();

                bool selected = ReferenceEquals(rec, m_SelectedRecorder);
                var style = selected ? EditorStyles.whiteLabel : EditorStyles.label;
                if (GUILayout.Button(string.IsNullOrEmpty(rec.name) ? rec.GetType().Name : rec.name, style))
                    SelectRecorder(rec);

                EditorGUI.BeginDisabledGroup(IsRecording());
                if (GUILayout.Button("x", EditorStyles.miniButton, GUILayout.Width(20)))
                    toRemove = rec;
                EditorGUI.EndDisabledGroup();
                EditorGUILayout.EndHorizontal();
            }

            if (toRemove != null)
            {
                if (ReferenceEquals(toRemove, m_SelectedRecorder))
                    SelectRecorder(null);
                m_ControllerSettings.RemoveRecorder(toRemove);
                m_ControllerSettings.Save();
            }

            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        private void DrawInspectorPane()
        {
            EditorGUILayout.BeginVertical();
            m_InspectorScrollPos = EditorGUILayout.BeginScrollView(m_InspectorScrollPos);
            if (m_SelectedRecorder != null)
            {
                if (m_SelectedRecorderEditor == null || m_SelectedRecorderEditor.target != m_SelectedRecorder)
                {
                    DestroySelectedEditor();
                    m_SelectedRecorderEditor = Editor.CreateEditor(m_SelectedRecorder);
                }

                EditorGUI.BeginDisabledGroup(IsRecording());
                if (m_SelectedRecorderEditor != null)
                    m_SelectedRecorderEditor.OnInspectorGUI();
                EditorGUI.EndDisabledGroup();
            }
            else
            {
                EditorGUILayout.HelpBox("Select or add a Recorder from the list to configure settings.", MessageType.Info);
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        private void ShowAddRecorderMenu()
        {
            var menu = new GenericMenu();
            foreach (var info in RecordersInventory.BuiltInRecorderInfos)
            {
                var capturedType = info.settingsType;
                menu.AddItem(new GUIContent(info.displayName), false, () =>
                {
                    var created = RecordersInventory.CreateDefaultRecorderSettings(capturedType);
                    if (created != null)
                    {
                        m_ControllerSettings.AddRecorderSettings(created);
                        m_ControllerSettings.Save();
                        SelectRecorder(created);
                        Repaint();
                    }
                });
            }
            menu.ShowAsContext();
        }

        private void SelectRecorder(RecorderSettings rec)
        {
            if (ReferenceEquals(m_SelectedRecorder, rec))
                return;
            m_SelectedRecorder = rec;
            DestroySelectedEditor();
        }

        private void DestroySelectedEditor()
        {
            if (m_SelectedRecorderEditor != null)
            {
                DestroyImmediate(m_SelectedRecorderEditor);
                m_SelectedRecorderEditor = null;
            }
        }

        private void EnsureSettings()
        {
            if (m_ControllerSettings == null)
                m_ControllerSettings = RecorderControllerSettings.GetGlobalSettings();
        }

        private void EnsureController()
        {
            EnsureSettings();
            if (m_Controller == null || !ReferenceEquals(m_Controller.Settings, m_ControllerSettings))
                m_Controller = new RecorderController(m_ControllerSettings);
        }
    }
}
