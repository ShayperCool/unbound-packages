using UnityEngine.Animations.Rigging;

namespace UnityEditor.Animations.Rigging
{
    [CustomEditor(typeof(TwistCorrection))]
    [CanEditMultipleObjects]
    internal class TwistCorrectionEditor : Editor
    {
        public override void OnInspectorGUI() => DrawDefaultInspector();
    }
}
