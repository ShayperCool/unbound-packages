using UnityEditor;
using UnityEngine;

namespace Unity.Netcode.Editor
{
    [CanEditMultipleObjects]
    [CustomEditor(typeof(NetworkBehaviour), true)]
    public class NetworkBehaviourEditor : UnityEditor.Editor
    {
        public NetworkBehaviourEditor() { }

        public static Transform GetRootParentTransform(Transform transform)
        {
            if (transform == null) return null;
            Transform cur = transform;
            while (cur.parent != null)
            {
                cur = cur.parent;
            }
            return cur;
        }

        public static void CheckForNetworkObject(GameObject gameObject, bool networkObjectRemoved = false)
        {
            if (gameObject == null) return;
            if (!networkObjectRemoved && gameObject.GetComponentInParent<NetworkObject>() == null)
            {
                gameObject.AddComponent<NetworkObject>();
            }
        }

        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();
        }
    }
}
