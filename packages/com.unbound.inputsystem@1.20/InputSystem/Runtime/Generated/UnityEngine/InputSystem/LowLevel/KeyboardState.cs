// Clean-room Unbound Input System implementation.
using System;
using System.Runtime.InteropServices;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem.LowLevel
{
    [StructLayout(LayoutKind.Sequential)]
    public unsafe partial struct KeyboardState : IInputStateTypeInfo
    {
        internal const int kSizeInBits = 160;
        internal const int kSizeInBytes = 20;

        public fixed byte keys[kSizeInBytes];

        public static FourCC Format => new FourCC('K', 'E', 'Y', 'S');
        public FourCC format => Format;

        public KeyboardState(params Key[] pressedKeys) : this(false, pressedKeys)
        {
        }

        public KeyboardState(bool IMESelected, params Key[] pressedKeys)
        {
            if (IMESelected)
                Set(Key.IMESelected, true);
            if (pressedKeys != null)
            {
                for (int i = 0; i < pressedKeys.Length; i++)
                    Press(pressedKeys[i]);
            }
        }

        public void Set(Key key, bool state)
        {
            int k = (int)key;
            if (k < 0 || k >= kSizeInBits)
                return;
            int byteIndex = k >> 3;
            byte mask = (byte)(1 << (k & 7));
            if (state)
                keys[byteIndex] |= mask;
            else
                keys[byteIndex] &= (byte)~mask;
        }

        internal bool Get(Key key)
        {
            int k = (int)key;
            if (k < 0 || k >= kSizeInBits)
                return false;
            return (keys[k >> 3] & (1 << (k & 7))) != 0;
        }

        public void Press(Key key) => Set(key, true);
        public void Release(Key key) => Set(key, false);
    }
}
