using UnityEngine;

namespace Unity.Netcode.Components
{
#if COM_UNITY_MODULES_PHYSICS2D
    [AddComponentMenu("Netcode/Network Rigidbody 2D")]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@latest/?subfolder=/manual/components/helper/networkrigidbody.html#networkrigidbody2d")]
    [RequireComponent(typeof(NetworkTransform))]
    [RequireComponent(typeof(Rigidbody2D))]
    public class NetworkRigidbody2D : NetworkRigidbodyBase
    {
        public Rigidbody2D Rigidbody2D => m_InternalRigidbody2D;

        public NetworkRigidbody2D() { }

        protected virtual void Awake()
        {
            Initialize(RigidbodyTypes.Rigidbody2D, GetComponent<NetworkTransform>(), rigidbody2D: GetComponent<Rigidbody2D>());
        }
    }
#endif
}
