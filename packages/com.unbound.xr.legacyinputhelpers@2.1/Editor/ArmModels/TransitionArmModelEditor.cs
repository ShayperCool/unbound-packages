// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using UnityEditor;
using UnityEngine.XR.LegacyInputHelpers;

namespace UnityEditor.XR.LegacyInputHelpers
{
    [CustomEditor(typeof(TransitionArmModel))]
    [CanEditMultipleObjects]
    internal class TransitionArmModelEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
        }
    }
}
