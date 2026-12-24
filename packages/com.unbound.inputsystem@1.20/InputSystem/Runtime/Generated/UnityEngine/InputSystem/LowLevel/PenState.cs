// Clean-room Unbound Input System implementation.
using System.Runtime.InteropServices;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem.LowLevel
{
    [StructLayout(LayoutKind.Explicit, Size = 36)]
    public unsafe partial struct PenState : IInputStateTypeInfo
    {
        public static FourCC Format => new FourCC('P', 'E', 'N');
        public FourCC format => Format;

        [FieldOffset(0)] public Vector2 position;
        [FieldOffset(8)] public Vector2 delta;
        [FieldOffset(16)] public Vector2 tilt;
        [FieldOffset(24)] public float pressure;
        [FieldOffset(28)] public float twist;
        [FieldOffset(32)] public ushort buttons;
        [FieldOffset(34)] internal ushort displayIndex;

        public PenState WithButton(PenButton button, bool state = true)
        {
            int bit = 1 << (int)button;
            if (state) buttons |= (ushort)bit;
            else buttons &= (ushort)~bit;
            return this;
        }
    }
}
