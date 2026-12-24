// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Runtime.CompilerServices;

namespace Unity.Burst.Intrinsics
{
    [BurstCompile]
    public static unsafe partial class X86
    {
        [Flags]
        public enum MXCSRBits
        {
            InvalidOperationFlag = 1,
            DenormalFlag = 2,
            DivideByZeroFlag = 4,
            OverflowFlag = 8,
            UnderflowFlag = 16,
            PrecisionFlag = 32,
            FlagMask = 63,
            DenormalsAreZeroes = 64,
            InvalidOperationMask = 128,
            DenormalOperationMask = 256,
            DivideByZeroMask = 512,
            OverflowMask = 1024,
            UnderflowMask = 2048,
            PrecisionMask = 4096,
            ExceptionMask = 8064,
            RoundToNearest = 0,
            RoundDown = 8192,
            RoundUp = 16384,
            RoundTowardZero = 24576,
            RoundingControlMask = 24576,
            FlushToZero = 32768
        }

        [Flags]
        public enum RoundingMode
        {
            FROUND_TO_NEAREST_INT = 0,
            FROUND_TO_NEG_INF = 1,
            FROUND_TO_POS_INF = 2,
            FROUND_TO_ZERO = 3,
            FROUND_CUR_DIRECTION = 4,
            FROUND_RAISE_EXC = 0,
            FROUND_NO_EXC = 8,
            FROUND_NINT = 0,
            FROUND_FLOOR = 1,
            FROUND_CEIL = 2,
            FROUND_TRUNC = 3,
            FROUND_RINT = 4,
            FROUND_NEARBYINT = 12,
            FROUND_NINT_NOEXC = 8,
            FROUND_FLOOR_NOEXC = 9,
            FROUND_CEIL_NOEXC = 10,
            FROUND_TRUNC_NOEXC = 11,
            FROUND_RINT_NOEXC = 12
        }

        [ThreadStatic]
        private static MXCSRBits t_Mxcsr;

        public static MXCSRBits MXCSR
        {
            get => t_Mxcsr;
            set => t_Mxcsr = value;
        }
    }
}
