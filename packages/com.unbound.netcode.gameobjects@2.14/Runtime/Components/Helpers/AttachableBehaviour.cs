using System;
using System.Collections.Generic;
using UnityEngine;

namespace Unity.Netcode.Components
{
    public class AttachableBehaviour : NetworkBehaviour
    {
        public enum AttachState
        {
            Detached = 0,
            Attaching = 1,
            Attached = 2,
            Detaching = 3,
        }

        [Flags]
        public enum AutoDetachTypes
        {
            None = 0,
            OnOwnershipChange = 1,
            OnDespawn = 2,
            OnAttachNodeDestroy = 3,
        }

        [Serializable]
        internal class ComponentControllerEntry
        {
            internal enum TriggerTypes
            {
                OnAttach = 0,
                OnDetach = 1,
                Both = 2,
            }

            public string name;
            public TriggerTypes AutoTrigger;
            public bool EnableOnAttach;
            public ComponentController ComponentController;
            public bool HasInitialized;
        }

        [SerializeField] public AutoDetachTypes AutoDetach = AutoDetachTypes.None;
        [SerializeField] internal List<ComponentControllerEntry> ComponentControllers = new List<ComponentControllerEntry>();

        protected AttachState m_AttachState { get; private set; } = AttachState.Detached;
        protected AttachableNode m_AttachableNode { get; private set; }
        protected GameObject m_DefaultParent { get; private set; }

        public event Action<AttachState, AttachableNode> AttachStateChange;

        public AttachableBehaviour() { }

        protected virtual void Awake()
        {
            m_DefaultParent = transform.parent != null ? transform.parent.gameObject : null;
            OnAwake();
        }

        protected virtual void OnAwake() { }
        protected virtual void OnValidate() { }
        protected virtual bool OnHasAuthority() => HasAuthority;

        public void Attach(AttachableNode attachableNode)
        {
            if (attachableNode == null || m_AttachableNode == attachableNode) return;
            if (m_AttachableNode != null) Detach();

            m_AttachState = AttachState.Attaching;
            m_AttachableNode = attachableNode;
            OnAttachStateChanged(m_AttachState, attachableNode);
            AttachStateChange?.Invoke(m_AttachState, attachableNode);

            if (IsSpawned && NetworkObject != null && attachableNode.NetworkObject != null && attachableNode.NetworkObject.IsSpawned)
            {
                NetworkObject.TrySetParent(attachableNode.NetworkObject, true);
            }
            attachableNode.RegisterAttachment(this);

            m_AttachState = AttachState.Attached;
            OnAttachStateChanged(m_AttachState, attachableNode);
            AttachStateChange?.Invoke(m_AttachState, attachableNode);
        }

        public void Detach()
        {
            if (m_AttachableNode == null && m_AttachState == AttachState.Detached) return;
            var prevNode = m_AttachableNode;

            m_AttachState = AttachState.Detaching;
            OnAttachStateChanged(m_AttachState, prevNode);
            AttachStateChange?.Invoke(m_AttachState, prevNode);

            prevNode?.UnregisterAttachment(this);
            if (IsSpawned && NetworkObject != null)
            {
                NetworkObject.TryRemoveParent(true);
            }

            m_AttachableNode = null;
            m_AttachState = AttachState.Detached;
            OnAttachStateChanged(m_AttachState, prevNode);
            AttachStateChange?.Invoke(m_AttachState, prevNode);
        }

        protected virtual void OnAttachStateChanged(AttachState attachState, AttachableNode attachableNode) { }

        protected override void OnNetworkSessionSynchronized() => base.OnNetworkSessionSynchronized();

        protected override void OnOwnershipChanged(ulong previous, ulong current)
        {
            base.OnOwnershipChanged(previous, current);
            if ((AutoDetach & AutoDetachTypes.OnOwnershipChange) != 0)
            {
                Detach();
            }
        }

        public override void OnNetworkPreDespawn()
        {
            if ((AutoDetach & AutoDetachTypes.OnDespawn) != 0)
            {
                Detach();
            }
            base.OnNetworkPreDespawn();
        }

        protected internal override void OnIsDestroying()
        {
            Detach();
            base.OnIsDestroying();
        }

        protected override void OnSynchronize<T>(ref BufferSerializer<T> serializer)
        {
            base.OnSynchronize(ref serializer);
        }
    }
}
