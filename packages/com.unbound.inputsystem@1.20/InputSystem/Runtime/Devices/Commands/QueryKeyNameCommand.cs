// Clean-room Unbound Input System implementation.
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem.LowLevel
{
    [StructLayout(LayoutKind.Explicit, Size = 268)]
    public unsafe partial struct QueryKeyNameCommand : IInputDeviceCommandInfo
    {
        public static FourCC Type => new FourCC('K', 'Y', 'C', 'F');
        public FourCC typeStatic => Type;

        [FieldOffset(0)] public InputDeviceCommand baseCommand;
        [FieldOffset(8)] public int scanOrKeyCode;
        [FieldOffset(12)] public fixed byte nameBuffer[256];

        public static QueryKeyNameCommand Create(Key key)
        {
            return new QueryKeyNameCommand
            {
                baseCommand = new InputDeviceCommand(Type, 268),
                scanOrKeyCode = (int)key,
            };
        }

        public string ReadKeyName()
        {
            fixed (byte* p = nameBuffer)
            {
                int len = 0;
                while (len < 256 && p[len] != 0) len++;
                return len == 0 ? string.Empty : Encoding.UTF8.GetString(p, len);
            }
        }
    }
}
