// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Runtime.CompilerServices;

namespace Unity.Burst.Intrinsics
{
    public static unsafe partial class X86
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static sbyte ClampSByte(int v)
        {
            if (v > sbyte.MaxValue) return sbyte.MaxValue;
            if (v < sbyte.MinValue) return sbyte.MinValue;
            return (sbyte)v;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static byte ClampByte(int v)
        {
            if (v > byte.MaxValue) return byte.MaxValue;
            if (v < 0) return 0;
            return (byte)v;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static short ClampShort(int v)
        {
            if (v > short.MaxValue) return short.MaxValue;
            if (v < short.MinValue) return short.MinValue;
            return (short)v;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static ushort ClampUShort(int v)
        {
            if (v > ushort.MaxValue) return ushort.MaxValue;
            if (v < 0) return 0;
            return (ushort)v;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static float RoundFloat(float v, int rounding)
        {
            int mode = (rounding & 4) != 0 ? ((int)(MXCSR & MXCSRBits.RoundingControlMask) >> 13) : (rounding & 3);
            return mode switch
            {
                0 => MathF.Round(v, MidpointRounding.ToEven),
                1 => MathF.Floor(v),
                2 => MathF.Ceiling(v),
                3 => MathF.Truncate(v),
                _ => MathF.Round(v, MidpointRounding.ToEven)
            };
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static double RoundDouble(double v, int rounding)
        {
            int mode = (rounding & 4) != 0 ? ((int)(MXCSR & MXCSRBits.RoundingControlMask) >> 13) : (rounding & 3);
            return mode switch
            {
                0 => Math.Round(v, MidpointRounding.ToEven),
                1 => Math.Floor(v),
                2 => Math.Ceiling(v),
                3 => Math.Truncate(v),
                _ => Math.Round(v, MidpointRounding.ToEven)
            };
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static int RoundToInt32(float v)
        {
            double r = RoundDouble(v, (int)RoundingMode.FROUND_CUR_DIRECTION);
            if (double.IsNaN(r) || r >= 2147483648.0 || r < -2147483648.0) return int.MinValue;
            return (int)r;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static int RoundToInt32(double v)
        {
            double r = RoundDouble(v, (int)RoundingMode.FROUND_CUR_DIRECTION);
            if (double.IsNaN(r) || r >= 2147483648.0 || r < -2147483648.0) return int.MinValue;
            return (int)r;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static long RoundToInt64(float v)
        {
            double r = RoundDouble(v, (int)RoundingMode.FROUND_CUR_DIRECTION);
            if (double.IsNaN(r) || r >= 9223372036854775808.0 || r < -9223372036854775808.0) return long.MinValue;
            return (long)r;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static long RoundToInt64(double v)
        {
            double r = RoundDouble(v, (int)RoundingMode.FROUND_CUR_DIRECTION);
            if (double.IsNaN(r) || r >= 9223372036854775808.0 || r < -9223372036854775808.0) return long.MinValue;
            return (long)r;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static int TruncToInt32(float v)
        {
            if (float.IsNaN(v) || v >= 2147483648.0f || v < -2147483648.0f) return int.MinValue;
            return (int)v;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static int TruncToInt32(double v)
        {
            if (double.IsNaN(v) || v >= 2147483648.0 || v < -2147483648.0) return int.MinValue;
            return (int)v;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static long TruncToInt64(float v)
        {
            if (float.IsNaN(v) || v >= 9223372036854775808.0f || v < -9223372036854775808.0f) return long.MinValue;
            return (long)v;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static long TruncToInt64(double v)
        {
            if (double.IsNaN(v) || v >= 9223372036854775808.0 || v < -9223372036854775808.0) return long.MinValue;
            return (long)v;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool EvalFloatCmp(double a, double b, int imm8)
        {
            bool unord = double.IsNaN(a) || double.IsNaN(b);
            return (imm8 & 0x1F) switch
            {
                0 or 16 => !unord && a == b,        // EQ_OQ / EQ_OS
                1 or 17 => !unord && a < b,         // LT_OS / LT_OQ
                2 or 18 => !unord && a <= b,        // LE_OS / LE_OQ
                3 or 19 => unord,                   // UNORD_Q / UNORD_S
                4 or 20 => unord || a != b,         // NEQ_UQ / NEQ_US
                5 or 21 => unord || !(a < b),       // NLT_US / NLT_UQ
                6 or 22 => unord || !(a <= b),      // NLE_US / NLE_UQ
                7 or 23 => !unord,                  // ORD_Q / ORD_S
                8 or 24 => unord || a == b,         // EQ_UQ / EQ_US
                9 or 25 => unord || !(a >= b),      // NGE_US / NGE_UQ
                10 or 26 => unord || !(a > b),      // NGT_US / NGT_UQ
                11 or 27 => false,                  // FALSE_OQ / FALSE_OS
                12 or 28 => !unord && a != b,       // NEQ_OQ / NEQ_OS
                13 or 29 => !unord && a >= b,       // GE_OS / GE_OQ
                14 or 30 => !unord && a > b,        // GT_OS / GT_OQ
                15 or 31 => true,                   // TRUE_UQ / TRUE_US
                _ => false
            };
        }
    }
}
