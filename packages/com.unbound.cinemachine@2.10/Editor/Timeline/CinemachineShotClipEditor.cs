// MIT License - Copyright (c) 2026 Unbound Contributors
#if CINEMACHINE_TIMELINE
using UnityEditor.Timeline;
using UnityEngine;
using UnityEngine.Timeline;

[CustomTimelineEditor(typeof(CinemachineShot))]
public class CinemachineShotClipEditor : ClipEditor
{
    public delegate double TimelineGlobalToLocalTimeDelegate(double globalTime);
    public static TimelineGlobalToLocalTimeDelegate TimelineGlobalToLocalTime;

    public override ClipDrawOptions GetClipOptions(TimelineClip clip)
    {
        ClipDrawOptions options = base.GetClipOptions(clip);
        if (clip != null && clip.asset is CinemachineShot shot && !string.IsNullOrEmpty(shot.DisplayName))
            options.tooltip = shot.DisplayName;
        return options;
    }

    public override void DrawBackground(TimelineClip clip, ClipBackgroundRegion region)
    {
        base.DrawBackground(clip, region);
    }

    public override void OnClipChanged(TimelineClip clip)
    {
        if (clip != null && clip.asset is CinemachineShot shot && !string.IsNullOrEmpty(shot.DisplayName))
            clip.displayName = shot.DisplayName;
    }

    public override void OnCreate(TimelineClip clip, TrackAsset track, TimelineClip clonedFrom)
    {
        base.OnCreate(clip, track, clonedFrom);
        if (clip != null && clip.asset is CinemachineShot shot && string.IsNullOrEmpty(shot.DisplayName))
            shot.DisplayName = clip.displayName;
    }
}
#endif
