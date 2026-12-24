using UnityEngine;

namespace Unity.Netcode.Components
{
#if COM_UNITY_MODULES_PHYSICS
    [AddComponentMenu("Netcode/Network Rigidbody")]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@latest/?subfolder=/manual/components/helper/networkrigidbody.html")]
    [RequireComponent(typeof(NetworkTransform))]
    [RequireComponent(typeof(Rigidbody))]
    public class NetworkRigidbody : NetworkRigidbodyBase
    {
        public Rigidbody Rigidbody => m_InternalRigidbody;

        public NetworkRigidbody() { }

        protected virtual void Awake()
        {
            Initialize(RigidbodyTypes.Rigidbody, GetComponent<NetworkTransform>(), rigidbody: GetComponent<Rigidbody>());
        }
    }
#endif
}
