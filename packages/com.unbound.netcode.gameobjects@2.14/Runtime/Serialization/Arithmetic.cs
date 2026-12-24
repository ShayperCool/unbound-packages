using System;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace Unity.Netcode
{
    public enum HashSize : byte
    {
        VarIntFourBytes = 0,
        VarIntEightBytes = 1,
    }

    public static class Arithmetic
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ulong ZigZagEncode(long value)
        {
            return (ulong)((value << 1) ^ (value >> 63));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static long ZigZagDecode(ulong value)
        {
            return (long)(value >> 1) ^ -(long)(value & 1UL);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int VarIntSize(ulong value)
        {
            if (value <= 240UL) return 1;
            if (value <= 2287UL) return 2;
            if (value <= 67823UL) return 3;
            if (value <= 16777215UL) return 4;
            if (value <= 4294967295UL) return 5;
            if (value <= 1099511627775UL) return 6;
            if (value <= 281474976710655UL) return 7;
            if (value <= 72057594037927935UL) return 8;
            return 9;
        }
    }

    public static class BitCounter
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int GetUsedBitCount(uint value)
        {
            if (value == 0u) return 0;
            int count = 0;
            while (value != 0u)
            {
                value >>= 1;
                count++;
            }
            return count;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int GetUsedBitCount(ulong value)
        {
            if (value == 0UL) return 0;
            int count = 0;
            while (value != 0UL)
            {
                value >>= 1;
                count++;
            }
            return count;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int GetUsedByteCount(uint value)
        {
            if (value == 0u) return 0;
            if (value <= 0xFFu) return 1;
            if (value <= 0xFFFFu) return 2;
            if (value <= 0xFFFFFFu) return 3;
            return 4;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int GetUsedByteCount(ulong value)
        {
            if (value == 0UL) return 0;
            int bytes = 0;
            while (value != 0UL)
            {
                value >>= 8;
                bytes++;
            }
            return bytes;
        }
    }

    public static class QuaternionCompressor
    {
        private const float k_MaxSmallestThree = 0.7071067811865475f; // 1 / sqrt(2)
        private const float k_QuantizeScale = 1023f / (2f * k_MaxSmallestThree);
        private const float k_DequantizeScale = (2f * k_MaxSmallestThree) / 1023f;

        public static uint CompressQuaternion(ref Quaternion quaternion)
        {
            Quaternion q = Quaternion.Normalize(quaternion);
            float ax = Mathf.Abs(q.x);
            float ay = Mathf.Abs(q.y);
            float az = Mathf.Abs(q.z);
            float aw = Mathf.Abs(q.w);

            uint maxIdx = 0u;
            float maxVal = ax;
            if (ay > maxVal) { maxVal = ay; maxIdx = 1u; }
            if (az > maxVal) { maxVal = az; maxIdx = 2u; }
            if (aw > maxVal) { maxVal = aw; maxIdx = 3u; }

            float sign = maxIdx switch
            {
                0u => q.x < 0f ? -1f : 1f,
                1u => q.y < 0f ? -1f : 1f,
                2u => q.z < 0f ? -1f : 1f,
                _ => q.w < 0f ? -1f : 1f,
            };

            float a, b, c;
            switch (maxIdx)
            {
                case 0u: a = q.y * sign; b = q.z * sign; c = q.w * sign; break;
                case 1u: a = q.x * sign; b = q.z * sign; c = q.w * sign; break;
                case 2u: a = q.x * sign; b = q.y * sign; c = q.w * sign; break;
                default: a = q.x * sign; b = q.y * sign; c = q.z * sign; break;
            }

            uint qa = Quantize10(a);
            uint qb = Quantize10(b);
            uint qc = Quantize10(c);

            return (maxIdx << 30) | (qa << 20) | (qb << 10) | qc;
        }

        public static void DecompressQuaternion(ref Quaternion quaternion, uint compressed)
        {
            uint maxIdx = (compressed >> 30) & 3u;
            float a = Dequantize10((compressed >> 20) & 0x3FFu);
            float b = Dequantize10((compressed >> 10) & 0x3FFu);
            float c = Dequantize10(compressed & 0x3FFu);
            float d = Mathf.Sqrt(Mathf.Max(0f, 1f - (a * a + b * b + c * c)));

            switch (maxIdx)
            {
                case 0u: quaternion = new Quaternion(d, a, b, c); break;
                case 1u: quaternion = new Quaternion(a, d, b, c); break;
                case 2u: quaternion = new Quaternion(a, b, d, c); break;
                default: quaternion = new Quaternion(a, b, c, d); break;
            }
            quaternion = Quaternion.Normalize(quaternion);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static uint Quantize10(float v)
        {
            float clamped = Mathf.Clamp(v, -k_MaxSmallestThree, k_MaxSmallestThree);
            int q = Mathf.RoundToInt((clamped + k_MaxSmallestThree) * k_QuantizeScale);
            if (q < 0) q = 0;
            if (q > 1023) q = 1023;
            return (uint)q;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static float Dequantize10(uint q)
        {
            return q * k_DequantizeScale - k_MaxSmallestThree;
        }
    }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = true)]
    public class GenerateSerializationForGenericParameterAttribute : Attribute
    {
        public int ParameterIndex { get; }

        public GenerateSerializationForGenericParameterAttribute(int parameterIndex)
        {
            ParameterIndex = parameterIndex;
        }
    }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Method, AllowMultiple = true)]
    public class GenerateSerializationForTypeAttribute : Attribute
    {
        public Type TargetType { get; }

        public GenerateSerializationForTypeAttribute(Type type)
        {
            TargetType = type;
        }
    }

    internal static class NetcodeHashing
    {
        public static uint Hash32(string str)
        {
            if (string.IsNullOrEmpty(str)) return 0u;
            uint hash = 2166136261u;
            for (int i = 0; i < str.Length; i++)
            {
                hash ^= str[i];
                hash *= 16777619u;
            }
            return hash;
        }

        public static ulong Hash64(string str)
        {
            if (string.IsNullOrEmpty(str)) return 0UL;
            ulong hash = 14695981039346656037UL;
            for (int i = 0; i < str.Length; i++)
            {
                hash ^= str[i];
                hash *= 1099511628211UL;
            }
            return hash;
        }
    }
}
