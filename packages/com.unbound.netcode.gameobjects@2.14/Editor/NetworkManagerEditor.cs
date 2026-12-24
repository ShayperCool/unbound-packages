using UnityEditor;

namespace Unity.Netcode.Editor
{
    [CanEditMultipleObjects]
    [CustomEditor(typeof(NetworkManager), true)]
    public class NetworkManagerEditor : NetcodeEditorBase<NetworkManager>
    {
        public NetworkManagerEditor() { }

        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();
        }
    }
}
