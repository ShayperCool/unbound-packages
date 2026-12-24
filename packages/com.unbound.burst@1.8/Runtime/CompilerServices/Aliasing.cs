// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System.Runtime.CompilerServices;

namespace Unity.Burst.CompilerServices
{
    public static unsafe class Aliasing
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void ExpectAliased(void* a, void* b)
        {
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void ExpectAliased<A>(in A a, void* b) where A : struct
        {
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void ExpectAliased<B>(void* a, in B b) where B : struct
        {
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void ExpectAliased<A, B>(in A a, in B b) where A : struct where B : struct
        {
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void ExpectNotAliased(void* a, void* b)
        {
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void ExpectNotAliased<A>(in A a, void* b) where A : struct
        {
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void ExpectNotAliased<B>(void* a, in B b) where B : struct
        {
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void ExpectNotAliased<A, B>(in A a, in B b) where A : struct where B : struct
        {
        }
    }
}
