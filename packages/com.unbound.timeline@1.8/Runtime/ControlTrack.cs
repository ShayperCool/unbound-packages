// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using UnityEngine.Playables;

namespace UnityEngine.Timeline
{
    [ExcludeFromPreset]
    [TimelineHelpURL(typeof(ControlTrack))]
    [TrackClipType(typeof(ControlPlayableAsset), false)]
    public class ControlTrack : TrackAsset
    {
        public override void GatherProperties(PlayableDirector director, IPropertyCollector driver)
        {
            base.GatherProperties(director, driver);
        }
    }
}
