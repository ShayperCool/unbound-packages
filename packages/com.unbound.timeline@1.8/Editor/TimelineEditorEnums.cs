// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;

namespace UnityEditor.Timeline
{
    [Flags]
    public enum MarkerUIStates
    {
        None = 0,
        Selected = 1,
        Collapsed = 2
    }

    public enum PlaybackScrollMode
    {
        None = 0,
        Pan = 1,
        Smooth = 2
    }

    [Flags]
    public enum RefreshReason
    {
        WindowNeedsRedraw = 1,
        SceneNeedsUpdate = 2,
        ContentsModified = 4,
        ContentsAddedOrRemoved = 8
    }

    public enum TimeFormat
    {
        Frames = 0,
        Timecode = 1,
        Seconds = 2
    }

    [Flags]
    public enum TimelineModes
    {
        Active = 1,
        ReadOnly = 2,
        Inactive = 4,
        Disabled = 8,
        AssetEdition = 16,
        Default = 17
    }

    [Flags]
    public enum TrackBindingErrors
    {
        None = 0,
        BoundGameObjectDisabled = 1,
        NoValidComponent = 2,
        BehaviourIsDisabled = 4,
        InvalidBinding = 8,
        PrefabBound = 16,
        All = int.MaxValue
    }
}
