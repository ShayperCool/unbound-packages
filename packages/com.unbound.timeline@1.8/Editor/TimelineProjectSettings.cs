// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Timeline;

[FilePath("ProjectSettings/TimelineSettings.asset", FilePathAttribute.Location.ProjectFolder)]
public class TimelineProjectSettings : ScriptableSingleton<TimelineProjectSettings>
{
    [HideInInspector]
    [Obsolete("assetDefaultFramerate has been deprecated. Use defaultFrameRate instead.")]
    public float assetDefaultFramerate = 60f;

    [SerializeField, FormerlySerializedAs("assetDefaultFramerate")]
    private double m_DefaultFrameRate = 60.0;

    public double defaultFrameRate
    {
        get => m_DefaultFrameRate > 0.0 ? m_DefaultFrameRate : 60.0;
        set => m_DefaultFrameRate = double.IsNaN(value) || value <= 0.0 ? 60.0 : value;
    }

    public void Save()
    {
        Save(true);
    }
}
