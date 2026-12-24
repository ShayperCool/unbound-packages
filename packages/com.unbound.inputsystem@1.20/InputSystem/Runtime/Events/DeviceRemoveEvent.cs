// Clean-room Unbound Input System implementation.
using System.Runtime.InteropServices;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem.LowLevel
{
    [StructLayout(LayoutKind.Explicit, Size = 20)]
    public unsafe partial struct DeviceRemoveEvent : IInputEventTypeInfo
    {
        public const int Type = 1146242381; // 'DREM'

        [FieldOffset(0)] public InputEvent baseEvent;

        public FourCC typeStatic => new FourCC(Type);

        public InputEventPtr ToEventPtr()
        {
            fixed (DeviceRemoveEvent* ptr = &this)
                return new InputEventPtr((InputEvent*)ptr);
        }

        public static DeviceRemoveEvent Create(int deviceId, double time = -1.0d)
        {
            return new DeviceRemoveEvent
            {
                baseEvent = new InputEvent(new FourCC(Type), 20, deviceId, time),
            };
        }
    }
}
