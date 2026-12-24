using UnityEngine;
using UnityEngine.Serialization;

namespace Unity.Cinemachine
{
    public partial class CinemachineImpulseSource : MonoBehaviour
    {
        [FormerlySerializedAs("m_ImpulseDefinition")]
        public CinemachineImpulseDefinition ImpulseDefinition = new CinemachineImpulseDefinition();

        [FormerlySerializedAs("m_DefaultVelocity")]
        public Vector3 DefaultVelocity = new Vector3(0f, -1f, 0f);

        public CinemachineImpulseSource() { }

        public void GenerateImpulseAtPositionWithVelocity(Vector3 position, Vector3 velocity)
        {
            if (ImpulseDefinition != null)
                ImpulseDefinition.CreateEvent(position, velocity);
        }

        public void GenerateImpulseAt(Vector3 position, Vector3 velocity)
        {
            GenerateImpulseAtPositionWithVelocity(position, velocity);
        }

        public void GenerateImpulseWithVelocity(Vector3 velocity)
        {
            GenerateImpulseAtPositionWithVelocity(transform.position, velocity);
        }

        public void GenerateImpulseWithForce(float force)
        {
            GenerateImpulseAtPositionWithVelocity(transform.position, DefaultVelocity * force);
        }

        public void GenerateImpulse()
        {
            GenerateImpulseWithVelocity(DefaultVelocity);
        }

        public void GenerateImpulse(Vector3 velocity)
        {
            GenerateImpulseWithVelocity(velocity);
        }

        public void GenerateImpulse(float force)
        {
            GenerateImpulseWithForce(force);
        }
    }
}
