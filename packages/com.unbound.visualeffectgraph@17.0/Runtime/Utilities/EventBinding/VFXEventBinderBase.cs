namespace UnityEngine.VFX.Utility
{
    internal abstract class VFXEventBinderBase : MonoBehaviour
    {
        [SerializeField]
        protected VisualEffect target;

        public string EventName = "Event";

        protected VFXEventAttribute eventAttribute;
        private int m_CachedEventId;
        private string m_CachedEventName;

        protected virtual void OnEnable()
        {
            UpdateCacheEventAttribute();
        }

        private void OnValidate()
        {
            UpdateCacheEventAttribute();
        }

        protected virtual void OnDestroy()
        {
            DisposeEventAttribute();
        }

        private void DisposeEventAttribute()
        {
            if (eventAttribute != null)
            {
                eventAttribute.Dispose();
                eventAttribute = null;
            }
        }

        protected void UpdateCacheEventAttribute()
        {
            DisposeEventAttribute();
            if (target != null)
                eventAttribute = target.CreateVFXEventAttribute();
        }

        protected abstract void SetEventAttribute(object[] parameters);

        protected bool EnsureEventAttribute()
        {
            if (target == null)
                return false;
            if (eventAttribute == null)
                UpdateCacheEventAttribute();
            return eventAttribute != null;
        }

        protected void DispatchCachedEvent()
        {
            if (target == null)
                return;
            if (!string.Equals(m_CachedEventName, EventName, System.StringComparison.Ordinal))
            {
                m_CachedEventName = EventName;
                m_CachedEventId = string.IsNullOrEmpty(EventName) ? 0 : Shader.PropertyToID(EventName);
            }
            if (m_CachedEventId != 0)
                target.SendEvent(m_CachedEventId, eventAttribute);
        }

        protected void SendEventToVisualEffect(params object[] parameters)
        {
            if (EnsureEventAttribute())
            {
                SetEventAttribute(parameters);
                DispatchCachedEvent();
            }
        }

        protected void SendEventToVisualEffectNoArgs()
        {
            if (EnsureEventAttribute())
                DispatchCachedEvent();
        }
    }
}
