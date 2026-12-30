// Clean-room constant GPU tables for APV (_AntiLeakData & _SkyPrecomputedDirections).
using System;
using Unity.Mathematics;
using UnityEngine;

namespace UnityEngine.Rendering
{
    internal static class ProbeVolumeConstantRuntimeResources
    {
        private const int kAntiLeakTableSize = 256;
        private const int kSkyDirectionCount = 256;

        private static ComputeBuffer s_AntiLeakDataBuffer;
        private static ComputeBuffer s_SkyPrecomputedDirectionsBuffer;
        private static ComputeBuffer s_EmptyUint3Buffer;
        private static int s_RefCount;

        internal static ComputeBuffer antiLeakDataBuffer => s_AntiLeakDataBuffer;
        internal static ComputeBuffer skyPrecomputedDirectionsBuffer => s_SkyPrecomputedDirectionsBuffer;
        internal static ComputeBuffer emptyUint3Buffer => s_EmptyUint3Buffer;

        internal static void Initialize()
        {
            if (!SystemInfo.supportsComputeShaders)
                return;
            s_RefCount++;
            if (s_AntiLeakDataBuffer == null || !s_AntiLeakDataBuffer.IsValid())
            {
                var antiLeak = new uint[kAntiLeakTableSize];
                for (uint i = 0; i < kAntiLeakTableSize; i++)
                    antiLeak[i] = i;
                s_AntiLeakDataBuffer = new ComputeBuffer(kAntiLeakTableSize, sizeof(uint), ComputeBufferType.Structured);
                s_AntiLeakDataBuffer.name = "APV_AntiLeakData";
                s_AntiLeakDataBuffer.SetData(antiLeak);
            }

            if (s_SkyPrecomputedDirectionsBuffer == null || !s_SkyPrecomputedDirectionsBuffer.IsValid())
            {
                // Fibonacci sphere uniform precomputed sky directions (256 entries)
                var dirs = new Vector3[kSkyDirectionCount];
                const float goldenAngle = 2.39996323f; // pi * (3 - sqrt(5))
                for (int i = 0; i < kSkyDirectionCount; i++)
                {
                    float y = 1.0f - (2.0f * (i + 0.5f)) / kSkyDirectionCount;
                    float r = Mathf.Sqrt(Mathf.Max(0.0f, 1.0f - y * y));
                    float theta = goldenAngle * i;
                    dirs[i] = new Vector3(Mathf.Cos(theta) * r, y, Mathf.Sin(theta) * r);
                }
                s_SkyPrecomputedDirectionsBuffer = new ComputeBuffer(kSkyDirectionCount, sizeof(float) * 3, ComputeBufferType.Structured);
                s_SkyPrecomputedDirectionsBuffer.name = "APV_SkyPrecomputedDirections";
                s_SkyPrecomputedDirectionsBuffer.SetData(dirs);
            }

            if (s_EmptyUint3Buffer == null || !s_EmptyUint3Buffer.IsValid())
            {
                var zero = new uint3[1] { new uint3(0xFFFFFFFFu, 0u, 0u) };
                s_EmptyUint3Buffer = new ComputeBuffer(1, sizeof(uint) * 3, ComputeBufferType.Structured);
                s_EmptyUint3Buffer.name = "APV_EmptyFallbackBuffer";
                s_EmptyUint3Buffer.SetData(zero);
            }
        }

        internal static void Cleanup()
        {
            if (s_RefCount > 0)
                s_RefCount--;
            if (s_RefCount > 0)
                return;

            CoreUtils.SafeRelease(s_AntiLeakDataBuffer);
            s_AntiLeakDataBuffer = null;
            CoreUtils.SafeRelease(s_SkyPrecomputedDirectionsBuffer);
            s_SkyPrecomputedDirectionsBuffer = null;
            CoreUtils.SafeRelease(s_EmptyUint3Buffer);
            s_EmptyUint3Buffer = null;
        }
    }
}
