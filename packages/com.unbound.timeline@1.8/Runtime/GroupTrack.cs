// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using UnityEngine.Playables;

namespace UnityEngine.Timeline
{
    [Serializable]
    [ExcludeFromPreset]
    [SupportsChildTracks]
    [TimelineHelpURL(typeof(GroupTrack))]
    [TrackClipType(typeof(TrackAsset))]
    public class GroupTrack : TrackAsset
    {
        public override IEnumerable<PlayableBinding> outputs => PlayableBinding.None;

        public override bool CanCreateTrackMixer() => false;
    }
}
