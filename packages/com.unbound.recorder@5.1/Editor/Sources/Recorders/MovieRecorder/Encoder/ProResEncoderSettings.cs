// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using UnityEngine;

namespace UnityEditor.Recorder.Encoder
{
    [DisplayName("ProRes Encoder")]
    [Serializable]
    [EncoderSettings(typeof(ProResEncoder))]
    public sealed class ProResEncoderSettings : IEquatable<ProResEncoderSettings>, IEncoderSettings
    {
        public enum OutputFormat
        {
            ProRes4444XQ = 0,
            ProRes4444 = 1,
            ProRes422HQ = 2,
            ProRes422 = 3,
            ProRes422LT = 4,
            ProRes422Proxy = 5
        }

        public enum ProResColorDefinition
        {
            HD_Rec709 = 2
        }

        [SerializeField]
        private OutputFormat outputFormat = OutputFormat.ProRes4444XQ;

        public ProResEncoderSettings()
        {
        }

        public OutputFormat Format
        {
            get => outputFormat;
            set => outputFormat = value;
        }

        bool IEncoderSettings.CanCaptureAlpha =>
            outputFormat == OutputFormat.ProRes4444 || outputFormat == OutputFormat.ProRes4444XQ;

        bool IEncoderSettings.CanCaptureAudio => true;

        string IEncoderSettings.Extension => "mov";

        TextureFormat IEncoderSettings.GetTextureFormat(bool inputContainsAlpha)
        {
            bool alphaSupported = ((IEncoderSettings)this).CanCaptureAlpha;
            return (inputContainsAlpha && alphaSupported) ? TextureFormat.RGBAHalf : TextureFormat.RGB24;
        }

        public bool SupportsCurrentPlatform()
        {
            if (Application.platform == RuntimePlatform.LinuxEditor)
                return false;
            if (Application.platform == RuntimePlatform.WindowsEditor &&
                RuntimeInformation.ProcessArchitecture == Architecture.Arm64)
            {
                return false;
            }
            return Application.platform == RuntimePlatform.OSXEditor ||
                   Application.platform == RuntimePlatform.WindowsEditor;
        }

        void IEncoderSettings.ValidateRecording(RecordingContext ctx, List<string> errors, List<string> warnings)
        {
            if (errors == null)
                return;

            if (!SupportsCurrentPlatform())
                errors.Add("Apple ProRes encoding is not supported on this platform.");

            if (ctx.frameRateMode == FrameRatePlayback.Variable)
                errors.Add("Apple ProRes encoder requires Constant frame rate mode.");

            if (ctx.width <= 0 || ctx.height <= 0)
                errors.Add("ProRes output width and height must be positive.");

            if ((ctx.width & 1) != 0 || (ctx.height & 1) != 0)
                errors.Add("Apple ProRes encoder requires even width and height dimensions.");

            if (ctx.doCaptureAlpha && !((IEncoderSettings)this).CanCaptureAlpha)
                errors.Add($"ProRes format '{outputFormat}' does not support alpha capture. Use ProRes4444 or ProRes4444XQ.");

            if (ctx.doCaptureAudio && AudioSettings.speakerMode != AudioSpeakerMode.Stereo)
                errors.Add($"Apple ProRes audio recording requires Stereo speaker mode (current: {AudioSettings.speakerMode}).");
        }

        bool IEquatable<ProResEncoderSettings>.Equals(ProResEncoderSettings other)
        {
            if (ReferenceEquals(other, null))
                return false;
            if (ReferenceEquals(this, other))
                return true;

            return outputFormat == other.outputFormat;
        }

        public override bool Equals(object obj)
        {
            return obj is ProResEncoderSettings other && ((IEquatable<ProResEncoderSettings>)this).Equals(other);
        }

        public override int GetHashCode()
        {
            return outputFormat.GetHashCode();
        }
    }
}
