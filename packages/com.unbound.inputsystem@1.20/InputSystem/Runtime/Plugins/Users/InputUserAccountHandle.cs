// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.Users
{
    public unsafe partial struct InputUserAccountHandle : global::System.IEquatable<global::UnityEngine.InputSystem.Users.InputUserAccountHandle>
    {
        private string m_ApiName;
        private ulong m_Handle;

        public string apiName => m_ApiName;
        public ulong handle => m_Handle;

        public InputUserAccountHandle(string apiName, ulong handle)
        {
            if (string.IsNullOrEmpty(apiName))
                throw new global::System.ArgumentNullException(nameof(apiName));
            m_ApiName = apiName;
            m_Handle = handle;
        }

        public override bool Equals(object obj) => obj is InputUserAccountHandle other && Equals(other);

        public bool Equals(global::UnityEngine.InputSystem.Users.InputUserAccountHandle other)
        {
            return m_Handle == other.m_Handle && string.Equals(m_ApiName, other.m_ApiName, global::System.StringComparison.OrdinalIgnoreCase);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int h = m_ApiName != null ? global::System.StringComparer.OrdinalIgnoreCase.GetHashCode(m_ApiName) : 0;
                return (h * 397) ^ m_Handle.GetHashCode();
            }
        }

        public override string ToString() => $"{m_ApiName} ({m_Handle})";

        public static bool operator ==(global::UnityEngine.InputSystem.Users.InputUserAccountHandle left, global::UnityEngine.InputSystem.Users.InputUserAccountHandle right) => left.Equals(right);
        public static bool operator !=(global::UnityEngine.InputSystem.Users.InputUserAccountHandle left, global::UnityEngine.InputSystem.Users.InputUserAccountHandle right) => !left.Equals(right);
    }
}
