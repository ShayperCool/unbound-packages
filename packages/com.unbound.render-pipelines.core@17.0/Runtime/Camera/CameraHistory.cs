// Clean-room CameraHistoryItem implementation backed by BufferedRTHandleSystem.
using System;
using UnityEngine;

namespace UnityEngine.Rendering
{
    public abstract partial class CameraHistoryItem : ContextItem
    {
        private BufferedRTHandleSystem m_Owner;
        private uint m_TypeId = uint.MaxValue;

        protected BufferedRTHandleSystem storage => m_Owner;

        public virtual void OnCreate(BufferedRTHandleSystem owner, uint typeId)
        {
            m_Owner = owner;
            m_TypeId = typeId;
        }

        protected int MakeId(uint index)
        {
            return (int)((m_TypeId & 0xFFFFu) << 16 | (index & 0xFFFFu));
        }

        protected RTHandle AllocHistoryFrameRT(int id, int count, ref RenderTextureDescriptor desc, string name = "")
        {
            if (m_Owner == null || count <= 0)
                return null;
            m_Owner.AllocBuffer(id, count, ref desc, name: name);
            return m_Owner.GetFrameRT(id, 0);
        }

        protected void ReleaseHistoryFrameRT(int id)
        {
            m_Owner?.ReleaseBuffer(id);
        }

        protected RTHandle GetCurrentFrameRT(int id)
        {
            return m_Owner?.GetFrameRT(id, 0);
        }

        protected RTHandle GetPreviousFrameRT(int id)
        {
            return m_Owner?.GetFrameRT(id, 1);
        }
    }
}
