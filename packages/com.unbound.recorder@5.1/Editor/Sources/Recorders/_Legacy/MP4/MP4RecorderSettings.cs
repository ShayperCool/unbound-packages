// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;

namespace UnityEditor.Recorder.FrameCapturer
{
    [Obsolete("Legacy MP4RecorderSettings is deprecated; use MovieRecorderSettings instead.")]
    [RecorderSettings(typeof(MP4Recorder), "Legacy MP4")]
    internal class MP4RecorderSettings : BaseFCRecorderSettings
    {
        public MP4RecorderSettings()
        {
            FileNameGenerator.FileName = "movie_" + DefaultWildcard.Take;
        }

        protected internal override string Extension => "mp4";
    }
}
