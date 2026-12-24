#if CINEMACHINE_PHYSICS
using UnityEngine;
using UnityEngine.Serialization;

namespace Unity.Cinemachine
{
    public partial class CinemachineCollisionImpulseSource : CinemachineImpulseSource
    {
        [FormerlySerializedAs("m_LayerMask")]
        public LayerMask LayerMask = 1;

        [FormerlySerializedAs("m_IgnoreTag")]
        public string IgnoreTag = string.Empty;

        [FormerlySerializedAs("m_UseImpactDirection")]
        public bool UseImpactDirection = false;

        [FormerlySerializedAs("m_ScaleImpactWithMass")]
        public bool ScaleImpactWithMass = false;

        [FormerlySerializedAs("m_ScaleImpactWithSpeed")]
        public bool ScaleImpactWithSpeed = false;

        private Rigidbody m_RigidBody;
#if CINEMACHINE_PHYSICS_2D
        private Rigidbody2D m_RigidBody2D;
#endif

        public CinemachineCollisionImpulseSource() { }

        private void Start()
        {
            m_RigidBody = GetComponent<Rigidbody>();
#if CINEMACHINE_PHYSICS_2D
            m_RigidBody2D = GetComponent<Rigidbody2D>();
#endif
        }

        private float GetMassAndVelocity(Collider other, ref Vector3 vel)
        {
            bool getVel = vel == Vector3.zero;
            float mass = 1f;
            if (ScaleImpactWithMass || ScaleImpactWithSpeed || UseImpactDirection)
            {
                if (m_RigidBody != null)
                {
                    if (ScaleImpactWithMass) mass *= m_RigidBody.mass;
                    if (getVel) vel = -m_RigidBody.linearVelocity;
                }
                var rb = other != null ? other.attachedRigidbody : null;
                if (rb != null)
                {
                    if (ScaleImpactWithMass) mass *= rb.mass;
                    if (getVel) vel += rb.linearVelocity;
                }
            }
            return mass;
        }

        private void GenerateImpactEvent(Collider other, Vector3 vel)
        {
            if (!enabled || other == null)
                return;
            if (((1 << other.gameObject.layer) & LayerMask) == 0)
                return;
            if (!string.IsNullOrEmpty(IgnoreTag) && other.CompareTag(IgnoreTag))
                return;

            float mass = GetMassAndVelocity(other, ref vel);
            float scale = ScaleImpactWithMass ? mass : 1f;
            if (ScaleImpactWithSpeed) scale *= Mathf.Sqrt(vel.magnitude);
            Vector3 dir = UseImpactDirection && !vel.AlmostZero() ? -vel.normalized : DefaultVelocity;
            GenerateImpulseWithVelocity(dir * scale);
        }

        private void OnCollisionEnter(Collision c)
        {
            if (c != null)
                GenerateImpactEvent(c.collider, c.relativeVelocity);
        }

        private void OnTriggerEnter(Collider c)
        {
            GenerateImpactEvent(c, Vector3.zero);
        }

#if CINEMACHINE_PHYSICS_2D
        private void GenerateImpactEvent2D(Collider2D other, Vector3 vel)
        {
            if (!enabled || other == null)
                return;
            if (((1 << other.gameObject.layer) & LayerMask) == 0)
                return;
            if (!string.IsNullOrEmpty(IgnoreTag) && other.CompareTag(IgnoreTag))
                return;

            float scale = 1f;
            if (ScaleImpactWithMass && m_RigidBody2D != null) scale *= m_RigidBody2D.mass;
            if (ScaleImpactWithSpeed) scale *= Mathf.Sqrt(vel.magnitude);
            Vector3 dir = UseImpactDirection && !vel.AlmostZero() ? -vel.normalized : DefaultVelocity;
            GenerateImpulseWithVelocity(dir * scale);
        }

        private void OnCollisionEnter2D(Collision2D c)
        {
            if (c != null)
                GenerateImpactEvent2D(c.collider, c.relativeVelocity);
        }

        private void OnTriggerEnter2D(Collider2D c)
        {
            GenerateImpactEvent2D(c, Vector3.zero);
        }
#endif
    }
}
#endif
