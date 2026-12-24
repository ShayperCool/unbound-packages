// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using UnityEditor.Recorder.FrameCapturer;

namespace UnityEditor.Recorder
{
    [Obsolete("The GIFRecorder is deprecated")]
    [RecorderSettings(typeof(GIFRecorder), "GIF Animation", "imagesequence_16")]
    public class GIFRecorderSettings : BaseFCRecorderSettings
    {
        [Obsolete("The GIFRecorder is deprecated")]
        public GIFRecorderSettings()
        {
            FileNameGenerator.FileName = "animation_" + DefaultWildcard.Take;
        }

        protected internal override string Extension => "gif";
    }
}
