using System.Collections.Generic;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

public class AttachableNode : NetworkBehaviour
{
    [SerializeField]
    public bool DetachOnDespawn = true;

    protected readonly List<AttachableBehaviour> m_AttachedBehaviours = new List<AttachableBehaviour>();

    public bool HasAttachments => m_AttachedBehaviours.Count > 0;

    public AttachableNode() { }

    internal void RegisterAttachment(AttachableBehaviour behaviour)
    {
        if (behaviour != null && !m_AttachedBehaviours.Contains(behaviour))
        {
            m_AttachedBehaviours.Add(behaviour);
            OnAttached(behaviour);
        }
    }

    internal void UnregisterAttachment(AttachableBehaviour behaviour)
    {
        if (behaviour != null && m_AttachedBehaviours.Remove(behaviour))
        {
            OnDetached(behaviour);
        }
    }

    protected virtual void OnAttached(AttachableBehaviour attachableBehaviour) { }
    protected virtual void OnDetached(AttachableBehaviour attachableBehaviour) { }

    protected override void OnNetworkPreSpawn(ref NetworkManager networkManager)
    {
        base.OnNetworkPreSpawn(ref networkManager);
    }

    public override void OnNetworkPreDespawn()
    {
        if (DetachOnDespawn)
        {
            for (int i = m_AttachedBehaviours.Count - 1; i >= 0; i--)
            {
                m_AttachedBehaviours[i]?.Detach();
            }
            m_AttachedBehaviours.Clear();
        }
        base.OnNetworkPreDespawn();
    }

    protected override void OnOwnershipChanged(ulong previous, ulong current)
    {
        base.OnOwnershipChanged(previous, current);
    }

    protected internal override void OnIsDestroying()
    {
        for (int i = m_AttachedBehaviours.Count - 1; i >= 0; i--)
        {
            m_AttachedBehaviours[i]?.Detach();
        }
        m_AttachedBehaviours.Clear();
        base.OnIsDestroying();
    }
}
