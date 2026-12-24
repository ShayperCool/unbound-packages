// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;

namespace UnityEditor.Recorder.FrameCapturer
{
    [Obsolete("Legacy EXRRecorderSettings is deprecated; use ImageRecorderSettings instead.")]
    [RecorderSettings(typeof(EXRRecorder), "Legacy EXR")]
    internal class EXRRecorderSettings : BaseFCRecorderSettings
    {
        public EXRRecorderSettings()
        {
            FileNameGenerator.FileName = "image_" + DefaultWildcard.Frame;
        }

        protected internal override string Extension => "exr";
    }
}
