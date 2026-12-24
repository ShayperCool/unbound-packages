using UnityEditor;

namespace Unity.Netcode.Editor
{
    [CanEditMultipleObjects]
    [CustomEditor(typeof(Components.NetworkTransform), true)]
    public class NetworkTransformEditor : NetcodeEditorBase<Components.NetworkTransform>
    {
        public NetworkTransformEditor() { }

        public override void OnEnable()
        {
            base.OnEnable();
        }

        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();
        }
    }
}
