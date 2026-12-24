// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.Recorder.Encoder
{
    public enum EncoderCoordinateConvention
    {
        OriginIsTopLeft = 0,
        OriginIsBottomLeft = 1
    }

    public interface IEncoderSettings
    {
        bool CanCaptureAlpha { get; }
        bool CanCaptureAudio { get; }
        EncoderCoordinateConvention CoordinateConvention => EncoderCoordinateConvention.OriginIsTopLeft;
        string Extension { get; }

        TextureFormat GetTextureFormat(bool inputContainsAlpha);

        [Obsolete("RequiresEvenResolution() is no longer used.")]
        bool RequiresEvenResolution() => false;

        bool SupportsCurrentPlatform();

        void ValidateRecording(RecordingContext ctx, List<string> errors, List<string> warnings);
    }
}
