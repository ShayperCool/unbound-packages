// Clean-room Unbound Input System implementation.
using System.Runtime.InteropServices;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem.LowLevel
{
    [StructLayout(LayoutKind.Explicit, Size = 28)]
    public unsafe partial struct GamepadState : IInputStateTypeInfo
    {
        public static FourCC Format => new FourCC('G', 'P', 'A', 'D');
        public FourCC format => Format;

        [FieldOffset(0)] public uint buttons;
        [FieldOffset(4)] public Vector2 leftStick;
        [FieldOffset(12)] public Vector2 rightStick;
        [FieldOffset(20)] public float leftTrigger;
        [FieldOffset(24)] public float rightTrigger;

        public GamepadState(params GamepadButton[] buttons)
        {
            this.buttons = 0;
            this.leftStick = default;
            this.rightStick = default;
            this.leftTrigger = 0f;
            this.rightTrigger = 0f;
            if (buttons != null)
            {
                for (int i = 0; i < buttons.Length; i++)
                {
                    int b = (int)buttons[i];
                    if (b >= 0 && b < 32)
                        this.buttons |= 1u << b;
                }
            }
        }

        public GamepadState WithButton(GamepadButton button, bool value = true)
        {
            int b = (int)button;
            if (b >= 0 && b < 32)
            {
                if (value) buttons |= 1u << b;
                else buttons &= ~(1u << b);
            }
            return this;
        }
    }
}
