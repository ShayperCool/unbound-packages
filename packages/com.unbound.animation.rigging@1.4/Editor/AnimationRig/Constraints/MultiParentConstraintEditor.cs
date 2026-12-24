using UnityEngine.Animations.Rigging;

namespace UnityEditor.Animations.Rigging
{
    [CustomEditor(typeof(MultiParentConstraint))]
    [CanEditMultipleObjects]
    internal class MultiParentConstraintEditor : Editor
    {
        public override void OnInspectorGUI() => DrawDefaultInspector();
    }
}
