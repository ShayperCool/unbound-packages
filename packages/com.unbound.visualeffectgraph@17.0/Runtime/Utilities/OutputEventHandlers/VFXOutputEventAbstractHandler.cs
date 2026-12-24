using System;

namespace UnityEngine.VFX.Utility
{
    [ExecuteAlways]
    [RequireComponent(typeof(VisualEffect))]
    public abstract class VFXOutputEventAbstractHandler : MonoBehaviour
    {
        public abstract bool canExecuteInEditor { get; }

        public bool executeInEditor = false;

        public ExposedProperty outputEvent = "On Received Event";

        protected VisualEffect m_VisualEffect { get; private set; }

        private Action<VFXOutputEventArgs> m_CachedHandler;

        protected virtual void OnEnable()
        {
            m_VisualEffect = GetComponent<VisualEffect>();
            if (m_VisualEffect != null)
            {
                if (m_CachedHandler == null)
                    m_CachedHandler = OnOutputEventRecieved;
                m_VisualEffect.outputEventReceived += m_CachedHandler;
            }
        }

        protected virtual void OnDisable()
        {
            if (m_VisualEffect != null && m_CachedHandler != null)
                m_VisualEffect.outputEventReceived -= m_CachedHandler;
        }

        private void OnOutputEventRecieved(VFXOutputEventArgs args)
        {
            if (!Application.isPlaying && !(executeInEditor && canExecuteInEditor))
                return;

            if (outputEvent != null && args.nameId == (int)outputEvent)
                OnVFXOutputEvent(args.eventAttribute);
        }

        public abstract void OnVFXOutputEvent(VFXEventAttribute eventAttribute);
    }
}
