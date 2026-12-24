// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using UnityEngine;

namespace UnityEditor.Polybrush
{
    [CustomEditor(typeof(BrushSettings))]
    internal class BrushSettingsEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            var settings = target as BrushSettings;
            if (settings == null)
                return;

            EditorGUI.BeginChangeCheck();
            settings.brushRadiusMin = EditorGUILayout.FloatField("Radius Min", Mathf.Max(0.0001f, settings.brushRadiusMin));
            settings.brushRadiusMax = EditorGUILayout.FloatField("Radius Max", Mathf.Max(settings.brushRadiusMin, settings.brushRadiusMax));
            settings.radius = EditorGUILayout.Slider("Radius", settings.radius, settings.brushRadiusMin, settings.brushRadiusMax);
            settings.falloff = EditorGUILayout.Slider("Falloff", settings.falloff, 0f, 1f);
            settings.strength = EditorGUILayout.Slider("Strength", settings.strength, 0f, 1f);
            settings.curve = EditorGUILayout.CurveField("Falloff Curve", settings.curve);
            settings.allowNonNormalizedFalloff = EditorGUILayout.Toggle("Allow Non-Normalized Falloff", settings.allowNonNormalizedFalloff);

            if (EditorGUI.EndChangeCheck())
                EditorUtility.SetDirty(settings);
        }
    }
}
