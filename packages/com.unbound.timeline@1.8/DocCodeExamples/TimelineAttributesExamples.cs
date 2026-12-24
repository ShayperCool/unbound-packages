// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace DocCodeExamples
{
    internal class TimelineAttributesExamples_HideAPI
    {
        [Serializable]
        internal class LightTrack : TrackAsset
        {
        }

        [Serializable]
        internal class MyCustomClip : PlayableAsset
        {
            public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
            {
                return Playable.Create(graph);
            }
        }

        [Serializable]
        internal class MyMarker : Marker
        {
        }
    }
}
