// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System.Runtime.CompilerServices;

namespace Unity.Burst.CompilerServices
{
    public static unsafe class Constant
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsConstantExpression<T>(T t) where T : unmanaged
        {
            return false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsConstantExpression(void* t)
        {
            return false;
        }
    }
}
