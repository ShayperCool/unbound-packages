// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.XR
{
    public unsafe partial struct Eyes
    {
        public global::UnityEngine.Vector3 m_FixationPoint;
        public float m_LeftEyeOpenAmount;
        public global::UnityEngine.Vector3 m_LeftEyePosition;
        public global::UnityEngine.Quaternion m_LeftEyeRotation;
        public float m_RightEyeOpenAmount;
        public global::UnityEngine.Vector3 m_RightEyePosition;
        public global::UnityEngine.Quaternion m_RightEyeRotation;
        public global::UnityEngine.Vector3 fixationPoint { get => default; set { } }
        public float leftEyeOpenAmount { get => default; set { } }
        public global::UnityEngine.Vector3 leftEyePosition { get => default; set { } }
        public global::UnityEngine.Quaternion leftEyeRotation { get => default; set { } }
        public float rightEyeOpenAmount { get => default; set { } }
        public global::UnityEngine.Vector3 rightEyePosition { get => default; set { } }
        public global::UnityEngine.Quaternion rightEyeRotation { get => default; set { } }
    }
}
