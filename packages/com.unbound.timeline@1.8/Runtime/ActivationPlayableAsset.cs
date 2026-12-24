// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using UnityEngine.Playables;

namespace UnityEngine.Timeline
{
    [Serializable]
    internal class ActivationPlayableAsset : PlayableAsset, ITimelineClipAsset
    {
        public ClipCaps clipCaps => ClipCaps.None;

        public override Playable CreatePlayable(PlayableGraph graph, GameObject go)
        {
            return Playable.Create(graph);
        }
    }
}
