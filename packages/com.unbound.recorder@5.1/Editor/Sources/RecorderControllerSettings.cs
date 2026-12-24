// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditorInternal;
using UnityEngine;

namespace UnityEditor.Recorder
{
    public class RecorderControllerSettings : ScriptableObject
    {
        private const string k_GlobalSettingsPath = "Library/Recorder/recorder.pref";

        [SerializeField]
        private RecordMode m_RecordMode = RecordMode.Manual;

        [SerializeField]
        private FrameRatePlayback m_FrameRatePlayback = FrameRatePlayback.Constant;

        [SerializeField]
        private FrameRateType m_FrameRateType = FrameRateType.FR_30;

        [SerializeField]
        private float m_CustomFrameRateValue = 30.0f;

        [SerializeField]
        private int m_StartFrame;

        [SerializeField]
        private int m_EndFrame;

        [SerializeField]
        private float m_StartTime;

        [SerializeField]
        private float m_EndTime;

        [SerializeField]
        private bool m_CapFrameRate = true;

        [SerializeField]
        private bool m_ExitPlayMode = true;

        [SerializeField]
        private List<RecorderSettings> m_RecorderSettings = new List<RecorderSettings>();

        [NonSerialized]
        private string m_FilePath;

        public RecorderControllerSettings()
        {
        }

        public FrameRatePlayback FrameRatePlayback
        {
            get => m_FrameRatePlayback;
            set => m_FrameRatePlayback = value;
        }

        public float FrameRate
        {
            get => FrameRateUtility.ToFloat(m_FrameRateType, m_CustomFrameRateValue);
            set
            {
                m_FrameRateType = FrameRateType.FR_CUSTOM;
                m_CustomFrameRateValue = value > 0.0f ? value : 30.0f;
            }
        }

        public bool CapFrameRate
        {
            get => m_CapFrameRate;
            set => m_CapFrameRate = value;
        }

        public bool ExitPlayMode
        {
            get => m_ExitPlayMode;
            set => m_ExitPlayMode = value;
        }

        internal RecordMode RecordMode
        {
            get => m_RecordMode;
            set => m_RecordMode = value;
        }

        internal int StartFrame
        {
            get => m_StartFrame;
            set => m_StartFrame = value;
        }

        internal int EndFrame
        {
            get => m_EndFrame;
            set => m_EndFrame = value;
        }

        internal float StartTime
        {
            get => m_StartTime;
            set => m_StartTime = value;
        }

        internal float EndTime
        {
            get => m_EndTime;
            set => m_EndTime = value;
        }

        internal string FilePath
        {
            get => m_FilePath;
            set => m_FilePath = value;
        }

        public IEnumerable<RecorderSettings> RecorderSettings
        {
            get
            {
                if (m_RecorderSettings == null)
                    yield break;

                for (int i = 0; i < m_RecorderSettings.Count; i++)
                {
                    if (m_RecorderSettings[i] != null)
                        yield return m_RecorderSettings[i];
                }
            }
        }

        public void SetRecordModeToManual()
        {
            m_RecordMode = RecordMode.Manual;
        }

        public void SetRecordModeToSingleFrame(int frameNumber)
        {
            m_RecordMode = RecordMode.SingleFrame;
            m_StartFrame = frameNumber;
            m_EndFrame = frameNumber;
        }

        public void SetRecordModeToFrameInterval(int startFrame, int endFrame)
        {
            m_RecordMode = RecordMode.FrameInterval;
            m_StartFrame = startFrame;
            m_EndFrame = endFrame;
        }

        public void SetRecordModeToTimeInterval(float startTime, float endTime)
        {
            m_RecordMode = RecordMode.TimeInterval;
            m_StartTime = startTime;
            m_EndTime = endTime;
        }

        public void AddRecorderSettings(RecorderSettings recorder)
        {
            if (recorder == null)
                return;

            if (m_RecorderSettings == null)
                m_RecorderSettings = new List<RecorderSettings>();

            if (!m_RecorderSettings.Contains(recorder))
            {
                m_RecorderSettings.Add(recorder);
                ApplyGlobalSettingsTo(recorder);
            }
        }

        public void RemoveRecorder(RecorderSettings recorder)
        {
            if (recorder == null || m_RecorderSettings == null)
                return;

            m_RecorderSettings.Remove(recorder);
        }

        internal void ClearRecorders(bool destroyInstances = false)
        {
            if (m_RecorderSettings == null)
                return;

            if (destroyInstances)
            {
                for (int i = 0; i < m_RecorderSettings.Count; i++)
                {
                    if (m_RecorderSettings[i] != null && !EditorUtility.IsPersistent(m_RecorderSettings[i]))
                        UnityHelpers.Destroy(m_RecorderSettings[i]);
                }
            }
            m_RecorderSettings.Clear();
        }

        internal void ApplyGlobalSettingsTo(RecorderSettings recorder)
        {
            if (recorder == null)
                return;

            recorder.RecordMode = m_RecordMode;
            recorder.FrameRatePlayback = m_FrameRatePlayback;
            recorder.FrameRate = FrameRate;
            recorder.CapFrameRate = m_CapFrameRate;
            recorder.StartFrame = m_StartFrame;
            recorder.EndFrame = m_EndFrame;
            recorder.StartTime = m_StartTime;
            recorder.EndTime = m_EndTime;
        }

        public void Save()
        {
            if (string.IsNullOrEmpty(m_FilePath))
                return;

            string dir = Path.GetDirectoryName(m_FilePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            var objs = new List<UnityEngine.Object>(1 + (m_RecorderSettings != null ? m_RecorderSettings.Count : 0)) { this };
            if (m_RecorderSettings != null)
            {
                for (int i = 0; i < m_RecorderSettings.Count; i++)
                {
                    if (m_RecorderSettings[i] != null)
                        objs.Add(m_RecorderSettings[i]);
                }
            }

            InternalEditorUtility.SaveToSerializedFileAndForget(objs.ToArray(), m_FilePath, true);
        }

        public static RecorderControllerSettings LoadOrCreate(string path)
        {
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                try
                {
                    var loaded = InternalEditorUtility.LoadSerializedFileAndForget(path);
                    if (loaded != null)
                    {
                        for (int i = 0; i < loaded.Length; i++)
                        {
                            if (loaded[i] is RecorderControllerSettings ctrl)
                            {
                                ctrl.m_FilePath = path;
                                return ctrl;
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[Recorder] Failed to load RecorderControllerSettings from '{path}': {ex.Message}");
                }
            }

            var created = CreateInstance<RecorderControllerSettings>();
            created.m_FilePath = path;
            return created;
        }

        public static RecorderControllerSettings GetGlobalSettings()
        {
            return LoadOrCreate(k_GlobalSettingsPath);
        }
    }
}
