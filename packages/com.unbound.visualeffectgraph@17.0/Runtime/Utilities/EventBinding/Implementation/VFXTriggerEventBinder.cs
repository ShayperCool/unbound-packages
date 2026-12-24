#if VFX_HAS_PHYSICS
using System.Collections.Generic;

namespace UnityEngine.VFX.Utility
{
    internal class VFXTriggerEventBinder : VFXEventBinderBase
    {
        public enum Activation
        {
            OnEnter,
            OnExit,
            OnStay
        }

        public List<Collider> colliders = new List<Collider>();
        public Activation activation = Activation.OnEnter;

        private static readonly int s_PositionId = Shader.PropertyToID("position");

        protected override void SetEventAttribute(object[] parameters)
        {
            if (eventAttribute != null && parameters != null && parameters.Length > 0 && parameters[0] is Collider col)
                eventAttribute.SetVector3(s_PositionId, col.transform.position);
        }

        private bool Matches(Collider other) => colliders != null && colliders.Contains(other);

        private void SendTriggerEvent(Collider other)
        {
            if (!EnsureEventAttribute())
                return;
            if (other != null)
                eventAttribute.SetVector3(s_PositionId, other.transform.position);
            DispatchCachedEvent();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (activation == Activation.OnEnter && Matches(other))
                SendTriggerEvent(other);
        }

        private void OnTriggerExit(Collider other)
        {
            if (activation == Activation.OnExit && Matches(other))
                SendTriggerEvent(other);
        }

        private void OnTriggerStay(Collider other)
        {
            if (activation == Activation.OnStay && Matches(other))
                SendTriggerEvent(other);
        }
    }
}
#endif
