using System.Collections.Generic;
using UnityEngine;

namespace Unity.Netcode.Components
{
#if COM_UNITY_MODULES_PHYSICS
    public struct ContactEventHandlerInfo
    {
        public bool HasContactEventPriority;
        public bool ProvideNonRigidBodyContactEvents;
    }

    public interface IContactEventHandler
    {
        Rigidbody GetRigidbody();
        void ContactEvent(ulong eventId, Vector3 averagedCollisionNormal, Rigidbody collidingBody, Vector3 contactPoint, bool hasCollisionStay = false, Vector3 averagedCollisionStayNormal = default);
    }

    public interface IContactEventHandlerWithInfo : IContactEventHandler
    {
        ContactEventHandlerInfo GetContactEventHandlerInfo();
    }

    [AddComponentMenu("Netcode/Rigidbody Contact Event Manager")]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@latest/?subfolder=/api/Unity.Netcode.Components.RigidbodyContactEventManager.html")]
    public class RigidbodyContactEventManager : MonoBehaviour
    {
        private static RigidbodyContactEventManager s_Instance;
        public static RigidbodyContactEventManager Instance => s_Instance;

        private readonly List<IContactEventHandler> m_Handlers = new List<IContactEventHandler>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_Instance = null;
        }

        public RigidbodyContactEventManager() { }

        private void Awake()
        {
            if (s_Instance == null)
            {
                s_Instance = this;
            }
        }

        private void OnDestroy()
        {
            if (s_Instance == this)
            {
                s_Instance = null;
            }
            m_Handlers.Clear();
        }

        public void RegisterHandler(IContactEventHandler contactEventHandler, bool register = true)
        {
            if (contactEventHandler == null) return;
            if (register)
            {
                if (!m_Handlers.Contains(contactEventHandler))
                {
                    m_Handlers.Add(contactEventHandler);
                }
            }
            else
            {
                m_Handlers.Remove(contactEventHandler);
            }
        }
    }
#endif
}
