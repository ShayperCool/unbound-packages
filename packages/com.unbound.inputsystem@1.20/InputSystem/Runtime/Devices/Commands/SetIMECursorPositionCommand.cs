// Clean-room Unbound Input System implementation.
using System.Runtime.InteropServices;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem.LowLevel
{
    [StructLayout(LayoutKind.Explicit, Size = 16)]
    public unsafe partial struct SetIMECursorPositionCommand : IInputDeviceCommandInfo
    {
        public static FourCC Type => new FourCC('I', 'M', 'E', 'P');
        public FourCC typeStatic => Type;

        [FieldOffset(0)] public InputDeviceCommand baseCommand;
        [FieldOffset(8)] private Vector2 m_Position;

        public Vector2 position => m_Position;

        public static SetIMECursorPositionCommand Create(Vector2 cursorPosition)
        {
            return new SetIMECursorPositionCommand
            {
                baseCommand = new InputDeviceCommand(Type, 16),
                m_Position = cursorPosition,
            };
        }
    }
}
