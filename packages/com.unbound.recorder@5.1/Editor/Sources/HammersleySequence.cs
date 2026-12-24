// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using UnityEngine;

namespace UnityEditor.Recorder
{
    /// <summary>
    /// Low-discrepancy 2D Hammersley sequence for sub-pixel camera jitter during accumulation.
    /// </summary>
    internal static class HammersleySequence
    {
        public static float RadicalInverseBase2(uint bits)
        {
            bits = (bits << 16) | (bits >> 16);
            bits = ((bits & 0x55555555u) << 1) | ((bits & 0xAAAAAAAAu) >> 1);
            bits = ((bits & 0x33333333u) << 2) | ((bits & 0xCCCCCCCCu) >> 2);
            bits = ((bits & 0x0F0F0F0Fu) << 4) | ((bits & 0xF0F0F0F0u) >> 4);
            bits = ((bits & 0x00FF00FFu) << 8) | ((bits & 0xFF00FF00u) >> 8);
            return bits * 2.3283064365386963e-10f; // 1 / 2^32
        }

        public static Vector2 Sample(int index, int sampleCount)
        {
            if (sampleCount <= 1)
                return Vector2.zero;

            uint i = (uint)(index % sampleCount);
            float u = (i + 0.5f) / sampleCount;
            float v = RadicalInverseBase2(i);
            return new Vector2(u - 0.5f, v - 0.5f);
        }
    }
}
