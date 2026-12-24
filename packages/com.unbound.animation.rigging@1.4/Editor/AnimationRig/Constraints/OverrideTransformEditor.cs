using UnityEngine.Animations.Rigging;

namespace UnityEditor.Animations.Rigging
{
    [CustomEditor(typeof(OverrideTransform))]
    [CanEditMultipleObjects]
    internal class OverrideTransformEditor : Editor
    {
        public override void OnInspectorGUI() => DrawDefaultInspector();
    }
}
