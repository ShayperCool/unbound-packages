// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using UnityEditor.Recorder.Input;
using UnityEngine;

namespace UnityEditor.Recorder
{
    [RecorderSettings(typeof(ImageRecorder), "Image Sequence", "imagesequence_16")]
    public class ImageRecorderSettings : RecorderSettings, IAccumulation, RecorderSettings.IResolutionUser
    {
        public enum ImageRecorderOutputFormat
        {
            PNG = 0,
            JPEG = 1,
            EXR = 2
        }

        [Obsolete("Use CompressionUtility.EXRCompressionType instead. (UnityUpgradable) -> UnityEditor.Recorder.CompressionUtility/EXRCompressionType")]
        public enum EXRCompressionType
        {
            None = 0,
            RLE = 1,
            Zip = 2,
            PIZ = 3
        }

        public enum ColorSpaceType
        {
            sRGB_sRGB = 0,
            Unclamped_linear_sRGB = 1
        }

        [SerializeField]
        private ImageRecorderOutputFormat outputFormat = ImageRecorderOutputFormat.JPEG;

        [SerializeField]
        private bool captureAlpha;

        [SerializeField]
        private int m_JpegQuality = 75;

        [SerializeField]
        private ImageInputSelector m_ImageInputSelector = new ImageInputSelector();

        [SerializeField]
        internal CompressionUtility.EXRCompressionType m_EXRCompression = CompressionUtility.EXRCompressionType.Zip;

        [SerializeField]
        internal ColorSpaceType m_ColorSpace = ColorSpaceType.Unclamped_linear_sRGB;

        [SerializeReference]
        private AccumulationSettings _accumulationSettings = new AccumulationSettings();

        [NonSerialized]
        private bool m_IsOutputResolutionContradictory;

        public ImageRecorderSettings()
        {
            FileNameGenerator.FileName = DefaultWildcard.Recorder + "_" + DefaultWildcard.Take + "_" + DefaultWildcard.Frame;
        }

        public ImageRecorderOutputFormat OutputFormat
        {
            get => outputFormat;
            set => outputFormat = value;
        }

        public bool CaptureAlpha
        {
            get => captureAlpha;
            set => captureAlpha = value;
        }

        public int JpegQuality
        {
            get => m_JpegQuality;
            set => m_JpegQuality = Mathf.Clamp(value, 1, 100);
        }

        public CompressionUtility.EXRCompressionType EXRCompression
        {
            get => m_EXRCompression;
            set => m_EXRCompression = value;
        }

        public ColorSpaceType OutputColorSpace
        {
            get => m_ColorSpace;
            set => m_ColorSpace = value;
        }

        public bool CaptureHDR =>
            outputFormat == ImageRecorderOutputFormat.EXR &&
            m_ColorSpace == ColorSpaceType.Unclamped_linear_sRGB &&
            !(imageInputSettings is GameViewInputSettings) &&
            HdrpHelper.IsHdrpActive();

        public ImageInputSettings imageInputSettings
        {
            get => EnsureSelector().ImageInputSettings;
            set => EnsureSelector().ImageInputSettings = value;
        }

        public AccumulationSettings AccumulationSettings
        {
            get => _accumulationSettings ?? (_accumulationSettings = new AccumulationSettings());
            set => _accumulationSettings = value;
        }

        public AccumulationSettings GetAccumulationSettings()
        {
            return AccumulationSettings;
        }

        public override bool IsAccumulationSupported()
        {
            if (!HdrpHelper.IsHdrpActive())
                return false;
            var input = imageInputSettings;
            return input is GameViewInputSettings || input is CameraInputSettings;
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
                switch (outputFormat)
                {
                    case ImageRecorderOutputFormat.PNG: return "png";
                    case ImageRecorderOutputFormat.JPEG: return "jpg";
                    case ImageRecorderOutputFormat.EXR: return "exr";
                    default: return "png";
                }
            }
        }

        int RecorderSettings.IResolutionUser.OutputWidth => imageInputSettings != null ? imageInputSettings.OutputWidth : 0;

        int RecorderSettings.IResolutionUser.OutputHeight => imageInputSettings != null ? imageInputSettings.OutputHeight : 0;

        Type RecorderSettings.IResolutionUser.ImageInputType => imageInputSettings?.GetType();

        bool RecorderSettings.IResolutionUser.IsOutputResolutionContradictory
        {
            get => m_IsOutputResolutionContradictory;
            set => m_IsOutputResolutionContradictory = value;
        }

        protected internal override void GetErrors(List<string> errors)
        {
            base.GetErrors(errors);
            if (errors == null)
                return;

            if (outputFormat == ImageRecorderOutputFormat.JPEG && (m_JpegQuality < 1 || m_JpegQuality > 100))
                errors.Add("JPEG quality must be between 1 and 100.");
        }

        protected internal override void GetWarnings(List<string> warnings)
        {
            base.GetWarnings(warnings);
            if (warnings == null)
                return;

            if (captureAlpha && outputFormat == ImageRecorderOutputFormat.JPEG)
                warnings.Add("JPEG format does not support alpha channels; alpha will be discarded.");

            if (captureAlpha && imageInputSettings != null && !imageInputSettings.SupportsTransparent)
                warnings.Add($"Input source '{imageInputSettings.GetType().Name}' does not support transparency.");
        }

        protected internal override bool HasErrors()
        {
            return base.HasErrors();
        }

        private ImageInputSelector EnsureSelector()
        {
            if (m_ImageInputSelector == null)
                m_ImageInputSelector = new ImageInputSelector();
            return m_ImageInputSelector;
        }
    }
}
