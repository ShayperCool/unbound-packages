// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;

namespace UnityEngine.Timeline
{
    [Serializable]
    [TimelineHelpURL(typeof(PlayableTrack))]
    public class PlayableTrack : TrackAsset
    {
        protected override void OnCreateClip(TimelineClip clip)
        {
            if (clip != null && clip.asset != null)
                clip.displayName = clip.asset.GetType().Name;
        }
    }
}
