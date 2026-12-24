#if VFX_HAS_PHYSICS
namespace UnityEngine.VFX.Utility
{
    internal class VFXRigidBodyCollisionEventBinder : VFXEventBinderBase
    {
        private static readonly int s_PositionId = Shader.PropertyToID("position");
        private static readonly int s_VelocityId = Shader.PropertyToID("velocity");

        protected override void SetEventAttribute(object[] parameters)
        {
            if (eventAttribute == null || parameters == null || parameters.Length == 0)
                return;
            if (parameters[0] is Collision collision && collision.contactCount > 0)
            {
                var contact = collision.GetContact(0);
                eventAttribute.SetVector3(s_PositionId, contact.point);
                eventAttribute.SetVector3(s_VelocityId, collision.relativeVelocity);
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!EnsureEventAttribute())
                return;
            if (collision != null && collision.contactCount > 0)
            {
                var contact = collision.GetContact(0);
                eventAttribute.SetVector3(s_PositionId, contact.point);
                eventAttribute.SetVector3(s_VelocityId, collision.relativeVelocity);
            }
            DispatchCachedEvent();
        }
    }
}
#endif
