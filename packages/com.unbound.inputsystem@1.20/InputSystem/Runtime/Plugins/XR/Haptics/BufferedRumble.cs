// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.XR.Haptics
{
    public unsafe partial struct BufferedRumble
    {
        public global::UnityEngine.InputSystem.XR.Haptics.HapticCapabilities capabilities { get => default; }
        public BufferedRumble(global::UnityEngine.InputSystem.InputDevice device) : this() { }
        public void EnqueueRumble(byte[] samples) {  }
    }
}
