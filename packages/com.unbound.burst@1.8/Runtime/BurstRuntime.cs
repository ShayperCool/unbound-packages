// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Runtime.CompilerServices;
using Unity.Burst.LowLevel;

namespace Unity.Burst
{
    public static unsafe class BurstRuntime
    {
        private struct HashCode32<T>
        {
            public static readonly int Value = HashStringWithFNV1A32(typeof(T).AssemblyQualifiedName);
        }

        private struct HashCode64<T>
        {
            public static readonly long Value = HashStringWithFNV1A64(typeof(T).AssemblyQualifiedName);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int GetHashCode32<T>()
        {
            return HashCode32<T>.Value;
        }

        public static int GetHashCode32(Type type)
        {
            if (type == null)
            {
                throw new ArgumentNullException(nameof(type));
            }
            return HashStringWithFNV1A32(type.AssemblyQualifiedName);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static long GetHashCode64<T>()
        {
            return HashCode64<T>.Value;
        }

        public static long GetHashCode64(Type type)
        {
            if (type == null)
            {
                throw new ArgumentNullException(nameof(type));
            }
            return HashStringWithFNV1A64(type.AssemblyQualifiedName);
        }

        internal static int HashStringWithFNV1A32(string text)
        {
            if (text == null)
            {
                return unchecked((int)2166136261u);
            }

            uint hash = 2166136261u;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                hash = 16777619u * (hash ^ (byte)(c & 0xFF));
                hash = 16777619u * (hash ^ (byte)(c >> 8));
            }
            return unchecked((int)hash);
        }

        internal static long HashStringWithFNV1A64(string text)
        {
            if (text == null)
            {
                return unchecked((long)14695981039346656037UL);
            }

            ulong hash = 14695981039346656037UL;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                hash = 1099511628211UL * (hash ^ (byte)(c & 0xFF));
                hash = 1099511628211UL * (hash ^ (byte)(c >> 8));
            }
            return unchecked((long)hash);
        }

        public static byte* GetUTF8LiteralPointer(string str, out int byteCount)
        {
            throw new NotImplementedException("BurstRuntime.GetUTF8LiteralPointer is only supported in Burst-compiled code.");
        }

        public static bool LoadAdditionalLibrary(string pathToLibBurstGenerated)
        {
            if (string.IsNullOrEmpty(pathToLibBurstGenerated))
            {
                return false;
            }
            return BurstCompilerService.LoadBurstLibrary(pathToLibBurstGenerated);
        }
    }
}
