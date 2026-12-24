// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Runtime.CompilerServices;

namespace Unity.Burst.Intrinsics
{
    public static unsafe partial class X86
    {
        public static class Sse4_2
        {
            [Flags]
            public enum SIDD
            {
                UBYTE_OPS = 0,
                UWORD_OPS = 1,
                SBYTE_OPS = 2,
                SWORD_OPS = 3,
                CMP_EQUAL_ANY = 0,
                CMP_RANGES = 4,
                CMP_EQUAL_EACH = 8,
                CMP_EQUAL_ORDERED = 12,
                POSITIVE_POLARITY = 0,
                NEGATIVE_POLARITY = 16,
                MASKED_POSITIVE_POLARITY = 32,
                MASKED_NEGATIVE_POLARITY = 48,
                LEAST_SIGNIFICANT = 0,
                MOST_SIGNIFICANT = 64,
                BIT_MASK = 0,
                UNIT_MASK = 64
            }

            public static bool IsSse42Supported => false;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static v128 cmpgt_epi64(v128 val1, v128 val2)
            {
                return new v128(val1.SLong0 > val2.SLong0 ? -1L : 0L, val1.SLong1 > val2.SLong1 ? -1L : 0L);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private static uint Crc32CStep(uint crc, byte v)
            {
                crc ^= v;
                for (int i = 0; i < 8; i++)
                {
                    crc = (crc & 1u) != 0 ? (crc >> 1) ^ 0x82F63B78u : (crc >> 1);
                }
                return crc;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static uint crc32_u8(uint crc, byte v)
            {
                return Crc32CStep(crc, v);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static uint crc32_u16(uint crc, ushort v)
            {
                crc = Crc32CStep(crc, (byte)v);
                return Crc32CStep(crc, (byte)(v >> 8));
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static uint crc32_u32(uint crc, uint v)
            {
                crc = Crc32CStep(crc, (byte)v);
                crc = Crc32CStep(crc, (byte)(v >> 8));
                crc = Crc32CStep(crc, (byte)(v >> 16));
                return Crc32CStep(crc, (byte)(v >> 24));
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static ulong crc32_u64(ulong crc_ul, ulong v)
            {
                uint crc = (uint)crc_ul;
                for (int i = 0; i < 8; i++)
                {
                    crc = Crc32CStep(crc, (byte)(v >> (i * 8)));
                }
                return crc;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static ulong crc32_u64(ulong crc_ul, long v)
            {
                return crc32_u64(crc_ul, unchecked((ulong)v));
            }

            private static int GetElem(v128* v, int idx, int fmt)
            {
                return fmt switch
                {
                    0 => (&v->Byte0)[idx],
                    1 => (&v->UShort0)[idx],
                    2 => (&v->SByte0)[idx],
                    _ => (&v->SShort0)[idx]
                };
            }

            private static void EvalPcmpStr(
                v128 a, int la, bool explicitLen,
                v128 b, int lb, int imm8,
                out uint intRes2, out bool cf, out bool zf, out bool sf, out bool of, out int upperBound)
            {
                int fmt = imm8 & 3;
                bool isWord = (fmt & 1) != 0;
                upperBound = isWord ? 8 : 16;

                int lenA, lenB;
                if (explicitLen)
                {
                    lenA = la < 0 ? (la == int.MinValue ? upperBound : Math.Min(-la, upperBound)) : Math.Min(la, upperBound);
                    lenB = lb < 0 ? (lb == int.MinValue ? upperBound : Math.Min(-lb, upperBound)) : Math.Min(lb, upperBound);
                }
                else
                {
                    lenA = upperBound;
                    for (int i = 0; i < upperBound; i++) { if (GetElem(&a, i, fmt) == 0) { lenA = i; break; } }
                    lenB = upperBound;
                    for (int j = 0; j < upperBound; j++) { if (GetElem(&b, j, fmt) == 0) { lenB = j; break; } }
                }

                int agg = (imm8 >> 2) & 3;
                uint intRes1 = 0;

                if (agg == 0) // CMP_EQUAL_ANY
                {
                    for (int j = 0; j < lenB; j++)
                    {
                        int bj = GetElem(&b, j, fmt);
                        for (int i = 0; i < lenA; i++)
                        {
                            if (GetElem(&a, i, fmt) == bj) { intRes1 |= 1u << j; break; }
                        }
                    }
                }
                else if (agg == 1) // CMP_RANGES
                {
                    for (int j = 0; j < lenB; j++)
                    {
                        int bj = GetElem(&b, j, fmt);
                        for (int i = 0; i + 1 < lenA; i += 2)
                        {
                            int lo = GetElem(&a, i, fmt);
                            int hi = GetElem(&a, i + 1, fmt);
                            if (bj >= lo && bj <= hi) { intRes1 |= 1u << j; break; }
                        }
                    }
                }
                else if (agg == 2) // CMP_EQUAL_EACH
                {
                    for (int j = 0; j < upperBound; j++)
                    {
                        bool validA = j < lenA;
                        bool validB = j < lenB;
                        bool eq = (!validA && !validB) || (validA && validB && GetElem(&a, j, fmt) == GetElem(&b, j, fmt));
                        if (eq) intRes1 |= 1u << j;
                    }
                }
                else // CMP_EQUAL_ORDERED
                {
                    for (int j = 0; j < upperBound; j++)
                    {
                        bool match = true;
                        for (int i = 0; i < upperBound - j; i++)
                        {
                            bool validA = i < lenA;
                            bool validB = (i + j) < lenB;
                            if (!validA) break;
                            if (!validB || GetElem(&a, i, fmt) != GetElem(&b, i + j, fmt))
                            {
                                match = false;
                                break;
                            }
                        }
                        if (match) intRes1 |= 1u << j;
                    }
                }

                int pol = (imm8 >> 4) & 3;
                uint fullMask = (1u << upperBound) - 1u;
                uint validBMask = lenB >= upperBound ? fullMask : ((1u << lenB) - 1u);
                intRes2 = pol switch
                {
                    0 => intRes1 & fullMask,
                    1 => (~intRes1) & fullMask,
                    2 => intRes1 & fullMask,
                    _ => (intRes1 & ~validBMask) | ((~intRes1) & validBMask)
                };

                cf = intRes2 != 0;
                zf = lenB < upperBound;
                sf = lenA < upperBound;
                of = (intRes2 & 1u) != 0;
            }

            private static int SelectIndex(uint intRes2, int imm8, int upperBound)
            {
                if (intRes2 == 0) return upperBound;
                if ((imm8 & 64) == 0) return (int)Bmi1.tzcnt_u32(intRes2);
                for (int i = upperBound - 1; i >= 0; i--) { if (((intRes2 >> i) & 1u) != 0u) return i; }
                return upperBound;
            }

            private static v128 SelectMask(uint intRes2, int imm8, int upperBound)
            {
                v128 dst = default;
                if ((imm8 & 64) == 0)
                {
                    dst.UInt0 = intRes2;
                    return dst;
                }
                if (upperBound == 16)
                {
                    byte* d = &dst.Byte0;
                    for (int i = 0; i < 16; i++) d[i] = ((intRes2 >> i) & 1u) != 0 ? (byte)0xFF : (byte)0;
                }
                else
                {
                    ushort* d = &dst.UShort0;
                    for (int i = 0; i < 8; i++) d[i] = ((intRes2 >> i) & 1u) != 0 ? (ushort)0xFFFF : (ushort)0;
                }
                return dst;
            }

            public static int cmpestri(v128 a, int la, v128 b, int lb, int imm8)
            {
                EvalPcmpStr(a, la, true, b, lb, imm8, out uint r, out _, out _, out _, out _, out int ub);
                return SelectIndex(r, imm8, ub);
            }

            public static v128 cmpestrm(v128 a, int la, v128 b, int lb, int imm8)
            {
                EvalPcmpStr(a, la, true, b, lb, imm8, out uint r, out _, out _, out _, out _, out int ub);
                return SelectMask(r, imm8, ub);
            }

            public static int cmpestra(v128 a, int la, v128 b, int lb, int imm8)
            {
                EvalPcmpStr(a, la, true, b, lb, imm8, out _, out bool cf, out bool zf, out _, out _, out _);
                return (!cf && !zf) ? 1 : 0;
            }

            public static int cmpestrc(v128 a, int la, v128 b, int lb, int imm8)
            {
                EvalPcmpStr(a, la, true, b, lb, imm8, out _, out bool cf, out _, out _, out _, out _);
                return cf ? 1 : 0;
            }

            public static int cmpestro(v128 a, int la, v128 b, int lb, int imm8)
            {
                EvalPcmpStr(a, la, true, b, lb, imm8, out _, out _, out _, out _, out bool of, out _);
                return of ? 1 : 0;
            }

            public static int cmpestrs(v128 a, int la, v128 b, int lb, int imm8)
            {
                EvalPcmpStr(a, la, true, b, lb, imm8, out _, out _, out _, out bool sf, out _, out _);
                return sf ? 1 : 0;
            }

            public static int cmpestrz(v128 a, int la, v128 b, int lb, int imm8)
            {
                EvalPcmpStr(a, la, true, b, lb, imm8, out _, out _, out bool zf, out _, out _, out _);
                return zf ? 1 : 0;
            }

            public static int cmpistri(v128 a, v128 b, int imm8)
            {
                EvalPcmpStr(a, 0, false, b, 0, imm8, out uint r, out _, out _, out _, out _, out int ub);
                return SelectIndex(r, imm8, ub);
            }

            public static v128 cmpistrm(v128 a, v128 b, int imm8)
            {
                EvalPcmpStr(a, 0, false, b, 0, imm8, out uint r, out _, out _, out _, out _, out int ub);
                return SelectMask(r, imm8, ub);
            }

            public static int cmpistra(v128 a, v128 b, int imm8)
            {
                EvalPcmpStr(a, 0, false, b, 0, imm8, out _, out bool cf, out bool zf, out _, out _, out _);
                return (!cf && !zf) ? 1 : 0;
            }

            public static int cmpistrc(v128 a, v128 b, int imm8)
            {
                EvalPcmpStr(a, 0, false, b, 0, imm8, out _, out bool cf, out _, out _, out _, out _);
                return cf ? 1 : 0;
            }

            public static int cmpistro(v128 a, v128 b, int imm8)
            {
                EvalPcmpStr(a, 0, false, b, 0, imm8, out _, out _, out _, out _, out bool of, out _);
                return of ? 1 : 0;
            }

            public static int cmpistrs(v128 a, v128 b, int imm8)
            {
                EvalPcmpStr(a, 0, false, b, 0, imm8, out _, out _, out _, out bool sf, out _, out _);
                return sf ? 1 : 0;
            }

            public static int cmpistrz(v128 a, v128 b, int imm8)
            {
                EvalPcmpStr(a, 0, false, b, 0, imm8, out _, out _, out bool zf, out _, out _, out _);
                return zf ? 1 : 0;
            }
        }
    }
}
