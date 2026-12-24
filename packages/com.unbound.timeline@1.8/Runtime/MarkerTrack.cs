// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using UnityEngine.Playables;

namespace UnityEngine.Timeline
{
    [Serializable]
    [ExcludeFromPreset]
    [HideInMenu]
    [TimelineHelpURL(typeof(MarkerTrack))]
    [TrackBindingType(typeof(GameObject))]
    public class MarkerTrack : TrackAsset
    {
        public override IEnumerable<PlayableBinding> outputs
        {
            get
            {
                if (timelineAsset != null && timelineAsset.markerTrack == this)
                    yield return ScriptPlayableBinding.Create(name, this, typeof(GameObject));
                else
                {
                    var attr = (TrackBindingTypeAttribute)Attribute.GetCustomAttribute(GetType(), typeof(TrackBindingTypeAttribute));
                    yield return ScriptPlayableBinding.Create(name, this, attr != null ? attr.type : typeof(GameObject));
                }
            }
        }
    }
}
