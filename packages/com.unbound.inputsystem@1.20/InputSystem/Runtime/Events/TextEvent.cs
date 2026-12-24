// Clean-room Unbound Input System implementation.
using System;
using System.Runtime.InteropServices;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem.LowLevel
{
    [StructLayout(LayoutKind.Explicit, Size = 24)]
    public unsafe partial struct TextEvent : IInputEventTypeInfo
    {
        public const int Type = 1413830740; // 'TEXT'

        [FieldOffset(0)] public InputEvent baseEvent;
        [FieldOffset(20)] public int character;

        public FourCC typeStatic => new FourCC(Type);

        public static TextEvent* From(InputEventPtr eventPtr)
        {
            if (!eventPtr.valid)
                throw new ArgumentNullException(nameof(eventPtr));
            if (!eventPtr.IsA<TextEvent>())
                throw new InvalidCastException($"Cannot cast event of type '{eventPtr.type}' into TextEvent.");
            return (TextEvent*)eventPtr.data;
        }

        public static TextEvent Create(int deviceId, char character, double time = -1.0d)
        {
            return new TextEvent
            {
                baseEvent = new InputEvent(new FourCC(Type), 24, deviceId, time),
                character = character,
            };
        }

        public static TextEvent Create(int deviceId, int character, double time = -1.0d)
        {
            return new TextEvent
            {
                baseEvent = new InputEvent(new FourCC(Type), 24, deviceId, time),
                character = character,
            };
        }
    }
}
