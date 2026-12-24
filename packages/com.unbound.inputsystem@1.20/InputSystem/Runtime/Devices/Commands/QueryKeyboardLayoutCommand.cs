// Clean-room Unbound Input System implementation.
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem.LowLevel
{
    [StructLayout(LayoutKind.Explicit, Size = 264)]
    public unsafe partial struct QueryKeyboardLayoutCommand : IInputDeviceCommandInfo
    {
        public static FourCC Type => new FourCC('K', 'B', 'L', 'T');
        public FourCC typeStatic => Type;

        [FieldOffset(0)] public InputDeviceCommand baseCommand;
        [FieldOffset(8)] public fixed byte nameBuffer[256];

        public static QueryKeyboardLayoutCommand Create()
        {
            return new QueryKeyboardLayoutCommand { baseCommand = new InputDeviceCommand(Type, 264) };
        }

        public string ReadLayoutName()
        {
            fixed (byte* p = nameBuffer)
            {
                int len = 0;
                while (len < 256 && p[len] != 0) len++;
                return len == 0 ? string.Empty : Encoding.UTF8.GetString(p, len);
            }
        }

        public void WriteLayoutName(string name)
        {
            fixed (byte* p = nameBuffer)
            {
                for (int i = 0; i < 256; i++) p[i] = 0;
                if (string.IsNullOrEmpty(name)) return;
                var bytes = Encoding.UTF8.GetBytes(name);
                int len = bytes.Length < 255 ? bytes.Length : 255;
                for (int i = 0; i < len; i++) p[i] = bytes[i];
            }
        }
    }
}
