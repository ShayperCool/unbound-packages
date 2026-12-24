// Clean-room Unbound Input System implementation.
using System.Runtime.InteropServices;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem.LowLevel
{
    [StructLayout(LayoutKind.Explicit, Size = 9)]
    public unsafe partial struct EnableIMECompositionCommand : IInputDeviceCommandInfo
    {
        public static FourCC Type => new FourCC('I', 'M', 'E', 'M');
        public FourCC typeStatic => Type;

        [FieldOffset(0)] public InputDeviceCommand baseCommand;
        [FieldOffset(8)] private byte m_ImeEnabled;

        public bool imeEnabled => m_ImeEnabled != 0;

        public static EnableIMECompositionCommand Create(bool enabled)
        {
            return new EnableIMECompositionCommand
            {
                baseCommand = new InputDeviceCommand(Type, 9),
                m_ImeEnabled = (byte)(enabled ? 1 : 0),
            };
        }
    }
}
