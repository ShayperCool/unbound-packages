// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using UnityEngine.Timeline;

namespace UnityEditor.Recorder.Timeline
{
    [Serializable]
    [TrackClipType(typeof(RecorderClip))]
    [TrackColor(0.0f, 0.53f, 0.08f)]
    public class RecorderTrack : TrackAsset
    {
        public RecorderTrack()
        {
        }
    }
}
