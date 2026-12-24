// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using UnityEditor;
using UnityEngine.XR.LegacyInputHelpers;

namespace UnityEditor.XR.LegacyInputHelpers
{
    [CustomEditor(typeof(SwingArmModel))]
    [CanEditMultipleObjects]
    internal class SwingArmModelEditor : ArmModelEditor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
        }
    }
}
