using UnityEngine.Animations.Rigging;

namespace UnityEditor.Animations.Rigging
{
    [CustomEditor(typeof(DampedTransform))]
    [CanEditMultipleObjects]
    internal class DampedTransformEditor : Editor
    {
        public override void OnInspectorGUI() => DrawDefaultInspector();
    }
}
