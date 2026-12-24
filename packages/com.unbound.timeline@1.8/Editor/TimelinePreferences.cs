// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using UnityEditor;
using UnityEditor.Timeline;
using UnityEngine;

[FilePath("TimelinePreferences.asset", FilePathAttribute.Location.PreferencesFolder)]
public class TimelinePreferences : ScriptableSingleton<TimelinePreferences>
{
    [SerializeField]
    public TimeFormat timeFormat = TimeFormat.Frames;

    [SerializeField]
    public bool showAudioWaveform = true;

    [SerializeField]
    private bool m_AudioScrubbing = true;

    [SerializeField]
    public bool snapToFrame = true;

    [SerializeField]
    private bool m_PlaybackLockedToFrame = true;

    [SerializeField]
    public bool edgeSnap = true;

    [SerializeField]
    public PlaybackScrollMode playbackScrollMode = PlaybackScrollMode.None;

    [NonSerialized]
    [Obsolete("timeUnitInFrame is deprecated. Use timeFormat instead", false)]
    public bool timeUnitInFrame = true;

    public bool audioScrubbing
    {
        get => m_AudioScrubbing;
        set => m_AudioScrubbing = value;
    }

    public bool playbackLockedToFrame
    {
        get => m_PlaybackLockedToFrame;
        set => m_PlaybackLockedToFrame = value;
    }

    public void Save()
    {
        Save(true);
    }
}
