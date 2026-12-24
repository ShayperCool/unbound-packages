// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using UnityEngine;

namespace UnityEditor.Recorder.Encoder
{
    [DisplayName("GIF Encoder")]
    [Serializable]
    [EncoderSettings(typeof(GifEncoder))]
    public sealed class GifEncoderSettings : IEquatable<GifEncoderSettings>, IEncoderSettings
    {
        [SerializeField]
        private bool loop = true;

        [SerializeField]
        private uint quality = 90;

        public GifEncoderSettings()
        {
        }

        public bool Loop
        {
            get => loop;
            set => loop = value;
        }

        public uint Quality
        {
            get => quality;
            set
            {
                if (value < 1 || value > 100)
                    throw new ArgumentOutOfRangeException(nameof(value), value, "GIF quality must be in the range [1, 100].");
                quality = value;
            }
        }

        bool IEncoderSettings.CanCaptureAlpha => true;

        bool IEncoderSettings.CanCaptureAudio => false;

        string IEncoderSettings.Extension => "gif";

        TextureFormat IEncoderSettings.GetTextureFormat(bool inputContainsAlpha)
        {
            return inputContainsAlpha ? TextureFormat.RGBA32 : TextureFormat.RGB24;
        }

        public bool SupportsCurrentPlatform()
        {
            return true;
        }

        void IEncoderSettings.ValidateRecording(RecordingContext ctx, List<string> errors, List<string> warnings)
        {
            if (errors == null)
                return;

            if (ctx.doCaptureAudio)
                errors.Add("GIF encoder does not support audio capture.");

            if (ctx.width <= 0 || ctx.height <= 0)
                errors.Add("GIF output width and height must be positive.");

            if (ctx.width > ushort.MaxValue || ctx.height > ushort.MaxValue)
                errors.Add("GIF output dimensions cannot exceed 65535.");
        }

        bool IEquatable<GifEncoderSettings>.Equals(GifEncoderSettings other)
        {
            if (ReferenceEquals(other, null))
                return false;
            if (ReferenceEquals(this, other))
                return true;

            return loop == other.loop && quality == other.quality;
        }

        public override bool Equals(object obj)
        {
            return obj is GifEncoderSettings other && ((IEquatable<GifEncoderSettings>)this).Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (loop.GetHashCode() * 397) ^ quality.GetHashCode();
            }
        }
    }
}
