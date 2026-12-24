// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using UnityEditor.Media;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEngine;
using UnityEngine.Serialization;

namespace UnityEditor.Recorder
{
    [RecorderSettings(typeof(MovieRecorder), "Movie", "movie_16")]
    public class MovieRecorderSettings : RecorderSettings, IAccumulation, RecorderSettings.IResolutionUser
    {
        [Obsolete("Please use the EncoderSettings API to access the format/codec of each Encoder.")]
        public enum VideoRecorderOutputFormat
        {
            MP4 = 0,
            WebM = 1,
            MOV = 2
        }

        [Obsolete("Please use the EncoderSettings API to access the encoding quality of each Encoder.")]
        public enum VideoEncodingQuality
        {
            Low = 0,
            Medium = 1,
            High = 2
        }

        [SerializeReference]
        private IEncoderSettings encoderSettings = new CoreEncoderSettings();

        [SerializeField]
        private bool captureAlpha;

        [SerializeField]
        private bool captureAudio = true;

        [SerializeField]
        private ImageInputSelector m_ImageInputSelector = new ImageInputSelector();

        [SerializeField]
        private AudioInputSettings m_AudioInputSettings = new AudioInputSettings { PreserveAudio = false };

        [SerializeReference]
        private AccumulationSettings _accumulationSettings = new AccumulationSettings();

#pragma warning disable CS0618
        [SerializeField]
        private VideoRecorderOutputFormat outputFormat = VideoRecorderOutputFormat.MP4;

        [SerializeField, FormerlySerializedAs("videoBitRateMode")]
        private VideoEncodingQuality encodingQuality = VideoEncodingQuality.High;
#pragma warning restore CS0618

        [SerializeField]
        internal int containerFormatSelected = 0;

        [SerializeField]
        internal int encoderSelected = 0;

        [SerializeField]
        internal int encoderPresetSelected = 0;

        [SerializeField]
        internal string encoderPresetSelectedName = string.Empty;

        [SerializeField]
        internal string encoderPresetSelectedOptions = string.Empty;

        [SerializeField]
        internal string encoderPresetSelectedSuffixes = string.Empty;

        [SerializeField]
        internal int encoderColorDefinitionSelected = 0;

        [SerializeField]
        internal string encoderCustomOptions = string.Empty;

        [SerializeField, HideInInspector]
        internal int m_MovieRecorderVersion = 0;

        [NonSerialized]
        private bool m_IsOutputResolutionContradictory;

        public MovieRecorderSettings()
        {
            FileNameGenerator.FileName = "movie_" + DefaultWildcard.Take;
        }

        protected override int LatestVersion => 2;

        protected override int Version
        {
            get => m_MovieRecorderVersion;
            set => m_MovieRecorderVersion = value;
        }

        public IEncoderSettings EncoderSettings
        {
            get => encoderSettings ?? (encoderSettings = new CoreEncoderSettings());
            set => encoderSettings = value;
        }

        public bool CaptureAlpha
        {
            get => captureAlpha;
            set => captureAlpha = value;
        }

        public bool CaptureAudio
        {
            get => captureAudio;
            set => captureAudio = value;
        }

        public ImageInputSettings ImageInputSettings
        {
            get => EnsureImageSelector().ImageInputSettings;
            set => EnsureImageSelector().ImageInputSettings = value;
        }

        public AudioInputSettings AudioInputSettings =>
            m_AudioInputSettings ?? (m_AudioInputSettings = new AudioInputSettings { PreserveAudio = false });

        public AccumulationSettings AccumulationSettings
        {
            get => _accumulationSettings ?? (_accumulationSettings = new AccumulationSettings());
            set => _accumulationSettings = value;
        }

        [Obsolete("Please use the EncoderSettings API to set/get the format/codec of each Encoder.")]
        public VideoRecorderOutputFormat OutputFormat
        {
            get
            {
                if (EncoderSettings is CoreEncoderSettings core)
                    return core.Codec == CoreEncoderSettings.OutputCodec.WEBM ? VideoRecorderOutputFormat.WebM : VideoRecorderOutputFormat.MP4;
                if (EncoderSettings is ProResEncoderSettings)
                    return VideoRecorderOutputFormat.MOV;
                return outputFormat;
            }
            set
            {
                outputFormat = value;
                if (value == VideoRecorderOutputFormat.MOV)
                {
                    if (!(encoderSettings is ProResEncoderSettings))
                        encoderSettings = new ProResEncoderSettings();
                }
                else
                {
                    var core = encoderSettings as CoreEncoderSettings ?? new CoreEncoderSettings();
                    core.Codec = value == VideoRecorderOutputFormat.WebM
                        ? CoreEncoderSettings.OutputCodec.WEBM
                        : CoreEncoderSettings.OutputCodec.MP4;
                    encoderSettings = core;
                }
            }
        }

        [Obsolete("Please use the EncoderSettings API to set/get the bitrate/encoding quality of each Encoder.")]
        public VideoEncodingQuality EncodingQuality
        {
            get
            {
                if (EncoderSettings is CoreEncoderSettings core)
                {
                    switch (core.EncodingQuality)
                    {
                        case CoreEncoderSettings.VideoEncodingQuality.Low: return VideoEncodingQuality.Low;
                        case CoreEncoderSettings.VideoEncodingQuality.Medium: return VideoEncodingQuality.Medium;
                        default: return VideoEncodingQuality.High;
                    }
                }
                return encodingQuality;
            }
            set
            {
                encodingQuality = value;
                if (EncoderSettings is CoreEncoderSettings core)
                {
                    switch (value)
                    {
                        case VideoEncodingQuality.Low: core.EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.Low; break;
                        case VideoEncodingQuality.Medium: core.EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.Medium; break;
                        default: core.EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.High; break;
                    }
                }
            }
        }

        [Obsolete("Please use the EncoderSettings API to set/get the bitrate/encoding quality of each Encoder.")]
        public VideoBitrateMode VideoBitRateMode
        {
            get => (VideoBitrateMode)EncodingQuality;
            set => EncodingQuality = (VideoEncodingQuality)value;
        }

        public AccumulationSettings GetAccumulationSettings()
        {
            return AccumulationSettings;
        }

        public override bool IsAccumulationSupported()
        {
            if (!HdrpHelper.IsHdrpActive())
                return false;
            var input = ImageInputSettings;
            return input is GameViewInputSettings || input is CameraInputSettings;
        }

        public override IEnumerable<RecorderInputSettings> InputsSettings
        {
            get
            {
                var img = ImageInputSettings;
                if (img != null)
                    yield return img;

                if (captureAudio && EncoderSettings != null && EncoderSettings.CanCaptureAudio)
                    yield return AudioInputSettings;
            }
        }

        protected internal override string Extension =>
            EncoderSettings != null ? EncoderSettings.Extension : "mp4";

        int RecorderSettings.IResolutionUser.OutputWidth => ImageInputSettings != null ? ImageInputSettings.OutputWidth : 0;

        int RecorderSettings.IResolutionUser.OutputHeight => ImageInputSettings != null ? ImageInputSettings.OutputHeight : 0;

        Type RecorderSettings.IResolutionUser.ImageInputType => ImageInputSettings?.GetType();

        bool RecorderSettings.IResolutionUser.IsOutputResolutionContradictory
        {
            get => m_IsOutputResolutionContradictory;
            set => m_IsOutputResolutionContradictory = value;
        }

        internal RecordingContext BuildRecordingContext(string outputPath)
        {
            var img = ImageInputSettings;
            int w = img != null ? img.OutputWidth : 0;
            int h = img != null ? img.OutputHeight : 0;
            bool alpha = captureAlpha && img != null && img.SupportsTransparent;
            bool audio = captureAudio && EncoderSettings != null && EncoderSettings.CanCaptureAudio;
            var fpsRational = new MediaRational(Mathf.Max(1, Mathf.RoundToInt(FrameRate * 1000.0f)), 1000);

            return new RecordingContext
            {
                width = w,
                height = h,
                doCaptureAlpha = alpha,
                doCaptureAudio = audio,
                fps = fpsRational,
                frameRateMode = FrameRatePlayback,
                path = outputPath ?? string.Empty
            };
        }

        protected internal override void GetErrors(List<string> errors)
        {
            base.GetErrors(errors);
            if (errors == null)
                return;

            if (EncoderSettings == null)
            {
                errors.Add("MovieRecorderSettings requires an EncoderSettings instance.");
                return;
            }

            var ctx = BuildRecordingContext(string.Empty);
            var warnings = new List<string>();
            EncoderSettings.ValidateRecording(ctx, errors, warnings);
        }

        protected internal override void GetWarnings(List<string> warnings)
        {
            base.GetWarnings(warnings);
            if (warnings == null || EncoderSettings == null)
                return;

            var ctx = BuildRecordingContext(string.Empty);
            var errors = new List<string>();
            EncoderSettings.ValidateRecording(ctx, errors, warnings);
        }

        protected internal override bool HasErrors()
        {
            return base.HasErrors();
        }

        protected override void OnUpgradeFromVersion()
        {
#pragma warning disable CS0618
            if (outputFormat == VideoRecorderOutputFormat.MOV)
            {
                encoderSettings = new ProResEncoderSettings();
            }
            else
            {
                var core = new CoreEncoderSettings
                {
                    Codec = outputFormat == VideoRecorderOutputFormat.WebM
                        ? CoreEncoderSettings.OutputCodec.WEBM
                        : CoreEncoderSettings.OutputCodec.MP4
                };
                switch (encodingQuality)
                {
                    case VideoEncodingQuality.Low:
                        core.EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.Low;
                        break;
                    case VideoEncodingQuality.Medium:
                        core.EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.Medium;
                        break;
                    default:
                        core.EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.High;
                        break;
                }
                encoderSettings = core;
            }
#pragma warning restore CS0618
        }

        private ImageInputSelector EnsureImageSelector()
        {
            if (m_ImageInputSelector == null)
                m_ImageInputSelector = new ImageInputSelector();
            return m_ImageInputSelector;
        }
    }
}
