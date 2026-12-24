// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using UnityEditor.Media;

namespace UnityEditor.Recorder.Encoder
{
    public struct RecordingContext
    {
        public int width;
        public int height;
        public bool doCaptureAudio;
        public bool doCaptureAlpha;
        public MediaRational fps;
        public FrameRatePlayback frameRateMode;
        public string path;
    }
}
