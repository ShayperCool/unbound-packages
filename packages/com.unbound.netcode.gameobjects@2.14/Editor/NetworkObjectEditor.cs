using UnityEditor;

namespace Unity.Netcode.Editor
{
    [CanEditMultipleObjects]
    [CustomEditor(typeof(NetworkObject), true)]
    public class NetworkObjectEditor : UnityEditor.Editor
    {
        public NetworkObjectEditor() { }

        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();
        }
    }
}
