using UnityEngine.Animations.Rigging;

namespace UnityEditor.Animations.Rigging
{
    [CustomEditor(typeof(TwistChainConstraint))]
    [CanEditMultipleObjects]
    internal class TwistChainConstraintEditor : Editor
    {
        public override void OnInspectorGUI() => DrawDefaultInspector();
    }
}
