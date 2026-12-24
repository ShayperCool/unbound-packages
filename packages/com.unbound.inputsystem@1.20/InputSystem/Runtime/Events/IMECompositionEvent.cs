// Clean-room Unbound Input System implementation.
using System.Runtime.InteropServices;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem.LowLevel
{
    [StructLayout(LayoutKind.Explicit, Size = 152)]
    public unsafe partial struct IMECompositionEvent : IInputEventTypeInfo
    {
        public const int Type = 1229800787; // 'IMES'

        [FieldOffset(0)] public InputEvent baseEvent;
        [FieldOffset(20)] public IMECompositionString compositionString;

        public FourCC typeStatic => new FourCC(Type);

        public static IMECompositionEvent Create(int deviceId, string compositionString, double time)
        {
            return new IMECompositionEvent
            {
                baseEvent = new InputEvent(new FourCC(Type), 152, deviceId, time),
                compositionString = new IMECompositionString(compositionString),
            };
        }
    }
}
