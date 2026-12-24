// Clean-room Unbound UGUI AbstractEventData (MIT License)
namespace UnityEngine.EventSystems
{
    public abstract partial class AbstractEventData
    {
        protected bool m_Used;

        public virtual void Reset()
        {
            m_Used = false;
        }

        public virtual void Use()
        {
            m_Used = true;
        }

        public virtual bool used => m_Used;
    }
}
