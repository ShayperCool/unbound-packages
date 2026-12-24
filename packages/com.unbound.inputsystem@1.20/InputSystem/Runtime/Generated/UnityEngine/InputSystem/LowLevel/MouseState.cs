// Clean-room Unbound Input System implementation.
using System.Runtime.InteropServices;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem.LowLevel
{
    [StructLayout(LayoutKind.Explicit, Size = 30)]
    public unsafe partial struct MouseState : IInputStateTypeInfo
    {
        public static FourCC Format => new FourCC('M', 'O', 'U', 'S');
        public FourCC format => Format;

        [FieldOffset(0)] public Vector2 position;
        [FieldOffset(8)] public Vector2 delta;
        [FieldOffset(16)] public Vector2 scroll;
        [FieldOffset(24)] public ushort buttons;
        [FieldOffset(26)] public ushort displayIndex;
        [FieldOffset(28)] public ushort clickCount;

        public MouseState WithButton(MouseButton button, bool state = true)
        {
            int bit = 1 << (int)button;
            if (state)
                buttons |= (ushort)bit;
            else
                buttons &= (ushort)~bit;
            return this;
        }
    }
}
