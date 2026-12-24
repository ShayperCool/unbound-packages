// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.XR.Haptics
{
    public unsafe partial struct HapticState
    {
        public uint samplesAvailable { get => default; }
        public uint samplesQueued { get => default; }
        public HapticState(uint samplesQueued, uint samplesAvailable) : this() { }
    }
}
