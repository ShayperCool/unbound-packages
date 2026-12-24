using UnityEngine.Animations.Rigging;

namespace UnityEditor.Animations.Rigging
{
    [CustomEditor(typeof(MultiPositionConstraint))]
    [CanEditMultipleObjects]
    internal class MultiPositionConstraintEditor : Editor
    {
        public override void OnInspectorGUI() => DrawDefaultInspector();
    }
}
