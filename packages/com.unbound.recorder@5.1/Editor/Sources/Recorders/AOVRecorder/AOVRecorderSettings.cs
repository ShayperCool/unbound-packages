// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using UnityEditor.Recorder.Input;
using UnityEngine;

namespace UnityEditor.Recorder
{
    public enum AOVType
    {
        Beauty = 0,
        Albedo = 1,
        Normal = 2,
        Smoothness = 3,
        AmbientOcclusion = 4,
        Metal = 5,
        Specular = 6,
        Alpha = 7,
        DirectDiffuse = 8,
        DirectSpecular = 9,
        IndirectDiffuse = 10,
        Reflection = 11,
        Refraction = 12,
        Emissive = 13,
        MotionVectors = 14,
        Depth = 15
    }

    [RecorderSettings(typeof(AOVRecorder), "AOV Image Sequence", "aovimagesequence_16")]
    public class AOVRecorderSettings : RecorderSettings, RecorderSettings.IResolutionUser
    {
        [SerializeField]
        internal ImageRecorderSettings.ImageRecorderOutputFormat m_OutputFormat = ImageRecorderSettings.ImageRecorderOutputFormat.EXR;

        [SerializeField]
        private AOVType m_AOVSelection = AOVType.Beauty;

        [SerializeField]
        private List<AOVType> m_AOVMultiSelection = new List<AOVType> { AOVType.Beauty };

        [SerializeField]
        private CompressionUtility.EXRCompressionType m_EXRCompression = CompressionUtility.EXRCompressionType.Zip;

        [SerializeField]
        private int m_EXRCompressionLevel = 45;

        [SerializeField]
        private bool m_IsMultiPartEXR = true;

        [SerializeField]
        internal AOVImageInputSelector m_AOVImageInputSelector = new AOVImageInputSelector();

        [SerializeField]
        internal ImageRecorderSettings.ColorSpaceType m_ColorSpace = ImageRecorderSettings.ColorSpaceType.Unclamped_linear_sRGB;

        [SerializeField, HideInInspector]
        internal int m_AovVersion = 0;

        [NonSerialized]
        private bool m_IsOutputResolutionContradictory;

        [NonSerialized]
        internal string ActiveAovWildcardValue;

        public AOVRecorderSettings()
        {
            FileNameGenerator.FileName = "image_" + DefaultWildcard.GeneratePattern("AOV") + "_" + DefaultWildcard.Frame;
            RegisterWildcards();
        }

        protected override int LatestVersion => 1;

        protected override int Version
        {
            get => m_AovVersion;
            set => m_AovVersion = value;
        }

        [Obsolete("Use Get/SetAOVSelection to choose the AOVs")]
        public AOVType AOVSelection
        {
            get => (m_AOVMultiSelection != null && m_AOVMultiSelection.Count > 0) ? m_AOVMultiSelection[0] : m_AOVSelection;
            set
            {
                m_AOVSelection = value;
                SetAOVSelection(value);
            }
        }

        public ImageRecorderSettings.ImageRecorderOutputFormat OutputFormat
        {
            get => m_OutputFormat;
            set => m_OutputFormat = value;
        }

        public CompressionUtility.EXRCompressionType EXRCompression
        {
            get => m_EXRCompression;
            set => m_EXRCompression = value;
        }

        public int EXRCompressionLevel
        {
            get => m_EXRCompressionLevel;
            set => m_EXRCompressionLevel = value;
        }

        public bool IsMultiPartEXR
        {
            get => m_OutputFormat == ImageRecorderSettings.ImageRecorderOutputFormat.EXR && m_IsMultiPartEXR;
            set => m_IsMultiPartEXR = value;
        }

        public ImageRecorderSettings.ColorSpaceType OutputColorSpace
        {
            get => m_OutputFormat == ImageRecorderSettings.ImageRecorderOutputFormat.EXR
                ? m_ColorSpace
                : ImageRecorderSettings.ColorSpaceType.sRGB_sRGB;
            set => m_ColorSpace = value;
        }

        public bool CaptureHDR =>
            m_OutputFormat == ImageRecorderSettings.ImageRecorderOutputFormat.EXR &&
            m_ColorSpace == ImageRecorderSettings.ColorSpaceType.Unclamped_linear_sRGB &&
            HdrpHelper.IsHdrpActive();

        public ImageInputSettings imageInputSettings
        {
            get => EnsureSelector().ImageInputSettings;
            set => EnsureSelector().ImageInputSettings = value;
        }

        public override IEnumerable<RecorderInputSettings> InputsSettings
        {
            get
            {
                var input = imageInputSettings;
                if (input != null)
                    yield return input;
            }
        }

        protected internal override string Extension
        {
            get
            {
                switch (m_OutputFormat)
                {
                    case ImageRecorderSettings.ImageRecorderOutputFormat.PNG: return "png";
                    case ImageRecorderSettings.ImageRecorderOutputFormat.JPEG: return "jpg";
                    case ImageRecorderSettings.ImageRecorderOutputFormat.EXR:
                    default: return "exr";
                }
            }
        }

        public AOVType[] GetAOVSelection()
        {
            if (m_AOVMultiSelection == null)
                return Array.Empty<AOVType>();
            return m_AOVMultiSelection.ToArray();
        }

        public void SetAOVSelection(params AOVType[] value)
        {
            if (m_AOVMultiSelection == null)
                m_AOVMultiSelection = new List<AOVType>();
            m_AOVMultiSelection.Clear();
            if (value == null)
                return;

            for (int i = 0; i < value.Length; i++)
            {
                if (!m_AOVMultiSelection.Contains(value[i]))
                    m_AOVMultiSelection.Add(value[i]);
            }
            if (m_AOVMultiSelection.Count > 0)
                m_AOVSelection = m_AOVMultiSelection[0];
        }

        int RecorderSettings.IResolutionUser.OutputWidth => imageInputSettings != null ? imageInputSettings.OutputWidth : 0;

        int RecorderSettings.IResolutionUser.OutputHeight => imageInputSettings != null ? imageInputSettings.OutputHeight : 0;

        Type RecorderSettings.IResolutionUser.ImageInputType => imageInputSettings?.GetType();

        bool RecorderSettings.IResolutionUser.IsOutputResolutionContradictory
        {
            get => m_IsOutputResolutionContradictory;
            set => m_IsOutputResolutionContradictory = value;
        }

        protected override void OnUpgradeFromVersion()
        {
            m_AOVMultiSelection = new List<AOVType> { m_AOVSelection };
        }

        protected override void OnAfterDeserialize()
        {
            base.OnAfterDeserialize();
            RegisterWildcards();
        }

        protected internal override void GetErrors(List<string> errors)
        {
            base.GetErrors(errors);
            if (errors == null)
                return;

            if (!HdrpHelper.IsHdrpActive())
                errors.Add("AOV Recorder requires High Definition Render Pipeline (HDRP).");

            if (m_AOVMultiSelection == null || m_AOVMultiSelection.Count == 0)
                errors.Add("At least one AOV must be selected.");

            if (m_OutputFormat == ImageRecorderSettings.ImageRecorderOutputFormat.JPEG)
                errors.Add("JPEG output format is not supported by AOV Recorder; use EXR or PNG.");
        }

        private AOVImageInputSelector EnsureSelector()
        {
            if (m_AOVImageInputSelector == null)
                m_AOVImageInputSelector = new AOVImageInputSelector();
            return m_AOVImageInputSelector;
        }

        private void RegisterWildcards()
        {
            FileNameGenerator.AddWildcard(DefaultWildcard.GeneratePattern("AOV"), ResolveAovWildcard);
        }

        private string ResolveAovWildcard(RecordingSession session)
        {
            if (!string.IsNullOrEmpty(ActiveAovWildcardValue))
                return ActiveAovWildcardValue;

            if (IsMultiPartEXR && m_AOVMultiSelection != null && m_AOVMultiSelection.Count > 1)
                return "multiAOV";

            if (m_AOVMultiSelection != null && m_AOVMultiSelection.Count > 0)
                return m_AOVMultiSelection[0].ToString();

            return m_AOVSelection.ToString();
        }
    }
}
