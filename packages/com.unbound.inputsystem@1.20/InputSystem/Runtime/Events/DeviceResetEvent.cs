// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.LowLevel
{
    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Explicit, Size = 20)]
    public unsafe partial struct DeviceResetEvent : global::UnityEngine.InputSystem.LowLevel.IInputEventTypeInfo
    {
        public const int Type = 1146245972;
        [global::System.Runtime.InteropServices.FieldOffset(0)]
        public global::UnityEngine.InputSystem.LowLevel.InputEvent baseEvent;
        [global::System.Runtime.InteropServices.FieldOffset(8)]
        public bool hardReset;
        public global::UnityEngine.InputSystem.Utilities.FourCC typeStatic => new global::UnityEngine.InputSystem.Utilities.FourCC(Type);
        public static global::UnityEngine.InputSystem.LowLevel.DeviceResetEvent Create(int deviceId, bool hardReset = false, double time = -1.0d)
        {
            return new DeviceResetEvent
            {
                baseEvent = new InputEvent(new global::UnityEngine.InputSystem.Utilities.FourCC(Type), 20, deviceId, time),
                hardReset = hardReset,
            };
        }
    }
}
