// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System.Runtime.CompilerServices;

namespace Unity.Burst.CompilerServices
{
    public static class Hint
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool Likely(bool condition)
        {
            return condition;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool Unlikely(bool condition)
        {
            return condition;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Assume(bool condition)
        {
        }
    }
}
