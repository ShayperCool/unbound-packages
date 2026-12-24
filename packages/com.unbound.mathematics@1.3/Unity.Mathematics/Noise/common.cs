// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
// Standard published gradient/simplex/cellular procedural noise primitives (Gustavson & McEwan).
using System.Runtime.CompilerServices;
using Unity.IL2CPP.CompilerServices;

namespace Unity.Mathematics
{
    [Il2CppEagerStaticClassConstruction]
    public static partial class noise
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static float mod289(float x) => x - math.floor(x * (1.0f / 289.0f)) * 289.0f;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static float2 mod289(float2 x) => x - math.floor(x * (1.0f / 289.0f)) * 289.0f;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static float3 mod289(float3 x) => x - math.floor(x * (1.0f / 289.0f)) * 289.0f;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static float4 mod289(float4 x) => x - math.floor(x * (1.0f / 289.0f)) * 289.0f;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static float3 mod7(float3 x) => x - math.floor(x * (1.0f / 7.0f)) * 7.0f;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static float4 mod7(float4 x) => x - math.floor(x * (1.0f / 7.0f)) * 7.0f;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static float permute(float x) => mod289((34.0f * x + 1.0f) * x);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static float3 permute(float3 x) => mod289((34.0f * x + 1.0f) * x);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static float4 permute(float4 x) => mod289((34.0f * x + 1.0f) * x);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static float taylorInvSqrt(float r) => 1.79284291400159f - 0.85373472095314f * r;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static float4 taylorInvSqrt(float4 r) => 1.79284291400159f - 0.85373472095314f * r;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static float2 fade(float2 t) => t * t * t * (t * (t * 6.0f - 15.0f) + 10.0f);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static float3 fade(float3 t) => t * t * t * (t * (t * 6.0f - 15.0f) + 10.0f);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static float4 fade(float4 t) => t * t * t * (t * (t * 6.0f - 15.0f) + 10.0f);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static float2 mod(float2 x, float2 y) => x - y * math.floor(x / y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static float3 mod(float3 x, float3 y) => x - y * math.floor(x / y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static float4 mod(float4 x, float4 y) => x - y * math.floor(x / y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static float4 grad4(float j, float4 ip)
        {
            float4 ones = new float4(1.0f, 1.0f, 1.0f, -1.0f);
            float4 p = default;
            p.xyz = math.floor(math.frac(new float3(j) * ip.xyz) * 7.0f) * ip.z - 1.0f;
            p.w = 1.5f - math.dot(math.abs(p.xyz), ones.xyz);
            float4 s = new float4(math.step(p, new float4(0.0f)));
            p.xyz = p.xyz + (s.xyz * 2.0f - 1.0f) * s.www;
            return p;
        }
    }
}
