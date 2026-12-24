// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.XR
{
    public unsafe partial struct Bone
    {
        public uint m_ParentBoneIndex;
        public global::UnityEngine.Vector3 m_Position;
        public global::UnityEngine.Quaternion m_Rotation;
        public uint parentBoneIndex { get => default; set { } }
        public global::UnityEngine.Vector3 position { get => default; set { } }
        public global::UnityEngine.Quaternion rotation { get => default; set { } }
    }
}
