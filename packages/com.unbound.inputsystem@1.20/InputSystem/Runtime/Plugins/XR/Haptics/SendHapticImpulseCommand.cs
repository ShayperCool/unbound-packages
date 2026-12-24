// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.XR.Haptics
{
    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Explicit, Size = 20)]
    public unsafe partial struct SendHapticImpulseCommand : global::UnityEngine.InputSystem.LowLevel.IInputDeviceCommandInfo
    {
        public global::UnityEngine.InputSystem.Utilities.FourCC typeStatic { get => default; }
        public static global::UnityEngine.InputSystem.XR.Haptics.SendHapticImpulseCommand Create(int motorChannel, float motorAmplitude, float motorDuration) { return default; }
    }
}
