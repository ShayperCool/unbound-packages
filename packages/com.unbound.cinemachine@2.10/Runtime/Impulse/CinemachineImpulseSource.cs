// MIT License - Copyright (c) 2026 Unbound Contributors
using UnityEngine;

namespace Cinemachine
{
    [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
    [SaveDuringPlay]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.cinemachine@2.10/manual/CinemachineImpulseSource.html")]
    public class CinemachineImpulseSource : MonoBehaviour
    {
        public CinemachineImpulseDefinition m_ImpulseDefinition = new CinemachineImpulseDefinition();

        [Header("Default Invocation")]
        [Tooltip("The default direction and force of the Impulse Signal in the absence of any specified overrides. Overrides can be specified by calling the appropriate GenerateImpulse method in the API.")]
        public Vector3 m_DefaultVelocity = new Vector3(0f, -1f, 0f);

        private void OnValidate()
        {
            m_ImpulseDefinition.OnValidate();
        }

        public void GenerateImpulseAtPositionWithVelocity(Vector3 position, Vector3 velocity)
        {
            if (m_ImpulseDefinition != null)
                m_ImpulseDefinition.CreateEvent(position, velocity);
        }

        public void GenerateImpulseWithVelocity(Vector3 velocity)
        {
            GenerateImpulseAtPositionWithVelocity(transform.position, velocity);
        }

        public void GenerateImpulseWithForce(float force)
        {
            GenerateImpulseAtPositionWithVelocity(transform.position, m_DefaultVelocity * force);
        }

        public void GenerateImpulse()
        {
            GenerateImpulseWithVelocity(m_DefaultVelocity);
        }

        public void GenerateImpulseAt(Vector3 position, Vector3 velocity)
        {
            GenerateImpulseAtPositionWithVelocity(position, velocity);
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
