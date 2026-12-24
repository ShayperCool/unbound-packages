// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;

namespace UnityEngine.Timeline
{
    [Serializable]
    [ExcludeFromPreset]
    [TimelineHelpURL(typeof(SignalTrack))]
    [TrackBindingType(typeof(SignalReceiver))]
    [TrackColor(0.25f, 0.25f, 0.25f)]
    public class SignalTrack : MarkerTrack
    {
    }
}
