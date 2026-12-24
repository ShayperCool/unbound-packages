// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;

namespace UnityEditor.Recorder.FrameCapturer
{
    [Obsolete("Legacy WEBMRecorderSettings is deprecated; use MovieRecorderSettings instead.")]
    [RecorderSettings(typeof(WEBMRecorder), "Legacy WebM")]
    internal class WEBMRecorderSettings : BaseFCRecorderSettings
    {
        public WEBMRecorderSettings()
        {
            FileNameGenerator.FileName = "movie_" + DefaultWildcard.Take;
        }

        protected internal override string Extension => "webm";
    }
}
