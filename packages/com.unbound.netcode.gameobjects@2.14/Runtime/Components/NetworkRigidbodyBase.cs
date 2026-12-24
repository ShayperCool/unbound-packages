using UnityEngine;

namespace Unity.Netcode.Components
{
    public abstract class NetworkRigidbodyBase : NetworkBehaviour
    {
        public enum RigidbodyTypes
        {
            Rigidbody = 0,
            Rigidbody2D = 1,
        }

        [SerializeField] internal bool NetworkRigidbodyBaseExpanded = true;
        [SerializeField] public bool UseRigidBodyForMotion;
        [SerializeField] public bool AutoUpdateKinematicState = true;
        [SerializeField] public bool AutoSetKinematicOnDespawn = true;

        private RigidbodyTypes m_RigidbodyType;
        private NetworkTransform m_NetworkTransform;
        private bool m_OriginalKinematic;

#if COM_UNITY_MODULES_PHYSICS
        protected internal Rigidbody m_InternalRigidbody { get; private set; }
        private FixedJoint m_FixedJoint;
        public FixedJoint FixedJoint => m_FixedJoint;
#endif

#if COM_UNITY_MODULES_PHYSICS2D
        protected internal Rigidbody2D m_InternalRigidbody2D { get; private set; }
        private FixedJoint2D m_FixedJoint2D;
        public FixedJoint2D FixedJoint2D => m_FixedJoint2D;
#endif

        public RigidbodyTypes RigidbodyType => m_RigidbodyType;

        protected void Initialize(
            RigidbodyTypes rigidbodyType,
            NetworkTransform networkTransform = null
#if COM_UNITY_MODULES_PHYSICS2D
            , Rigidbody2D rigidbody2D = null
#endif
#if COM_UNITY_MODULES_PHYSICS
            , Rigidbody rigidbody = null
#endif
            )
        {
            m_RigidbodyType = rigidbodyType;
            m_NetworkTransform = networkTransform != null ? networkTransform : GetComponent<NetworkTransform>();
#if COM_UNITY_MODULES_PHYSICS
            m_InternalRigidbody = rigidbody;
#endif
#if COM_UNITY_MODULES_PHYSICS2D
            m_InternalRigidbody2D = rigidbody2D;
#endif
        }

        private bool HasAuthorityForPhysics()
        {
            if (m_NetworkTransform != null) return m_NetworkTransform.CanCommitToTransform;
            return HasAuthority;
        }

        private void UpdateKinematicForAuthority()
        {
            if (!AutoUpdateKinematicState) return;
            SetIsKinematic(!HasAuthorityForPhysics());
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            m_OriginalKinematic = IsKinematic();
            UpdateKinematicForAuthority();
        }

        public override void OnNetworkDespawn()
        {
            if (AutoSetKinematicOnDespawn)
            {
                SetIsKinematic(m_OriginalKinematic);
            }
            base.OnNetworkDespawn();
        }

        protected override void OnOwnershipChanged(ulong previous, ulong current)
        {
            base.OnOwnershipChanged(previous, current);
            UpdateKinematicForAuthority();
        }

        public bool IsKinematic()
        {
#if COM_UNITY_MODULES_PHYSICS
            if (m_RigidbodyType == RigidbodyTypes.Rigidbody && m_InternalRigidbody != null)
            {
                return m_InternalRigidbody.isKinematic;
            }
#endif
#if COM_UNITY_MODULES_PHYSICS2D
            if (m_RigidbodyType == RigidbodyTypes.Rigidbody2D && m_InternalRigidbody2D != null)
            {
                return m_InternalRigidbody2D.bodyType == RigidbodyType2D.Kinematic;
            }
#endif
            return false;
        }

        public void SetIsKinematic(bool isKinematic)
        {
#if COM_UNITY_MODULES_PHYSICS
            if (m_RigidbodyType == RigidbodyTypes.Rigidbody && m_InternalRigidbody != null)
            {
                m_InternalRigidbody.isKinematic = isKinematic;
            }
#endif
#if COM_UNITY_MODULES_PHYSICS2D
            if (m_RigidbodyType == RigidbodyTypes.Rigidbody2D && m_InternalRigidbody2D != null)
            {
                m_InternalRigidbody2D.bodyType = isKinematic ? RigidbodyType2D.Kinematic : RigidbodyType2D.Dynamic;
            }
#endif
        }

        public Vector3 GetLinearVelocity()
        {
#if COM_UNITY_MODULES_PHYSICS
            if (m_RigidbodyType == RigidbodyTypes.Rigidbody && m_InternalRigidbody != null)
            {
                return m_InternalRigidbody.linearVelocity;
            }
#endif
#if COM_UNITY_MODULES_PHYSICS2D
            if (m_RigidbodyType == RigidbodyTypes.Rigidbody2D && m_InternalRigidbody2D != null)
            {
#if COM_UNITY_MODULES_PHYSICS2D_LINEAR
                Vector2 v = m_InternalRigidbody2D.linearVelocity;
#else
                Vector2 v = m_InternalRigidbody2D.velocity;
#endif
                return new Vector3(v.x, v.y, 0f);
            }
#endif
            return Vector3.zero;
        }

        public void SetLinearVelocity(Vector3 linearVelocity)
        {
#if COM_UNITY_MODULES_PHYSICS
            if (m_RigidbodyType == RigidbodyTypes.Rigidbody && m_InternalRigidbody != null)
            {
                m_InternalRigidbody.linearVelocity = linearVelocity;
            }
#endif
#if COM_UNITY_MODULES_PHYSICS2D
            if (m_RigidbodyType == RigidbodyTypes.Rigidbody2D && m_InternalRigidbody2D != null)
            {
#if COM_UNITY_MODULES_PHYSICS2D_LINEAR
                m_InternalRigidbody2D.linearVelocity = new Vector2(linearVelocity.x, linearVelocity.y);
#else
                m_InternalRigidbody2D.velocity = new Vector2(linearVelocity.x, linearVelocity.y);
#endif
            }
#endif
        }

        public Vector3 GetAngularVelocity()
        {
#if COM_UNITY_MODULES_PHYSICS
            if (m_RigidbodyType == RigidbodyTypes.Rigidbody && m_InternalRigidbody != null)
            {
                return m_InternalRigidbody.angularVelocity;
            }
#endif
#if COM_UNITY_MODULES_PHYSICS2D
            if (m_RigidbodyType == RigidbodyTypes.Rigidbody2D && m_InternalRigidbody2D != null)
            {
                return new Vector3(0f, 0f, m_InternalRigidbody2D.angularVelocity);
            }
#endif
            return Vector3.zero;
        }

        public void SetAngularVelocity(Vector3 angularVelocity)
        {
#if COM_UNITY_MODULES_PHYSICS
            if (m_RigidbodyType == RigidbodyTypes.Rigidbody && m_InternalRigidbody != null)
            {
                m_InternalRigidbody.angularVelocity = angularVelocity;
            }
#endif
#if COM_UNITY_MODULES_PHYSICS2D
            if (m_RigidbodyType == RigidbodyTypes.Rigidbody2D && m_InternalRigidbody2D != null)
            {
                m_InternalRigidbody2D.angularVelocity = angularVelocity.z;
            }
#endif
        }

        public Vector3 GetPosition()
        {
#if COM_UNITY_MODULES_PHYSICS
            if (m_RigidbodyType == RigidbodyTypes.Rigidbody && m_InternalRigidbody != null)
            {
                return m_InternalRigidbody.position;
            }
#endif
#if COM_UNITY_MODULES_PHYSICS2D
            if (m_RigidbodyType == RigidbodyTypes.Rigidbody2D && m_InternalRigidbody2D != null)
            {
                Vector2 p = m_InternalRigidbody2D.position;
                return new Vector3(p.x, p.y, transform.position.z);
            }
#endif
            return transform.position;
        }

        public void SetPosition(Vector3 position)
        {
#if COM_UNITY_MODULES_PHYSICS
            if (m_RigidbodyType == RigidbodyTypes.Rigidbody && m_InternalRigidbody != null)
            {
                m_InternalRigidbody.position = position;
                return;
            }
#endif
#if COM_UNITY_MODULES_PHYSICS2D
            if (m_RigidbodyType == RigidbodyTypes.Rigidbody2D && m_InternalRigidbody2D != null)
            {
                m_InternalRigidbody2D.position = new Vector2(position.x, position.y);
                return;
            }
#endif
            transform.position = position;
        }

        public Quaternion GetRotation()
        {
#if COM_UNITY_MODULES_PHYSICS
            if (m_RigidbodyType == RigidbodyTypes.Rigidbody && m_InternalRigidbody != null)
            {
                return m_InternalRigidbody.rotation;
            }
#endif
#if COM_UNITY_MODULES_PHYSICS2D
            if (m_RigidbodyType == RigidbodyTypes.Rigidbody2D && m_InternalRigidbody2D != null)
            {
                return Quaternion.Euler(0f, 0f, m_InternalRigidbody2D.rotation);
            }
#endif
            return transform.rotation;
        }

        public void SetRotation(Quaternion rotation)
        {
#if COM_UNITY_MODULES_PHYSICS
            if (m_RigidbodyType == RigidbodyTypes.Rigidbody && m_InternalRigidbody != null)
            {
                m_InternalRigidbody.rotation = rotation;
                return;
            }
#endif
#if COM_UNITY_MODULES_PHYSICS2D
            if (m_RigidbodyType == RigidbodyTypes.Rigidbody2D && m_InternalRigidbody2D != null)
            {
                m_InternalRigidbody2D.rotation = rotation.eulerAngles.z;
                return;
            }
#endif
            transform.rotation = rotation;
        }

        public void MovePosition(Vector3 position)
        {
#if COM_UNITY_MODULES_PHYSICS
            if (m_RigidbodyType == RigidbodyTypes.Rigidbody && m_InternalRigidbody != null)
            {
                m_InternalRigidbody.MovePosition(position);
                return;
            }
#endif
#if COM_UNITY_MODULES_PHYSICS2D
            if (m_RigidbodyType == RigidbodyTypes.Rigidbody2D && m_InternalRigidbody2D != null)
            {
                m_InternalRigidbody2D.MovePosition(new Vector2(position.x, position.y));
                return;
            }
#endif
            transform.position = position;
        }

        public void MoveRotation(Quaternion rotation)
        {
#if COM_UNITY_MODULES_PHYSICS
            if (m_RigidbodyType == RigidbodyTypes.Rigidbody && m_InternalRigidbody != null)
            {
                m_InternalRigidbody.MoveRotation(rotation);
                return;
            }
#endif
#if COM_UNITY_MODULES_PHYSICS2D
            if (m_RigidbodyType == RigidbodyTypes.Rigidbody2D && m_InternalRigidbody2D != null)
            {
                m_InternalRigidbody2D.MoveRotation(rotation.eulerAngles.z);
                return;
            }
#endif
            transform.rotation = rotation;
        }

        public void SleepRigidbody()
        {
#if COM_UNITY_MODULES_PHYSICS
            if (m_RigidbodyType == RigidbodyTypes.Rigidbody && m_InternalRigidbody != null)
            {
                m_InternalRigidbody.Sleep();
            }
#endif
#if COM_UNITY_MODULES_PHYSICS2D
            if (m_RigidbodyType == RigidbodyTypes.Rigidbody2D && m_InternalRigidbody2D != null)
            {
                m_InternalRigidbody2D.Sleep();
            }
#endif
        }

        public void WakeIfSleeping()
        {
#if COM_UNITY_MODULES_PHYSICS
            if (m_RigidbodyType == RigidbodyTypes.Rigidbody && m_InternalRigidbody != null && m_InternalRigidbody.IsSleeping())
            {
                m_InternalRigidbody.WakeUp();
            }
#endif
#if COM_UNITY_MODULES_PHYSICS2D
            if (m_RigidbodyType == RigidbodyTypes.Rigidbody2D && m_InternalRigidbody2D != null && m_InternalRigidbody2D.IsSleeping())
            {
                m_InternalRigidbody2D.WakeUp();
            }
#endif
        }

        public void ApplyCurrentTransform()
        {
            SetPosition(transform.position);
            SetRotation(transform.rotation);
        }

        public void ResetInterpolation()
        {
            m_NetworkTransform?.Teleport(transform.position, transform.rotation, transform.localScale);
        }

        public bool AttachToFixedJoint(
            NetworkRigidbodyBase objectToConnectTo,
            Vector3 positionOfConnection,
            float connectedMassScale = 0f,
            float massScale = 1f,
            bool useGravity = false,
            bool zeroVelocity = true,
            bool teleportObject = true)
        {
            if (objectToConnectTo == null) return false;
            if (teleportObject)
            {
                transform.position = positionOfConnection;
            }
            if (zeroVelocity)
            {
                SetLinearVelocity(Vector3.zero);
                SetAngularVelocity(Vector3.zero);
            }

#if COM_UNITY_MODULES_PHYSICS
            if (m_RigidbodyType == RigidbodyTypes.Rigidbody && m_InternalRigidbody != null && objectToConnectTo.m_InternalRigidbody != null)
            {
                m_FixedJoint = gameObject.AddComponent<FixedJoint>();
                m_FixedJoint.connectedBody = objectToConnectTo.m_InternalRigidbody;
                m_FixedJoint.connectedMassScale = connectedMassScale;
                m_FixedJoint.massScale = massScale;
                m_InternalRigidbody.useGravity = useGravity;
                OnFixedJointCreated();
                return true;
            }
#endif
#if COM_UNITY_MODULES_PHYSICS2D
            if (m_RigidbodyType == RigidbodyTypes.Rigidbody2D && m_InternalRigidbody2D != null && objectToConnectTo.m_InternalRigidbody2D != null)
            {
                m_FixedJoint2D = gameObject.AddComponent<FixedJoint2D>();
                m_FixedJoint2D.connectedBody = objectToConnectTo.m_InternalRigidbody2D;
                OnFixedJoint2DCreated();
                return true;
            }
#endif
            return false;
        }

        public void DetachFromFixedJoint()
        {
#if COM_UNITY_MODULES_PHYSICS
            if (m_FixedJoint != null)
            {
                Destroy(m_FixedJoint);
                m_FixedJoint = null;
            }
#endif
#if COM_UNITY_MODULES_PHYSICS2D
            if (m_FixedJoint2D != null)
            {
                Destroy(m_FixedJoint2D);
                m_FixedJoint2D = null;
            }
#endif
        }

        protected virtual void OnFixedJointCreated() { }
        protected virtual void OnFixedJoint2DCreated() { }
    }
}
