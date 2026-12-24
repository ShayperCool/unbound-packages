// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;

namespace UnityEditor.Recorder.FrameCapturer
{
    [Obsolete("Legacy PNGRecorderSettings is deprecated; use ImageRecorderSettings instead.")]
    [RecorderSettings(typeof(PNGRecorder), "Legacy PNG")]
    internal class PNGRecorderSettings : BaseFCRecorderSettings
    {
        public PNGRecorderSettings()
        {
            FileNameGenerator.FileName = "image_" + DefaultWildcard.Frame;
        }

        protected internal override string Extension => "png";
    }
}
