// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.XR.Haptics
{
    public unsafe partial struct HapticCapabilities
    {
        public uint frequencyHz { get => default; }
        public uint maxBufferSize { get => default; }
        public uint numChannels { get => default; }
        public uint optimalBufferSize { get => default; }
        public bool supportsBuffer { get => default; }
        public bool supportsImpulse { get => default; }
        public HapticCapabilities(uint numChannels, bool supportsImpulse, bool supportsBuffer, uint frequencyHz, uint maxBufferSize, uint optimalBufferSize) : this() { }
        public HapticCapabilities(uint numChannels, uint frequencyHz, uint maxBufferSize) : this() { }
    }
}
