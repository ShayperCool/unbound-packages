// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.iOS
{
    [global::System.Serializable]
    public unsafe partial class PrivacyDataUsage
    {
        [global::UnityEngine.SerializeField]
        internal bool m_Enabled;
        [global::UnityEngine.SerializeField]
        internal string m_Description;
        public bool enabled { get => default; set { } }
        public string usageDescription { get => default; set { } }
        public PrivacyDataUsage() { }
    }
}
