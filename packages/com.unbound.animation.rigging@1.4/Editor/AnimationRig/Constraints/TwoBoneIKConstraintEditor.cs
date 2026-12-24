using UnityEngine.Animations.Rigging;

namespace UnityEditor.Animations.Rigging
{
    [CustomEditor(typeof(TwoBoneIKConstraint))]
    [CanEditMultipleObjects]
    internal class TwoBoneIKConstraintEditor : Editor
    {
        public override void OnInspectorGUI() => DrawDefaultInspector();
    }
}
