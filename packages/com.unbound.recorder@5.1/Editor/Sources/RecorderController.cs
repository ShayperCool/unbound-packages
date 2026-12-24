// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.Recorder;
using Debug = UnityEngine.Debug;

namespace UnityEditor.Recorder
{
    public class RecorderController
    {
        private readonly RecorderControllerSettings m_Settings;
        private readonly List<RecordingSession> m_Sessions = new List<RecordingSession>();
        private bool m_HookAttached;
        private bool m_Prepared;
        private bool m_SavedCaptureTiming;
        private int m_PreviousCaptureFramerate;
        private float m_PreviousCaptureDeltaTime;
        private Stopwatch m_SessionStopwatch;
        private string m_SessionGuid;

        public RecorderController(RecorderControllerSettings settings)
        {
            m_Settings = settings;
        }

        public RecorderControllerSettings Settings => m_Settings;

        public void PrepareRecording()
        {
            if (!Application.isPlaying)
                throw new Exception("Recording can only be prepared while in Play Mode.");

            if (m_Settings == null)
                throw new NullReferenceException("RecorderControllerSettings cannot be null.");

            if (IsRecording())
                return;

            DisposeSessions();

            var activeRecorders = new List<RecorderSettings>();
            int accumulationCount = 0;
            foreach (var recSettings in m_Settings.RecorderSettings)
            {
                if (recSettings == null || !recSettings.Enabled)
                    continue;

                if (recSettings is IAccumulation acc &&
                    acc.GetAccumulationSettings() != null &&
                    acc.GetAccumulationSettings().CaptureAccumulation &&
                    HdrpHelper.IsHdrpActive())
                {
                    accumulationCount++;
                }

                activeRecorders.Add(recSettings);
            }

            if (accumulationCount > 0 && activeRecorders.Count > 1)
                throw new InvalidOperationException("Accumulation capture cannot be combined with multiple active recorders.");

            var errors = new List<string>();
            for (int i = 0; i < activeRecorders.Count; i++)
            {
                var recSettings = activeRecorders[i];
                m_Settings.ApplyGlobalSettingsTo(recSettings);
                recSettings.SelfAdjustSettings();

                errors.Clear();
                recSettings.GetErrors(errors);
                if (errors.Count > 0)
                {
                    if (RecorderOptions.VerboseMode)
                        Debug.LogWarning($"[Recorder] Skipping recorder '{recSettings.name}' due to validation error(s): {string.Join("; ", errors)}");
                    continue;
                }

                var recorder = RecordersInventory.CreateRecorder(recSettings);
                if (recorder == null)
                {
                    if (RecorderOptions.VerboseMode)
                        Debug.LogWarning($"[Recorder] Could not instantiate recorder for settings type '{recSettings.GetType().FullName}'.");
                    continue;
                }

                var session = new RecordingSession(recorder, recSettings);
                if (session.SessionCreated())
                    m_Sessions.Add(session);
                else
                    session.Dispose();
            }

            m_Prepared = true;
        }

        public bool StartRecording()
        {
            if (!Application.isPlaying)
                throw new Exception("Recording can only be started while in Play Mode.");

            if (IsRecording())
            {
                if (RecorderOptions.VerboseMode)
                    Debug.LogWarning("[Recorder] Recording is already in progress.");
                return false;
            }

            if (!m_Prepared || m_Sessions.Count == 0)
                return false;

            ApplyCaptureFrameRate();

            int startedCount = 0;
            for (int i = 0; i < m_Sessions.Count; i++)
            {
                if (m_Sessions[i].BeginRecording())
                    startedCount++;
            }

            if (startedCount == 0)
            {
                RestoreCaptureFrameRate();
                return false;
            }

            m_SessionGuid = Guid.NewGuid().ToString("N");
            m_SessionStopwatch = Stopwatch.StartNew();
            RecorderAnalytics.SendStartEvent(m_SessionGuid, m_Settings, m_Sessions);

            AttachSceneHook();
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;

            return true;
        }

        public bool IsRecording()
        {
            for (int i = 0; i < m_Sessions.Count; i++)
            {
                var s = m_Sessions[i];
                if (s != null && s.recorder != null && s.recorder.Recording)
                    return true;
            }
            return false;
        }

        public void StopRecording()
        {
            StopRecordingInternal(autoCompleted: false);
        }

        private void StopRecordingInternal(bool autoCompleted)
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;

            int totalFrames = 0;
            bool wasRecording = false;
            for (int i = 0; i < m_Sessions.Count; i++)
            {
                var s = m_Sessions[i];
                if (s == null)
                    continue;

                if (s.recorder != null && s.recorder.Recording)
                {
                    wasRecording = true;
                    s.EndRecording();
                }

                if (s.recorder != null && s.recorder.RecordedFramesCount > totalFrames)
                    totalFrames = s.recorder.RecordedFramesCount;
            }

            DetachSceneHook();
            RestoreCaptureFrameRate();
            DisposeSessions();
            m_Prepared = false;

            if (wasRecording && m_SessionStopwatch != null)
            {
                m_SessionStopwatch.Stop();
                RecorderAnalytics.SendEndEvent(m_SessionGuid, "Completed", (int)m_SessionStopwatch.ElapsedMilliseconds, totalFrames);
                m_SessionStopwatch = null;
            }

            if (autoCompleted && m_Settings != null && m_Settings.ExitPlayMode && EditorApplication.isPlaying)
                EditorApplication.isPlaying = false;
        }

        private void AttachSceneHook()
        {
            if (m_HookAttached)
                return;
            m_HookAttached = true;
            SceneHook.RegisterFrameCallbacks(OnPrepareNewFrame, OnFrameReady);
        }

        private void DetachSceneHook()
        {
            if (!m_HookAttached)
                return;
            m_HookAttached = false;
            SceneHook.UnregisterFrameCallbacks(OnPrepareNewFrame, OnFrameReady);
            SceneHook.CleanupSessionHostIfUnused();
        }

        private void OnPrepareNewFrame()
        {
            for (int i = 0; i < m_Sessions.Count; i++)
            {
                var s = m_Sessions[i];
                if (s != null && s.recorder != null && s.recorder.Recording)
                    s.PrepareNewFrame();
            }
        }

        private void OnFrameReady()
        {
            bool anyActive = false;
            bool allFinished = m_Sessions.Count > 0;

            for (int i = 0; i < m_Sessions.Count; i++)
            {
                var s = m_Sessions[i];
                if (s == null || s.recorder == null || !s.recorder.Recording)
                    continue;

                anyActive = true;
                s.RecordFrame();
                if (!s.HasReachedEndCondition())
                    allFinished = false;
            }

            if (anyActive && allFinished)
                StopRecordingInternal(autoCompleted: true);
        }

        private void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode && IsRecording())
                StopRecordingInternal(autoCompleted: false);
        }

        private void ApplyCaptureFrameRate()
        {
            if (m_Settings == null || m_SavedCaptureTiming)
                return;

            if (m_Settings.FrameRatePlayback == FrameRatePlayback.Constant && m_Settings.CapFrameRate && m_Settings.FrameRate > 0.0f)
            {
                m_PreviousCaptureFramerate = Time.captureFramerate;
                m_PreviousCaptureDeltaTime = Time.captureDeltaTime;
                m_SavedCaptureTiming = true;
                Time.captureDeltaTime = 1.0f / m_Settings.FrameRate;
            }
        }

        private void RestoreCaptureFrameRate()
        {
            if (!m_SavedCaptureTiming)
                return;

            Time.captureDeltaTime = m_PreviousCaptureDeltaTime;
            if (m_PreviousCaptureDeltaTime == 0.0f)
                Time.captureFramerate = m_PreviousCaptureFramerate;
            m_SavedCaptureTiming = false;
        }

        private void DisposeSessions()
        {
            for (int i = 0; i < m_Sessions.Count; i++)
                m_Sessions[i]?.Dispose();
            m_Sessions.Clear();
        }
    }
}
