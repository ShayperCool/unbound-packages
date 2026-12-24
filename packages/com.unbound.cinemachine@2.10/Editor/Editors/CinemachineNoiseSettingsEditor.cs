// MIT License - Copyright (c) 2026 Unbound Contributors
using UnityEditor;
using UnityEngine;

namespace Cinemachine.Editor
{
    [CustomEditor(typeof(NoiseSettings))]
    [CanEditMultipleObjects]
    internal class NoiseSettingsEditor : BaseEditor<NoiseSettings>
    {
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();
        }
    }
}
