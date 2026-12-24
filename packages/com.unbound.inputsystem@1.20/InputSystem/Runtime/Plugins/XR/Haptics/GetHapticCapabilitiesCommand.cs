// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.XR.Haptics
{
    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Explicit, Size = 28)]
    public unsafe partial struct GetHapticCapabilitiesCommand : global::UnityEngine.InputSystem.LowLevel.IInputDeviceCommandInfo
    {
        [global::System.Runtime.InteropServices.FieldOffset(16)]
        public uint frequencyHz;
        [global::System.Runtime.InteropServices.FieldOffset(20)]
        public uint maxBufferSize;
        [global::System.Runtime.InteropServices.FieldOffset(8)]
        public uint numChannels;
        [global::System.Runtime.InteropServices.FieldOffset(24)]
        public uint optimalBufferSize;
        [global::System.Runtime.InteropServices.FieldOffset(13)]
        public bool supportsBuffer;
        [global::System.Runtime.InteropServices.FieldOffset(12)]
        public bool supportsImpulse;
        public global::UnityEngine.InputSystem.XR.Haptics.HapticCapabilities capabilities { get => default; }
        public global::UnityEngine.InputSystem.Utilities.FourCC typeStatic { get => default; }
        public static global::UnityEngine.InputSystem.XR.Haptics.GetHapticCapabilitiesCommand Create() { return default; }
    }
}
