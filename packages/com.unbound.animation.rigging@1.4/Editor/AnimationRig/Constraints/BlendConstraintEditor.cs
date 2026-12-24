using UnityEngine.Animations.Rigging;

namespace UnityEditor.Animations.Rigging
{
    [CustomEditor(typeof(BlendConstraint))]
    [CanEditMultipleObjects]
    internal class BlendConstraintEditor : Editor
    {
        public override void OnInspectorGUI() => DrawDefaultInspector();
    }
}
