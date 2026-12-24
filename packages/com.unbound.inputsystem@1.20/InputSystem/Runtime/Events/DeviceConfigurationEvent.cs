// Clean-room Unbound Input System implementation.
using System.Runtime.InteropServices;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem.LowLevel
{
    [StructLayout(LayoutKind.Explicit, Size = 20)]
    public unsafe partial struct DeviceConfigurationEvent : IInputEventTypeInfo
    {
        public const int Type = 1145259591; // 'DCFG'

        [FieldOffset(0)] public InputEvent baseEvent;

        public FourCC typeStatic => new FourCC(Type);

        public InputEventPtr ToEventPtr()
        {
            fixed (DeviceConfigurationEvent* ptr = &this)
                return new InputEventPtr((InputEvent*)ptr);
        }

        public static DeviceConfigurationEvent Create(int deviceId, double time)
        {
            return new DeviceConfigurationEvent
            {
                baseEvent = new InputEvent(new FourCC(Type), 20, deviceId, time),
            };
        }
    }
}
