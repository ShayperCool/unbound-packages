// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System.Runtime.CompilerServices;

namespace Unity.Burst.Intrinsics
{
    public static unsafe partial class X86
    {
        public static class Ssse3
        {
            public static bool IsSsse3Supported => false;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 abs_epi8(v128 a)
            {
                v128 dst = default;
                sbyte* sa = &a.SByte0;
                byte* d = &dst.Byte0;
                for (int i = 0; i < 16; i++)
                {
                    int v = sa[i];
                    d[i] = (byte)(v < 0 ? -v : v);
                }
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 abs_epi16(v128 a)
            {
                v128 dst = default;
                short* sa = &a.SShort0;
                ushort* d = &dst.UShort0;
                for (int i = 0; i < 8; i++)
                {
                    int v = sa[i];
                    d[i] = (ushort)(v < 0 ? -v : v);
                }
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 abs_epi32(v128 a)
            {
                v128 dst = default;
                int* sa = &a.SInt0;
                uint* d = &dst.UInt0;
                for (int i = 0; i < 4; i++)
                {
                    int v = sa[i];
                    d[i] = (uint)(v < 0 ? unchecked(-v) : v);
                }
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 alignr_epi8(v128 a, v128 b, int count)
            {
                int c = count & 0xFF;
                v128 dst = default;
                if (c >= 32) return dst;
                byte* ba = &a.Byte0;
                byte* bb = &b.Byte0;
                byte* d = &dst.Byte0;
                for (int i = 0; i < 16; i++)
                {
                    int idx = i + c;
                    d[i] = idx < 16 ? bb[idx] : (idx < 32 ? ba[idx - 16] : (byte)0);
                }
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 hadd_epi16(v128 a, v128 b)
            {
                return new v128(
                    (short)(a.SShort0 + a.SShort1),
                    (short)(a.SShort2 + a.SShort3),
                    (short)(a.SShort4 + a.SShort5),
                    (short)(a.SShort6 + a.SShort7),
                    (short)(b.SShort0 + b.SShort1),
                    (short)(b.SShort2 + b.SShort3),
                    (short)(b.SShort4 + b.SShort5),
                    (short)(b.SShort6 + b.SShort7));
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 hadd_epi32(v128 a, v128 b)
            {
                return new v128(
                    unchecked(a.SInt0 + a.SInt1),
                    unchecked(a.SInt2 + a.SInt3),
                    unchecked(b.SInt0 + b.SInt1),
                    unchecked(b.SInt2 + b.SInt3));
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 hadds_epi16(v128 a, v128 b)
            {
                return new v128(
                    ClampShort(a.SShort0 + a.SShort1),
                    ClampShort(a.SShort2 + a.SShort3),
                    ClampShort(a.SShort4 + a.SShort5),
                    ClampShort(a.SShort6 + a.SShort7),
                    ClampShort(b.SShort0 + b.SShort1),
                    ClampShort(b.SShort2 + b.SShort3),
                    ClampShort(b.SShort4 + b.SShort5),
                    ClampShort(b.SShort6 + b.SShort7));
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 hsub_epi16(v128 a, v128 b)
            {
                return new v128(
                    (short)(a.SShort0 - a.SShort1),
                    (short)(a.SShort2 - a.SShort3),
                    (short)(a.SShort4 - a.SShort5),
                    (short)(a.SShort6 - a.SShort7),
                    (short)(b.SShort0 - b.SShort1),
                    (short)(b.SShort2 - b.SShort3),
                    (short)(b.SShort4 - b.SShort5),
                    (short)(b.SShort6 - b.SShort7));
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 hsub_epi32(v128 a, v128 b)
            {
                return new v128(
                    unchecked(a.SInt0 - a.SInt1),
                    unchecked(a.SInt2 - a.SInt3),
                    unchecked(b.SInt0 - b.SInt1),
                    unchecked(b.SInt2 - b.SInt3));
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 hsubs_epi16(v128 a, v128 b)
            {
                return new v128(
                    ClampShort(a.SShort0 - a.SShort1),
                    ClampShort(a.SShort2 - a.SShort3),
                    ClampShort(a.SShort4 - a.SShort5),
                    ClampShort(a.SShort6 - a.SShort7),
                    ClampShort(b.SShort0 - b.SShort1),
                    ClampShort(b.SShort2 - b.SShort3),
                    ClampShort(b.SShort4 - b.SShort5),
                    ClampShort(b.SShort6 - b.SShort7));
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 maddubs_epi16(v128 a, v128 b)
            {
                v128 dst = default;
                byte* ba = &a.Byte0;
                sbyte* sb = &b.SByte0;
                short* d = &dst.SShort0;
                for (int i = 0; i < 8; i++)
                {
                    int p0 = ba[2 * i] * sb[2 * i];
                    int p1 = ba[2 * i + 1] * sb[2 * i + 1];
                    d[i] = ClampShort(p0 + p1);
                }
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 mulhrs_epi16(v128 a, v128 b)
            {
                v128 dst = default;
                short* sa = &a.SShort0;
                short* sb = &b.SShort0;
                short* d = &dst.SShort0;
                for (int i = 0; i < 8; i++)
                {
                    int temp = ((sa[i] * sb[i]) >> 14) + 1;
                    d[i] = (short)(temp >> 1);
                }
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 shuffle_epi8(v128 a, v128 b)
            {
                v128 dst = default;
                byte* ba = &a.Byte0;
                byte* bb = &b.Byte0;
                byte* d = &dst.Byte0;
                for (int i = 0; i < 16; i++)
                {
                    byte ctrl = bb[i];
                    d[i] = (ctrl & 0x80) != 0 ? (byte)0 : ba[ctrl & 0x0F];
                }
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 sign_epi8(v128 a, v128 b)
            {
                v128 dst = default;
                sbyte* sa = &a.SByte0;
                sbyte* sb = &b.SByte0;
                sbyte* d = &dst.SByte0;
                for (int i = 0; i < 16; i++)
                {
                    sbyte s = sb[i];
                    d[i] = s < 0 ? unchecked((sbyte)-sa[i]) : (s == 0 ? (sbyte)0 : sa[i]);
                }
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 sign_epi16(v128 a, v128 b)
            {
                v128 dst = default;
                short* sa = &a.SShort0;
                short* sb = &b.SShort0;
                short* d = &dst.SShort0;
                for (int i = 0; i < 8; i++)
                {
                    short s = sb[i];
                    d[i] = s < 0 ? unchecked((short)-sa[i]) : (s == 0 ? (short)0 : sa[i]);
                }
                return dst;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 sign_epi32(v128 a, v128 b)
            {
                v128 dst = default;
                int* sa = &a.SInt0;
                int* sb = &b.SInt0;
                int* d = &dst.SInt0;
                for (int i = 0; i < 4; i++)
                {
                    int s = sb[i];
                    d[i] = s < 0 ? unchecked(-sa[i]) : (s == 0 ? 0 : sa[i]);
                }
                return dst;
            }
        }
    }
}
