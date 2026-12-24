using UnityEditor;

namespace Unity.Netcode.Editor
{
    [CanEditMultipleObjects]
    [CustomEditor(typeof(Components.NetworkRigidbodyBase), true)]
    public class NetworkRigidbodyBaseEditor : NetcodeEditorBase<NetworkBehaviour>
    {
        public NetworkRigidbodyBaseEditor() { }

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
