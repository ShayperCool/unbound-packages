// MIT License - Copyright (c) 2026 Unbound Contributors
using UnityEditor;
using UnityEngine;

namespace Cinemachine.Editor
{
    [CustomPropertyDrawer(typeof(CinemachineImpulseChannelPropertyAttribute))]
    internal sealed class CinemachineImpulseChannelPropertyDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect rect, SerializedProperty property, GUIContent label)
        {
            var channels = CinemachineImpulseChannels.InstanceIfExists;
            string[] names = (channels != null && channels.ImpulseChannels != null && channels.ImpulseChannels.Length > 0)
                ? channels.ImpulseChannels
                : new string[] { "Default" };
            property.intValue = EditorGUI.MaskField(rect, label, property.intValue, names);
        }
    }
}
