// Clean-room Unbound Input System implementation.
using System;

namespace UnityEngine.InputSystem
{
    [Serializable]
    public unsafe partial struct InputActionProperty : IEquatable<InputActionProperty>, IEquatable<InputAction>, IEquatable<InputActionReference>
    {
        [SerializeField] internal bool m_UseReference;
        [SerializeField] internal InputAction m_Action;
        [SerializeField] internal InputActionReference m_Reference;

        public InputAction action => m_UseReference ? (m_Reference != null ? m_Reference.action : null) : m_Action;
        public InputActionReference reference => m_UseReference ? m_Reference : null;

        public InputActionProperty(InputAction action)
        {
            m_UseReference = false;
            m_Action = action;
            m_Reference = null;
        }

        public InputActionProperty(InputActionReference reference)
        {
            m_UseReference = true;
            m_Action = null;
            m_Reference = reference;
        }

        public bool Equals(InputActionProperty other)
        {
            return m_UseReference == other.m_UseReference
                && (m_UseReference ? m_Reference == other.m_Reference : ReferenceEquals(m_Action, other.m_Action));
        }

        public bool Equals(InputAction other) => ReferenceEquals(action, other);
        public bool Equals(InputActionReference other) => m_UseReference && m_Reference == other;
        public override bool Equals(object obj)
        {
            if (obj is InputActionProperty prop) return Equals(prop);
            if (obj is InputAction act) return Equals(act);
            if (obj is InputActionReference r) return Equals(r);
            return false;
        }

        public override int GetHashCode() => (action?.GetHashCode() ?? 0) ^ (m_UseReference ? 1 : 0);
        public static bool operator ==(InputActionProperty left, InputActionProperty right) => left.Equals(right);
        public static bool operator !=(InputActionProperty left, InputActionProperty right) => !left.Equals(right);
    }
}
