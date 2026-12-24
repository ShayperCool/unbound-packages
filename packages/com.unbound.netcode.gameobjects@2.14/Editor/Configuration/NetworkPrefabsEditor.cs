using UnityEditor;

namespace Unity.Netcode.Editor
{
    [CanEditMultipleObjects]
    [CustomEditor(typeof(NetworkPrefabsList), true)]
    public class NetworkPrefabsEditor : UnityEditor.Editor
    {
        public NetworkPrefabsEditor() { }

        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();
        }
    }
}
