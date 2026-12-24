// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.Recorder
{
    public abstract class RecorderSettings : ScriptableObject, ISerializationCallbackReceiver
    {
        internal interface IResolutionUser
        {
            int OutputWidth { get; }
            int OutputHeight { get; }
            Type ImageInputType { get; }
            bool IsOutputResolutionContradictory { get; set; }
        }

        [SerializeField]
        private bool enabled = true;

        [SerializeField]
        internal int take = 1;

        [SerializeField]
        internal int captureEveryNthFrame = 1;

        [SerializeField]
        internal FileNameGenerator fileNameGenerator;

        [NonSerialized]
        private RecordMode m_RecordMode = RecordMode.Manual;

        [NonSerialized]
        private FrameRatePlayback m_FrameRatePlayback = FrameRatePlayback.Constant;

        [NonSerialized]
        private float m_FrameRate = 30.0f;

        [NonSerialized]
        private int m_StartFrame;

        [NonSerialized]
        private int m_EndFrame;

        [NonSerialized]
        private float m_StartTime;

        [NonSerialized]
        private float m_EndTime;

        [NonSerialized]
        private bool m_CapFrameRate = true;

        protected RecorderSettings()
        {
            fileNameGenerator = new FileNameGenerator(this);
        }

        public bool Enabled
        {
            get => enabled;
            set => enabled = value;
        }

        public int Take
        {
            get => take;
            set => take = value < 0 ? 0 : value;
        }

        public FileNameGenerator FileNameGenerator
        {
            get
            {
                if (fileNameGenerator == null)
                    fileNameGenerator = new FileNameGenerator(this);
                else
                    fileNameGenerator.AttachRecorderSettings(this);
                return fileNameGenerator;
            }
        }

        public string OutputFile
        {
            get => FileNameGenerator.GetUnexpandedPathWithoutExtension();
            set => FileNameGenerator.FromPath(value);
        }

        public RecordMode RecordMode
        {
            get => m_RecordMode;
            set => m_RecordMode = value;
        }

        public FrameRatePlayback FrameRatePlayback
        {
            get => m_FrameRatePlayback;
            set => m_FrameRatePlayback = value;
        }

        public float FrameRate
        {
            get => m_FrameRate;
            set => m_FrameRate = value > 0.0f ? value : 30.0f;
        }

        public int StartFrame
        {
            get => m_StartFrame;
            set => m_StartFrame = value;
        }

        public int EndFrame
        {
            get => m_EndFrame;
            set => m_EndFrame = value;
        }

        public float StartTime
        {
            get => m_StartTime;
            set => m_StartTime = value;
        }

        public float EndTime
        {
            get => m_EndTime;
            set => m_EndTime = value;
        }

        public bool CapFrameRate
        {
            get => m_CapFrameRate;
            set => m_CapFrameRate = value;
        }

        public abstract IEnumerable<RecorderInputSettings> InputsSettings { get; }

        protected internal abstract string Extension { get; }

        public virtual bool IsPlatformSupported => true;

        public virtual bool IsAccumulationSupported() => false;

        protected virtual int LatestVersion => 0;

        protected virtual int Version
        {
            get => 0;
            set { }
        }

        protected virtual void OnUpgradeFromVersion()
        {
        }

        public virtual void OnAfterDuplicate()
        {
        }

        [Obsolete("Please use methods GetErrors() and GetWarnings()")]
        protected internal virtual bool ValidityCheck(List<string> errors)
        {
            int before = errors != null ? errors.Count : 0;
            GetErrors(errors);
            return errors == null || errors.Count == before;
        }

        protected internal virtual void GetErrors(List<string> errors)
        {
            if (errors == null)
                return;

            if (!IsPlatformSupported)
                errors.Add($"Recorder '{name}' is not supported on the current platform.");

            if (captureEveryNthFrame < 1)
                errors.Add("Capture every Nth frame must be at least 1.");

            if (InputsSettings != null)
            {
                foreach (var input in InputsSettings)
                {
                    if (input != null)
                        input.CheckForErrors(errors);
                }
            }
        }

        protected internal virtual void GetWarnings(List<string> warnings)
        {
            if (warnings == null)
                return;

            if (InputsSettings != null)
            {
                foreach (var input in InputsSettings)
                {
                    if (input != null)
                        input.CheckForWarnings(warnings);
                }
            }
        }

        protected internal virtual bool HasErrors()
        {
            var errors = new List<string>();
            GetErrors(errors);
            return errors.Count > 0;
        }

        void ISerializationCallbackReceiver.OnBeforeSerialize()
        {
            OnBeforeSerialize();
        }

        void ISerializationCallbackReceiver.OnAfterDeserialize()
        {
            OnAfterDeserialize();
        }

        protected virtual void OnBeforeSerialize()
        {
            Version = LatestVersion;
        }

        protected virtual void OnAfterDeserialize()
        {
            if (fileNameGenerator == null)
                fileNameGenerator = new FileNameGenerator(this);
            else
                fileNameGenerator.AttachRecorderSettings(this);

            if (Version < LatestVersion)
            {
                OnUpgradeFromVersion();
                Version = LatestVersion;
            }
        }

        internal bool SelfAdjustSettings()
        {
            if (captureEveryNthFrame < 1)
                captureEveryNthFrame = 1;
            return true;
        }
    }
}
