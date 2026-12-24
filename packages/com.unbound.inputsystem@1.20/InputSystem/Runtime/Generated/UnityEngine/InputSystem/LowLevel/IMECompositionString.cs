// Clean-room Unbound Input System implementation.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace UnityEngine.InputSystem.LowLevel
{
    [StructLayout(LayoutKind.Explicit, Size = 132)]
    public unsafe partial struct IMECompositionString : IEnumerable<char>
    {
        private const int kMaxSize = 64;

        [FieldOffset(0)] private int size;
        [FieldOffset(4)] private fixed char buffer[kMaxSize];

        public int Count => size;

        public char this[int index]
        {
            get
            {
                if ((uint)index >= (uint)size)
                    throw new ArgumentOutOfRangeException(nameof(index));
                fixed (char* p = buffer)
                    return p[index];
            }
        }

        public IMECompositionString(string characters)
        {
            if (string.IsNullOrEmpty(characters))
            {
                size = 0;
                return;
            }
            int len = Math.Min(characters.Length, kMaxSize);
            size = len;
            fixed (char* p = buffer)
            {
                for (int i = 0; i < len; i++)
                    p[i] = characters[i];
            }
        }

        public override string ToString()
        {
            if (size <= 0)
                return string.Empty;
            fixed (char* p = buffer)
                return new string(p, 0, Math.Min(size, kMaxSize));
        }

        public IEnumerator<char> GetEnumerator()
        {
            var s = ToString();
            for (int i = 0; i < s.Length; i++)
                yield return s[i];
        }

        IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
