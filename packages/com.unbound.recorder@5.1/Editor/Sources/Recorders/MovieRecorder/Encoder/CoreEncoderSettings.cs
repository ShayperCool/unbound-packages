// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using UnityEngine;

namespace UnityEditor.Recorder.Encoder
{
    [DisplayName("Unity Media Encoder")]
    [Serializable]
    [EncoderSettings(typeof(CoreEncoder))]
    public sealed class CoreEncoderSettings : IEquatable<CoreEncoderSettings>, IEncoderSettings
    {
        public enum OutputCodec
        {
            MP4 = 0,
            WEBM = 1
        }

        public enum VideoEncodingQuality
        {
            Low = 0,
            Medium = 1,
            High = 2,
            Custom = 3
        }

        public enum H264EncodingProfile
        {
            Baseline = 0,
            Main = 1,
            High = 2
        }

        [SerializeField]
        internal float targetBitRate = 8.0f;

        [SerializeField]
        internal uint gopSize = 25;

        [SerializeField]
        internal uint numConsecutiveBFrames = 2;

        [SerializeField]
        internal H264EncodingProfile encodingProfile = H264EncodingProfile.High;

        [SerializeField]
        internal uint keyframeDistance = 25;

        [SerializeField]
        private OutputCodec codec = OutputCodec.MP4;

        [SerializeField]
        private VideoEncodingQuality encodingQuality = VideoEncodingQuality.High;

        public CoreEncoderSettings()
        {
        }

        public OutputCodec Codec
        {
            get => codec;
            set => codec = value;
        }

        public VideoEncodingQuality EncodingQuality
        {
            get => encodingQuality;
            set => encodingQuality = value;
        }

        public H264EncodingProfile EncodingProfile
        {
            get => encodingProfile;
            set => encodingProfile = value;
        }

        public float TargetBitRate
        {
            get => targetBitRate;
            set => targetBitRate = Mathf.Max(0.1f, value);
        }

        public uint GopSize
        {
            get => gopSize;
            set => gopSize = value;
        }

        public uint KeyframeDistance
        {
            get => keyframeDistance;
            set => keyframeDistance = value;
        }

        public uint NumConsecutiveBFrames
        {
            get => numConsecutiveBFrames;
            set => numConsecutiveBFrames = value;
        }

        bool IEncoderSettings.CanCaptureAlpha => codec == OutputCodec.WEBM;

        bool IEncoderSettings.CanCaptureAudio => true;

        EncoderCoordinateConvention IEncoderSettings.CoordinateConvention => EncoderCoordinateConvention.OriginIsBottomLeft;

        string IEncoderSettings.Extension => codec == OutputCodec.WEBM ? "webm" : "mp4";

        TextureFormat IEncoderSettings.GetTextureFormat(bool inputContainsAlpha)
        {
            return (inputContainsAlpha && codec == OutputCodec.WEBM) ? TextureFormat.RGBA32 : TextureFormat.RGB24;
        }

        public bool SupportsCurrentPlatform()
        {
            return true;
        }

        void IEncoderSettings.ValidateRecording(RecordingContext ctx, List<string> errors, List<string> warnings)
        {
            if (errors == null)
                return;

            if (Application.platform == RuntimePlatform.LinuxEditor && codec == OutputCodec.MP4)
                errors.Add("H.264 MP4 encoding via Unity Media Encoder is not supported on Linux. Select WebM (VP8) instead.");

            if (ctx.width <= 0 || ctx.height <= 0)
                errors.Add("Video output width and height must be positive.");

            if (codec == OutputCodec.MP4 && ((ctx.width & 1) != 0 || (ctx.height & 1) != 0))
                errors.Add("H.264 MP4 requires even width and height dimensions.");

            if (ctx.doCaptureAlpha && codec == OutputCodec.MP4)
                errors.Add("H.264 MP4 does not support alpha channel recording.");

            if (ctx.doCaptureAudio &&
                AudioSettings.speakerMode != AudioSpeakerMode.Mono &&
                AudioSettings.speakerMode != AudioSpeakerMode.Stereo)
            {
                errors.Add($"Unity Media Encoder audio recording requires Mono or Stereo speaker mode (current: {AudioSettings.speakerMode}).");
            }
        }

        bool IEquatable<CoreEncoderSettings>.Equals(CoreEncoderSettings other)
        {
            if (ReferenceEquals(other, null))
                return false;
            if (ReferenceEquals(this, other))
                return true;

            return codec == other.codec &&
                   encodingQuality == other.encodingQuality &&
                   encodingProfile == other.encodingProfile &&
                   Mathf.Approximately(targetBitRate, other.targetBitRate) &&
                   gopSize == other.gopSize &&
                   keyframeDistance == other.keyframeDistance &&
                   numConsecutiveBFrames == other.numConsecutiveBFrames;
        }

        public override bool Equals(object obj)
        {
            return obj is CoreEncoderSettings other && ((IEquatable<CoreEncoderSettings>)this).Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;
                hash = hash * 31 + codec.GetHashCode();
                hash = hash * 31 + encodingQuality.GetHashCode();
                hash = hash * 31 + encodingProfile.GetHashCode();
                hash = hash * 31 + targetBitRate.GetHashCode();
                hash = hash * 31 + gopSize.GetHashCode();
                hash = hash * 31 + keyframeDistance.GetHashCode();
                hash = hash * 31 + numConsecutiveBFrames.GetHashCode();
                return hash;
            }
        }
    }
}
