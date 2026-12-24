// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
// Auto-generated from deterministic API contract.

using System.Runtime.CompilerServices;

namespace Unity.Mathematics
{
    public static partial class math
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 abs(double2 x) => new double2(abs(x.x), abs(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 abs(double3 x) => new double3(abs(x.x), abs(x.y), abs(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 abs(double4 x) => new double4(abs(x.x), abs(x.y), abs(x.z), abs(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 abs(float2 x) => new float2(abs(x.x), abs(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 abs(float3 x) => new float3(abs(x.x), abs(x.y), abs(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 abs(float4 x) => new float4(abs(x.x), abs(x.y), abs(x.z), abs(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 abs(int2 x) => new int2(abs(x.x), abs(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3 abs(int3 x) => new int3(abs(x.x), abs(x.y), abs(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4 abs(int4 x) => new int4(abs(x.x), abs(x.y), abs(x.z), abs(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 acos(double2 x) => new double2(acos(x.x), acos(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 acos(double3 x) => new double3(acos(x.x), acos(x.y), acos(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 acos(double4 x) => new double4(acos(x.x), acos(x.y), acos(x.z), acos(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 acos(float2 x) => new float2(acos(x.x), acos(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 acos(float3 x) => new float3(acos(x.x), acos(x.y), acos(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 acos(float4 x) => new float4(acos(x.x), acos(x.y), acos(x.z), acos(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool all(bool2 x) => x.x && x.y;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool all(bool3 x) => x.x && x.y && x.z;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool all(bool4 x) => x.x && x.y && x.z && x.w;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool all(double2 x) => x.x != 0.0 && x.y != 0.0;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool all(double3 x) => x.x != 0.0 && x.y != 0.0 && x.z != 0.0;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool all(double4 x) => x.x != 0.0 && x.y != 0.0 && x.z != 0.0 && x.w != 0.0;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool all(float2 x) => x.x != 0.0f && x.y != 0.0f;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool all(float3 x) => x.x != 0.0f && x.y != 0.0f && x.z != 0.0f;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool all(float4 x) => x.x != 0.0f && x.y != 0.0f && x.z != 0.0f && x.w != 0.0f;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool all(int2 x) => x.x != 0 && x.y != 0;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool all(int3 x) => x.x != 0 && x.y != 0 && x.z != 0;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool all(int4 x) => x.x != 0 && x.y != 0 && x.z != 0 && x.w != 0;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool all(uint2 x) => x.x != 0u && x.y != 0u;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool all(uint3 x) => x.x != 0u && x.y != 0u && x.z != 0u;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool all(uint4 x) => x.x != 0u && x.y != 0u && x.z != 0u && x.w != 0u;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool any(bool2 x) => x.x || x.y;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool any(bool3 x) => x.x || x.y || x.z;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool any(bool4 x) => x.x || x.y || x.z || x.w;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool any(double2 x) => x.x != 0.0 || x.y != 0.0;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool any(double3 x) => x.x != 0.0 || x.y != 0.0 || x.z != 0.0;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool any(double4 x) => x.x != 0.0 || x.y != 0.0 || x.z != 0.0 || x.w != 0.0;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool any(float2 x) => x.x != 0.0f || x.y != 0.0f;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool any(float3 x) => x.x != 0.0f || x.y != 0.0f || x.z != 0.0f;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool any(float4 x) => x.x != 0.0f || x.y != 0.0f || x.z != 0.0f || x.w != 0.0f;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool any(int2 x) => x.x != 0 || x.y != 0;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool any(int3 x) => x.x != 0 || x.y != 0 || x.z != 0;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool any(int4 x) => x.x != 0 || x.y != 0 || x.z != 0 || x.w != 0;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool any(uint2 x) => x.x != 0u || x.y != 0u;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool any(uint3 x) => x.x != 0u || x.y != 0u || x.z != 0u;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool any(uint4 x) => x.x != 0u || x.y != 0u || x.z != 0u || x.w != 0u;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 asfloat(int2 x) => new float2(asfloat(x.x), asfloat(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 asfloat(int3 x) => new float3(asfloat(x.x), asfloat(x.y), asfloat(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 asfloat(int4 x) => new float4(asfloat(x.x), asfloat(x.y), asfloat(x.z), asfloat(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 asfloat(uint2 x) => new float2(asfloat(x.x), asfloat(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 asfloat(uint3 x) => new float3(asfloat(x.x), asfloat(x.y), asfloat(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 asfloat(uint4 x) => new float4(asfloat(x.x), asfloat(x.y), asfloat(x.z), asfloat(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 asin(double2 x) => new double2(asin(x.x), asin(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 asin(double3 x) => new double3(asin(x.x), asin(x.y), asin(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 asin(double4 x) => new double4(asin(x.x), asin(x.y), asin(x.z), asin(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 asin(float2 x) => new float2(asin(x.x), asin(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 asin(float3 x) => new float3(asin(x.x), asin(x.y), asin(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 asin(float4 x) => new float4(asin(x.x), asin(x.y), asin(x.z), asin(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 asint(float2 x) => new int2(asint(x.x), asint(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3 asint(float3 x) => new int3(asint(x.x), asint(x.y), asint(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4 asint(float4 x) => new int4(asint(x.x), asint(x.y), asint(x.z), asint(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 asint(uint2 x) => new int2(asint(x.x), asint(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3 asint(uint3 x) => new int3(asint(x.x), asint(x.y), asint(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4 asint(uint4 x) => new int4(asint(x.x), asint(x.y), asint(x.z), asint(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 asuint(float2 x) => new uint2(asuint(x.x), asuint(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 asuint(float3 x) => new uint3(asuint(x.x), asuint(x.y), asuint(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 asuint(float4 x) => new uint4(asuint(x.x), asuint(x.y), asuint(x.z), asuint(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 asuint(int2 x) => new uint2(asuint(x.x), asuint(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 asuint(int3 x) => new uint3(asuint(x.x), asuint(x.y), asuint(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 asuint(int4 x) => new uint4(asuint(x.x), asuint(x.y), asuint(x.z), asuint(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 atan2(double2 y, double2 x) => new double2(atan2(y.x, x.x), atan2(y.y, x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 atan2(double3 y, double3 x) => new double3(atan2(y.x, x.x), atan2(y.y, x.y), atan2(y.z, x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 atan2(double4 y, double4 x) => new double4(atan2(y.x, x.x), atan2(y.y, x.y), atan2(y.z, x.z), atan2(y.w, x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 atan2(float2 y, float2 x) => new float2(atan2(y.x, x.x), atan2(y.y, x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 atan2(float3 y, float3 x) => new float3(atan2(y.x, x.x), atan2(y.y, x.y), atan2(y.z, x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 atan2(float4 y, float4 x) => new float4(atan2(y.x, x.x), atan2(y.y, x.y), atan2(y.z, x.z), atan2(y.w, x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 atan(double2 x) => new double2(atan(x.x), atan(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 atan(double3 x) => new double3(atan(x.x), atan(x.y), atan(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 atan(double4 x) => new double4(atan(x.x), atan(x.y), atan(x.z), atan(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 atan(float2 x) => new float2(atan(x.x), atan(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 atan(float3 x) => new float3(atan(x.x), atan(x.y), atan(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 atan(float4 x) => new float4(atan(x.x), atan(x.y), atan(x.z), atan(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 ceil(double2 x) => new double2(ceil(x.x), ceil(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 ceil(double3 x) => new double3(ceil(x.x), ceil(x.y), ceil(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 ceil(double4 x) => new double4(ceil(x.x), ceil(x.y), ceil(x.z), ceil(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 ceil(float2 x) => new float2(ceil(x.x), ceil(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 ceil(float3 x) => new float3(ceil(x.x), ceil(x.y), ceil(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 ceil(float4 x) => new float4(ceil(x.x), ceil(x.y), ceil(x.z), ceil(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 ceillog2(int2 x) => new int2(ceillog2(x.x), ceillog2(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3 ceillog2(int3 x) => new int3(ceillog2(x.x), ceillog2(x.y), ceillog2(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4 ceillog2(int4 x) => new int4(ceillog2(x.x), ceillog2(x.y), ceillog2(x.z), ceillog2(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 ceillog2(uint2 x) => new int2(ceillog2(x.x), ceillog2(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3 ceillog2(uint3 x) => new int3(ceillog2(x.x), ceillog2(x.y), ceillog2(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4 ceillog2(uint4 x) => new int4(ceillog2(x.x), ceillog2(x.y), ceillog2(x.z), ceillog2(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 ceilpow2(int2 x) => new int2(ceilpow2(x.x), ceilpow2(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3 ceilpow2(int3 x) => new int3(ceilpow2(x.x), ceilpow2(x.y), ceilpow2(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4 ceilpow2(int4 x) => new int4(ceilpow2(x.x), ceilpow2(x.y), ceilpow2(x.z), ceilpow2(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 ceilpow2(uint2 x) => new uint2(ceilpow2(x.x), ceilpow2(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 ceilpow2(uint3 x) => new uint3(ceilpow2(x.x), ceilpow2(x.y), ceilpow2(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 ceilpow2(uint4 x) => new uint4(ceilpow2(x.x), ceilpow2(x.y), ceilpow2(x.z), ceilpow2(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 chgsign(float2 x, float2 y) => new float2(chgsign(x.x, y.x), chgsign(x.y, y.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 chgsign(float3 x, float3 y) => new float3(chgsign(x.x, y.x), chgsign(x.y, y.y), chgsign(x.z, y.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 chgsign(float4 x, float4 y) => new float4(chgsign(x.x, y.x), chgsign(x.y, y.y), chgsign(x.z, y.z), chgsign(x.w, y.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 clamp(double2 valueToClamp, double2 lowerBound, double2 upperBound) => new double2(clamp(valueToClamp.x, lowerBound.x, upperBound.x), clamp(valueToClamp.y, lowerBound.y, upperBound.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 clamp(double3 valueToClamp, double3 lowerBound, double3 upperBound) => new double3(clamp(valueToClamp.x, lowerBound.x, upperBound.x), clamp(valueToClamp.y, lowerBound.y, upperBound.y), clamp(valueToClamp.z, lowerBound.z, upperBound.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 clamp(double4 valueToClamp, double4 lowerBound, double4 upperBound) => new double4(clamp(valueToClamp.x, lowerBound.x, upperBound.x), clamp(valueToClamp.y, lowerBound.y, upperBound.y), clamp(valueToClamp.z, lowerBound.z, upperBound.z), clamp(valueToClamp.w, lowerBound.w, upperBound.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 clamp(float2 valueToClamp, float2 lowerBound, float2 upperBound) => new float2(clamp(valueToClamp.x, lowerBound.x, upperBound.x), clamp(valueToClamp.y, lowerBound.y, upperBound.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 clamp(float3 valueToClamp, float3 lowerBound, float3 upperBound) => new float3(clamp(valueToClamp.x, lowerBound.x, upperBound.x), clamp(valueToClamp.y, lowerBound.y, upperBound.y), clamp(valueToClamp.z, lowerBound.z, upperBound.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 clamp(float4 valueToClamp, float4 lowerBound, float4 upperBound) => new float4(clamp(valueToClamp.x, lowerBound.x, upperBound.x), clamp(valueToClamp.y, lowerBound.y, upperBound.y), clamp(valueToClamp.z, lowerBound.z, upperBound.z), clamp(valueToClamp.w, lowerBound.w, upperBound.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 clamp(int2 valueToClamp, int2 lowerBound, int2 upperBound) => new int2(clamp(valueToClamp.x, lowerBound.x, upperBound.x), clamp(valueToClamp.y, lowerBound.y, upperBound.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3 clamp(int3 valueToClamp, int3 lowerBound, int3 upperBound) => new int3(clamp(valueToClamp.x, lowerBound.x, upperBound.x), clamp(valueToClamp.y, lowerBound.y, upperBound.y), clamp(valueToClamp.z, lowerBound.z, upperBound.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4 clamp(int4 valueToClamp, int4 lowerBound, int4 upperBound) => new int4(clamp(valueToClamp.x, lowerBound.x, upperBound.x), clamp(valueToClamp.y, lowerBound.y, upperBound.y), clamp(valueToClamp.z, lowerBound.z, upperBound.z), clamp(valueToClamp.w, lowerBound.w, upperBound.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 clamp(uint2 valueToClamp, uint2 lowerBound, uint2 upperBound) => new uint2(clamp(valueToClamp.x, lowerBound.x, upperBound.x), clamp(valueToClamp.y, lowerBound.y, upperBound.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 clamp(uint3 valueToClamp, uint3 lowerBound, uint3 upperBound) => new uint3(clamp(valueToClamp.x, lowerBound.x, upperBound.x), clamp(valueToClamp.y, lowerBound.y, upperBound.y), clamp(valueToClamp.z, lowerBound.z, upperBound.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 clamp(uint4 valueToClamp, uint4 lowerBound, uint4 upperBound) => new uint4(clamp(valueToClamp.x, lowerBound.x, upperBound.x), clamp(valueToClamp.y, lowerBound.y, upperBound.y), clamp(valueToClamp.z, lowerBound.z, upperBound.z), clamp(valueToClamp.w, lowerBound.w, upperBound.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double cmax(double2 x) => max(x.x, x.y);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double cmax(double3 x) => max(max(x.x, x.y), x.z);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double cmax(double4 x) => max(max(max(x.x, x.y), x.z), x.w);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float cmax(float2 x) => max(x.x, x.y);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float cmax(float3 x) => max(max(x.x, x.y), x.z);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float cmax(float4 x) => max(max(max(x.x, x.y), x.z), x.w);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int cmax(int2 x) => max(x.x, x.y);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int cmax(int3 x) => max(max(x.x, x.y), x.z);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int cmax(int4 x) => max(max(max(x.x, x.y), x.z), x.w);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint cmax(uint2 x) => max(x.x, x.y);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint cmax(uint3 x) => max(max(x.x, x.y), x.z);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint cmax(uint4 x) => max(max(max(x.x, x.y), x.z), x.w);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double cmin(double2 x) => min(x.x, x.y);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double cmin(double3 x) => min(min(x.x, x.y), x.z);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double cmin(double4 x) => min(min(min(x.x, x.y), x.z), x.w);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float cmin(float2 x) => min(x.x, x.y);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float cmin(float3 x) => min(min(x.x, x.y), x.z);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float cmin(float4 x) => min(min(min(x.x, x.y), x.z), x.w);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int cmin(int2 x) => min(x.x, x.y);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int cmin(int3 x) => min(min(x.x, x.y), x.z);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int cmin(int4 x) => min(min(min(x.x, x.y), x.z), x.w);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint cmin(uint2 x) => min(x.x, x.y);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint cmin(uint3 x) => min(min(x.x, x.y), x.z);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint cmin(uint4 x) => min(min(min(x.x, x.y), x.z), x.w);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 cos(double2 x) => new double2(cos(x.x), cos(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 cos(double3 x) => new double3(cos(x.x), cos(x.y), cos(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 cos(double4 x) => new double4(cos(x.x), cos(x.y), cos(x.z), cos(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 cos(float2 x) => new float2(cos(x.x), cos(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 cos(float3 x) => new float3(cos(x.x), cos(x.y), cos(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 cos(float4 x) => new float4(cos(x.x), cos(x.y), cos(x.z), cos(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 cosh(double2 x) => new double2(cosh(x.x), cosh(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 cosh(double3 x) => new double3(cosh(x.x), cosh(x.y), cosh(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 cosh(double4 x) => new double4(cosh(x.x), cosh(x.y), cosh(x.z), cosh(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 cosh(float2 x) => new float2(cosh(x.x), cosh(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 cosh(float3 x) => new float3(cosh(x.x), cosh(x.y), cosh(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 cosh(float4 x) => new float4(cosh(x.x), cosh(x.y), cosh(x.z), cosh(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 countbits(int2 x) => new int2(countbits(x.x), countbits(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3 countbits(int3 x) => new int3(countbits(x.x), countbits(x.y), countbits(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4 countbits(int4 x) => new int4(countbits(x.x), countbits(x.y), countbits(x.z), countbits(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 countbits(uint2 x) => new int2(countbits(x.x), countbits(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3 countbits(uint3 x) => new int3(countbits(x.x), countbits(x.y), countbits(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4 countbits(uint4 x) => new int4(countbits(x.x), countbits(x.y), countbits(x.z), countbits(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 cross(double3 x, double3 y) => (x * y.yzx - x.yzx * y).yzx;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 cross(float3 x, float3 y) => (x * y.yzx - x.yzx * y).yzx;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double csum(double2 x) => x.x + x.y;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double csum(double3 x) => x.x + x.y + x.z;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double csum(double4 x) => x.x + x.y + x.z + x.w;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float csum(float2 x) => x.x + x.y;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float csum(float3 x) => x.x + x.y + x.z;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float csum(float4 x) => x.x + x.y + x.z + x.w;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int csum(int2 x) => x.x + x.y;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int csum(int3 x) => x.x + x.y + x.z;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int csum(int4 x) => x.x + x.y + x.z + x.w;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint csum(uint2 x) => x.x + x.y;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint csum(uint3 x) => x.x + x.y + x.z;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint csum(uint4 x) => x.x + x.y + x.z + x.w;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 degrees(double2 x) => new double2(degrees(x.x), degrees(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 degrees(double3 x) => new double3(degrees(x.x), degrees(x.y), degrees(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 degrees(double4 x) => new double4(degrees(x.x), degrees(x.y), degrees(x.z), degrees(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 degrees(float2 x) => new float2(degrees(x.x), degrees(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 degrees(float3 x) => new float3(degrees(x.x), degrees(x.y), degrees(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 degrees(float4 x) => new float4(degrees(x.x), degrees(x.y), degrees(x.z), degrees(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double distance(double x, double y) => length(y - x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float distance(float x, float y) => length(y - x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double distance(double2 x, double2 y) => length(y - x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double distance(double3 x, double3 y) => length(y - x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double distance(double4 x, double4 y) => length(y - x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float distance(float2 x, float2 y) => length(y - x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float distance(float3 x, float3 y) => length(y - x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float distance(float4 x, float4 y) => length(y - x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double distancesq(double x, double y) => lengthsq(y - x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float distancesq(float x, float y) => lengthsq(y - x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double distancesq(double2 x, double2 y) => lengthsq(y - x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double distancesq(double3 x, double3 y) => lengthsq(y - x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double distancesq(double4 x, double4 y) => lengthsq(y - x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float distancesq(float2 x, float2 y) => lengthsq(y - x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float distancesq(float3 x, float3 y) => lengthsq(y - x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float distancesq(float4 x, float4 y) => lengthsq(y - x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double dot(double x, double y) => x * y;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int dot(int x, int y) => x * y;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float dot(float x, float y) => x * y;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint dot(uint x, uint y) => x * y;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double dot(double2 x, double2 y) => x.x * y.x + x.y * y.y;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double dot(double3 x, double3 y) => x.x * y.x + x.y * y.y + x.z * y.z;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double dot(double4 x, double4 y) => x.x * y.x + x.y * y.y + x.z * y.z + x.w * y.w;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float dot(float2 x, float2 y) => x.x * y.x + x.y * y.y;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float dot(float3 x, float3 y) => x.x * y.x + x.y * y.y + x.z * y.z;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float dot(float4 x, float4 y) => x.x * y.x + x.y * y.y + x.z * y.z + x.w * y.w;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int dot(int2 x, int2 y) => x.x * y.x + x.y * y.y;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int dot(int3 x, int3 y) => x.x * y.x + x.y * y.y + x.z * y.z;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int dot(int4 x, int4 y) => x.x * y.x + x.y * y.y + x.z * y.z + x.w * y.w;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint dot(uint2 x, uint2 y) => x.x * y.x + x.y * y.y;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint dot(uint3 x, uint3 y) => x.x * y.x + x.y * y.y + x.z * y.z;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint dot(uint4 x, uint4 y) => x.x * y.x + x.y * y.y + x.z * y.z + x.w * y.w;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 exp10(double2 x) => new double2(exp10(x.x), exp10(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 exp10(double3 x) => new double3(exp10(x.x), exp10(x.y), exp10(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 exp10(double4 x) => new double4(exp10(x.x), exp10(x.y), exp10(x.z), exp10(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 exp10(float2 x) => new float2(exp10(x.x), exp10(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 exp10(float3 x) => new float3(exp10(x.x), exp10(x.y), exp10(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 exp10(float4 x) => new float4(exp10(x.x), exp10(x.y), exp10(x.z), exp10(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 exp2(double2 x) => new double2(exp2(x.x), exp2(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 exp2(double3 x) => new double3(exp2(x.x), exp2(x.y), exp2(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 exp2(double4 x) => new double4(exp2(x.x), exp2(x.y), exp2(x.z), exp2(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 exp2(float2 x) => new float2(exp2(x.x), exp2(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 exp2(float3 x) => new float3(exp2(x.x), exp2(x.y), exp2(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 exp2(float4 x) => new float4(exp2(x.x), exp2(x.y), exp2(x.z), exp2(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 exp(double2 x) => new double2(exp(x.x), exp(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 exp(double3 x) => new double3(exp(x.x), exp(x.y), exp(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 exp(double4 x) => new double4(exp(x.x), exp(x.y), exp(x.z), exp(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 exp(float2 x) => new float2(exp(x.x), exp(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 exp(float3 x) => new float3(exp(x.x), exp(x.y), exp(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 exp(float4 x) => new float4(exp(x.x), exp(x.y), exp(x.z), exp(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 f16tof32(uint2 x) => new float2(f16tof32(x.x), f16tof32(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 f16tof32(uint3 x) => new float3(f16tof32(x.x), f16tof32(x.y), f16tof32(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 f16tof32(uint4 x) => new float4(f16tof32(x.x), f16tof32(x.y), f16tof32(x.z), f16tof32(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 f32tof16(float2 x) => new uint2(f32tof16(x.x), f32tof16(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 f32tof16(float3 x) => new uint3(f32tof16(x.x), f32tof16(x.y), f32tof16(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 f32tof16(float4 x) => new uint4(f32tof16(x.x), f32tof16(x.y), f32tof16(x.z), f32tof16(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 faceforward(double2 n, double2 i, double2 ng) => select(-n, n, dot(ng, i) < 0.0);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 faceforward(double3 n, double3 i, double3 ng) => select(-n, n, dot(ng, i) < 0.0);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 faceforward(double4 n, double4 i, double4 ng) => select(-n, n, dot(ng, i) < 0.0);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 faceforward(float2 n, float2 i, float2 ng) => select(-n, n, dot(ng, i) < 0.0f);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 faceforward(float3 n, float3 i, float3 ng) => select(-n, n, dot(ng, i) < 0.0f);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 faceforward(float4 n, float4 i, float4 ng) => select(-n, n, dot(ng, i) < 0.0f);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 floor(double2 x) => new double2(floor(x.x), floor(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 floor(double3 x) => new double3(floor(x.x), floor(x.y), floor(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 floor(double4 x) => new double4(floor(x.x), floor(x.y), floor(x.z), floor(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 floor(float2 x) => new float2(floor(x.x), floor(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 floor(float3 x) => new float3(floor(x.x), floor(x.y), floor(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 floor(float4 x) => new float4(floor(x.x), floor(x.y), floor(x.z), floor(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 floorlog2(int2 x) => new int2(floorlog2(x.x), floorlog2(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3 floorlog2(int3 x) => new int3(floorlog2(x.x), floorlog2(x.y), floorlog2(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4 floorlog2(int4 x) => new int4(floorlog2(x.x), floorlog2(x.y), floorlog2(x.z), floorlog2(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 floorlog2(uint2 x) => new int2(floorlog2(x.x), floorlog2(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3 floorlog2(uint3 x) => new int3(floorlog2(x.x), floorlog2(x.y), floorlog2(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4 floorlog2(uint4 x) => new int4(floorlog2(x.x), floorlog2(x.y), floorlog2(x.z), floorlog2(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 fmod(double2 x, double2 y) => new double2(fmod(x.x, y.x), fmod(x.y, y.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 fmod(double3 x, double3 y) => new double3(fmod(x.x, y.x), fmod(x.y, y.y), fmod(x.z, y.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 fmod(double4 x, double4 y) => new double4(fmod(x.x, y.x), fmod(x.y, y.y), fmod(x.z, y.z), fmod(x.w, y.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 fmod(float2 x, float2 y) => new float2(fmod(x.x, y.x), fmod(x.y, y.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 fmod(float3 x, float3 y) => new float3(fmod(x.x, y.x), fmod(x.y, y.y), fmod(x.z, y.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 fmod(float4 x, float4 y) => new float4(fmod(x.x, y.x), fmod(x.y, y.y), fmod(x.z, y.z), fmod(x.w, y.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 frac(double2 x) => new double2(frac(x.x), frac(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 frac(double3 x) => new double3(frac(x.x), frac(x.y), frac(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 frac(double4 x) => new double4(frac(x.x), frac(x.y), frac(x.z), frac(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 frac(float2 x) => new float2(frac(x.x), frac(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 frac(float3 x) => new float3(frac(x.x), frac(x.y), frac(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 frac(float4 x) => new float4(frac(x.x), frac(x.y), frac(x.z), frac(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(bool2 v) => fold_to_uint(unchecked((v.x ? 0x6E624EB7u : 0x91475DF7u) + (v.y ? 0x7383ED49u : 0x55E84827u)));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(bool2x2 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(bool2x3 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + hash(v.c2) * 0xFAAF07DDu + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(bool2x4 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + hash(v.c2) * 0xFAAF07DDu + hash(v.c3) * 0x6E2BF6A9u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(bool3 v) => fold_to_uint(unchecked((v.x ? 0x6E624EB7u : 0x91475DF7u) + (v.y ? 0x7383ED49u : 0x55E84827u) + (v.z ? 0xDD49C23Bu : 0x90A285BBu)));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(bool3x2 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(bool3x3 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + hash(v.c2) * 0xFAAF07DDu + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(bool3x4 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + hash(v.c2) * 0xFAAF07DDu + hash(v.c3) * 0x6E2BF6A9u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(bool4 v) => fold_to_uint(unchecked((v.x ? 0x6E624EB7u : 0x91475DF7u) + (v.y ? 0x7383ED49u : 0x55E84827u) + (v.z ? 0xDD49C23Bu : 0x90A285BBu) + (v.w ? 0xEBD0D005u : 0x5D19E1D5u)));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(bool4x2 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(bool4x3 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + hash(v.c2) * 0xFAAF07DDu + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(bool4x4 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + hash(v.c2) * 0xFAAF07DDu + hash(v.c3) * 0x6E2BF6A9u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(double2 v) => fold_to_uint(unchecked(fold_double(v.x) * 0x6E624EB7u + fold_double(v.y) * 0x7383ED49u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(double2x2 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(double2x3 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + hash(v.c2) * 0xFAAF07DDu + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(double2x4 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + hash(v.c2) * 0xFAAF07DDu + hash(v.c3) * 0x6E2BF6A9u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(double3 v) => fold_to_uint(unchecked(fold_double(v.x) * 0x6E624EB7u + fold_double(v.y) * 0x7383ED49u + fold_double(v.z) * 0xDD49C23Bu + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(double3x2 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(double3x3 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + hash(v.c2) * 0xFAAF07DDu + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(double3x4 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + hash(v.c2) * 0xFAAF07DDu + hash(v.c3) * 0x6E2BF6A9u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(double4 v) => fold_to_uint(unchecked(fold_double(v.x) * 0x6E624EB7u + fold_double(v.y) * 0x7383ED49u + fold_double(v.z) * 0xDD49C23Bu + fold_double(v.w) * 0xEBD0D005u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(double4x2 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(double4x3 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + hash(v.c2) * 0xFAAF07DDu + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(double4x4 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + hash(v.c2) * 0xFAAF07DDu + hash(v.c3) * 0x6E2BF6A9u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(float2 v) => fold_to_uint(unchecked(asuint(v.x) * 0x6E624EB7u + asuint(v.y) * 0x7383ED49u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(float2x2 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(float2x3 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + hash(v.c2) * 0xFAAF07DDu + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(float2x4 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + hash(v.c2) * 0xFAAF07DDu + hash(v.c3) * 0x6E2BF6A9u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(float3 v) => fold_to_uint(unchecked(asuint(v.x) * 0x6E624EB7u + asuint(v.y) * 0x7383ED49u + asuint(v.z) * 0xDD49C23Bu + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(float3x2 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(float3x3 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + hash(v.c2) * 0xFAAF07DDu + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(float3x4 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + hash(v.c2) * 0xFAAF07DDu + hash(v.c3) * 0x6E2BF6A9u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(float4 v) => fold_to_uint(unchecked(asuint(v.x) * 0x6E624EB7u + asuint(v.y) * 0x7383ED49u + asuint(v.z) * 0xDD49C23Bu + asuint(v.w) * 0xEBD0D005u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(float4x2 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(float4x3 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + hash(v.c2) * 0xFAAF07DDu + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(float4x4 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + hash(v.c2) * 0xFAAF07DDu + hash(v.c3) * 0x6E2BF6A9u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(half2 v) => fold_to_uint(unchecked((uint)v.x.value * 0x6E624EB7u + (uint)v.y.value * 0x7383ED49u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(half3 v) => fold_to_uint(unchecked((uint)v.x.value * 0x6E624EB7u + (uint)v.y.value * 0x7383ED49u + (uint)v.z.value * 0xDD49C23Bu + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(half4 v) => fold_to_uint(unchecked((uint)v.x.value * 0x6E624EB7u + (uint)v.y.value * 0x7383ED49u + (uint)v.z.value * 0xDD49C23Bu + (uint)v.w.value * 0xEBD0D005u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(int2 v) => fold_to_uint(unchecked((uint)v.x * 0x6E624EB7u + (uint)v.y * 0x7383ED49u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(int2x2 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(int2x3 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + hash(v.c2) * 0xFAAF07DDu + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(int2x4 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + hash(v.c2) * 0xFAAF07DDu + hash(v.c3) * 0x6E2BF6A9u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(int3 v) => fold_to_uint(unchecked((uint)v.x * 0x6E624EB7u + (uint)v.y * 0x7383ED49u + (uint)v.z * 0xDD49C23Bu + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(int3x2 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(int3x3 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + hash(v.c2) * 0xFAAF07DDu + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(int3x4 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + hash(v.c2) * 0xFAAF07DDu + hash(v.c3) * 0x6E2BF6A9u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(int4 v) => fold_to_uint(unchecked((uint)v.x * 0x6E624EB7u + (uint)v.y * 0x7383ED49u + (uint)v.z * 0xDD49C23Bu + (uint)v.w * 0xEBD0D005u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(int4x2 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(int4x3 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + hash(v.c2) * 0xFAAF07DDu + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(int4x4 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + hash(v.c2) * 0xFAAF07DDu + hash(v.c3) * 0x6E2BF6A9u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(uint2 v) => fold_to_uint(unchecked(v.x * 0x6E624EB7u + v.y * 0x7383ED49u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(uint2x2 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(uint2x3 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + hash(v.c2) * 0xFAAF07DDu + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(uint2x4 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + hash(v.c2) * 0xFAAF07DDu + hash(v.c3) * 0x6E2BF6A9u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(uint3 v) => fold_to_uint(unchecked(v.x * 0x6E624EB7u + v.y * 0x7383ED49u + v.z * 0xDD49C23Bu + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(uint3x2 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(uint3x3 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + hash(v.c2) * 0xFAAF07DDu + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(uint3x4 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + hash(v.c2) * 0xFAAF07DDu + hash(v.c3) * 0x6E2BF6A9u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(uint4 v) => fold_to_uint(unchecked(v.x * 0x6E624EB7u + v.y * 0x7383ED49u + v.z * 0xDD49C23Bu + v.w * 0xEBD0D005u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(uint4x2 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(uint4x3 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + hash(v.c2) * 0xFAAF07DDu + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(uint4x4 v) => fold_to_uint(unchecked(hash(v.c0) * 0x6E624EB7u + hash(v.c1) * 0x91475DF7u + hash(v.c2) * 0xFAAF07DDu + hash(v.c3) * 0x6E2BF6A9u + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 hashwide(bool2 v) { uint h = unchecked((v.x ? 0x6E624EB7u : 0x91475DF7u) * 0x6E624EB7u + (v.y ? 0x7383ED49u : 0x55E84827u) * 0x7383ED49u + 0x9E3779B9u); return fold_to_uint2(new uint2(unchecked((h ^ ((v.x ? 0x6E624EB7u : 0x91475DF7u) * 0x91475DF7u + 0xFAAF07DDu))), unchecked((h ^ ((v.y ? 0x7383ED49u : 0x55E84827u) * 0x55E84827u + 0x625C45BDu))))); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 hashwide(bool2x2 v) => fold_to_uint2(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 hashwide(bool2x3 v) => fold_to_uint2(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hashwide(v.c2) * 0xFAAF07DDu + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 hashwide(bool2x4 v) => fold_to_uint2(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hashwide(v.c2) * 0xFAAF07DDu + hashwide(v.c3) * 0x6E2BF6A9u + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 hashwide(bool3 v) { uint h = unchecked((v.x ? 0x6E624EB7u : 0x91475DF7u) * 0x6E624EB7u + (v.y ? 0x7383ED49u : 0x55E84827u) * 0x7383ED49u + (v.z ? 0xDD49C23Bu : 0x90A285BBu) * 0xDD49C23Bu + 0x9E3779B9u); return fold_to_uint3(new uint3(unchecked((h ^ ((v.x ? 0x6E624EB7u : 0x91475DF7u) * 0x91475DF7u + 0xFAAF07DDu))), unchecked((h ^ ((v.y ? 0x7383ED49u : 0x55E84827u) * 0x55E84827u + 0x625C45BDu))), unchecked((h ^ ((v.z ? 0xDD49C23Bu : 0x90A285BBu) * 0x90A285BBu + 0xC9F27FCBu))))); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 hashwide(bool3x2 v) => fold_to_uint3(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 hashwide(bool3x3 v) => fold_to_uint3(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hashwide(v.c2) * 0xFAAF07DDu + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 hashwide(bool3x4 v) => fold_to_uint3(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hashwide(v.c2) * 0xFAAF07DDu + hashwide(v.c3) * 0x6E2BF6A9u + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 hashwide(bool4 v) { uint h = unchecked((v.x ? 0x6E624EB7u : 0x91475DF7u) * 0x6E624EB7u + (v.y ? 0x7383ED49u : 0x55E84827u) * 0x7383ED49u + (v.z ? 0xDD49C23Bu : 0x90A285BBu) * 0xDD49C23Bu + (v.w ? 0xEBD0D005u : 0x5D19E1D5u) * 0xEBD0D005u + 0x9E3779B9u); return fold_to_uint4(new uint4(unchecked((h ^ ((v.x ? 0x6E624EB7u : 0x91475DF7u) * 0x91475DF7u + 0xFAAF07DDu))), unchecked((h ^ ((v.y ? 0x7383ED49u : 0x55E84827u) * 0x55E84827u + 0x625C45BDu))), unchecked((h ^ ((v.z ? 0xDD49C23Bu : 0x90A285BBu) * 0x90A285BBu + 0xC9F27FCBu))), unchecked((h ^ ((v.w ? 0xEBD0D005u : 0x5D19E1D5u) * 0x5D19E1D5u + 0x6D2523B1u))))); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 hashwide(bool4x2 v) => fold_to_uint4(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 hashwide(bool4x3 v) => fold_to_uint4(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hashwide(v.c2) * 0xFAAF07DDu + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 hashwide(bool4x4 v) => fold_to_uint4(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hashwide(v.c2) * 0xFAAF07DDu + hashwide(v.c3) * 0x6E2BF6A9u + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 hashwide(double2 v) { uint h = unchecked(fold_double(v.x) * 0x6E624EB7u + fold_double(v.y) * 0x7383ED49u + 0x9E3779B9u); return fold_to_uint2(new uint2(unchecked((h ^ (fold_double(v.x) * 0x91475DF7u + 0xFAAF07DDu))), unchecked((h ^ (fold_double(v.y) * 0x55E84827u + 0x625C45BDu))))); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 hashwide(double2x2 v) => fold_to_uint2(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 hashwide(double2x3 v) => fold_to_uint2(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hashwide(v.c2) * 0xFAAF07DDu + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 hashwide(double2x4 v) => fold_to_uint2(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hashwide(v.c2) * 0xFAAF07DDu + hashwide(v.c3) * 0x6E2BF6A9u + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 hashwide(double3 v) { uint h = unchecked(fold_double(v.x) * 0x6E624EB7u + fold_double(v.y) * 0x7383ED49u + fold_double(v.z) * 0xDD49C23Bu + 0x9E3779B9u); return fold_to_uint3(new uint3(unchecked((h ^ (fold_double(v.x) * 0x91475DF7u + 0xFAAF07DDu))), unchecked((h ^ (fold_double(v.y) * 0x55E84827u + 0x625C45BDu))), unchecked((h ^ (fold_double(v.z) * 0x90A285BBu + 0xC9F27FCBu))))); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 hashwide(double3x2 v) => fold_to_uint3(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 hashwide(double3x3 v) => fold_to_uint3(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hashwide(v.c2) * 0xFAAF07DDu + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 hashwide(double3x4 v) => fold_to_uint3(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hashwide(v.c2) * 0xFAAF07DDu + hashwide(v.c3) * 0x6E2BF6A9u + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 hashwide(double4 v) { uint h = unchecked(fold_double(v.x) * 0x6E624EB7u + fold_double(v.y) * 0x7383ED49u + fold_double(v.z) * 0xDD49C23Bu + fold_double(v.w) * 0xEBD0D005u + 0x9E3779B9u); return fold_to_uint4(new uint4(unchecked((h ^ (fold_double(v.x) * 0x91475DF7u + 0xFAAF07DDu))), unchecked((h ^ (fold_double(v.y) * 0x55E84827u + 0x625C45BDu))), unchecked((h ^ (fold_double(v.z) * 0x90A285BBu + 0xC9F27FCBu))), unchecked((h ^ (fold_double(v.w) * 0x5D19E1D5u + 0x6D2523B1u))))); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 hashwide(double4x2 v) => fold_to_uint4(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 hashwide(double4x3 v) => fold_to_uint4(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hashwide(v.c2) * 0xFAAF07DDu + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 hashwide(double4x4 v) => fold_to_uint4(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hashwide(v.c2) * 0xFAAF07DDu + hashwide(v.c3) * 0x6E2BF6A9u + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 hashwide(float2 v) { uint h = unchecked(asuint(v.x) * 0x6E624EB7u + asuint(v.y) * 0x7383ED49u + 0x9E3779B9u); return fold_to_uint2(new uint2(unchecked((h ^ (asuint(v.x) * 0x91475DF7u + 0xFAAF07DDu))), unchecked((h ^ (asuint(v.y) * 0x55E84827u + 0x625C45BDu))))); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 hashwide(float2x2 v) => fold_to_uint2(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 hashwide(float2x3 v) => fold_to_uint2(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hashwide(v.c2) * 0xFAAF07DDu + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 hashwide(float2x4 v) => fold_to_uint2(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hashwide(v.c2) * 0xFAAF07DDu + hashwide(v.c3) * 0x6E2BF6A9u + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 hashwide(float3 v) { uint h = unchecked(asuint(v.x) * 0x6E624EB7u + asuint(v.y) * 0x7383ED49u + asuint(v.z) * 0xDD49C23Bu + 0x9E3779B9u); return fold_to_uint3(new uint3(unchecked((h ^ (asuint(v.x) * 0x91475DF7u + 0xFAAF07DDu))), unchecked((h ^ (asuint(v.y) * 0x55E84827u + 0x625C45BDu))), unchecked((h ^ (asuint(v.z) * 0x90A285BBu + 0xC9F27FCBu))))); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 hashwide(float3x2 v) => fold_to_uint3(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 hashwide(float3x3 v) => fold_to_uint3(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hashwide(v.c2) * 0xFAAF07DDu + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 hashwide(float3x4 v) => fold_to_uint3(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hashwide(v.c2) * 0xFAAF07DDu + hashwide(v.c3) * 0x6E2BF6A9u + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 hashwide(float4 v) { uint h = unchecked(asuint(v.x) * 0x6E624EB7u + asuint(v.y) * 0x7383ED49u + asuint(v.z) * 0xDD49C23Bu + asuint(v.w) * 0xEBD0D005u + 0x9E3779B9u); return fold_to_uint4(new uint4(unchecked((h ^ (asuint(v.x) * 0x91475DF7u + 0xFAAF07DDu))), unchecked((h ^ (asuint(v.y) * 0x55E84827u + 0x625C45BDu))), unchecked((h ^ (asuint(v.z) * 0x90A285BBu + 0xC9F27FCBu))), unchecked((h ^ (asuint(v.w) * 0x5D19E1D5u + 0x6D2523B1u))))); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 hashwide(float4x2 v) => fold_to_uint4(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 hashwide(float4x3 v) => fold_to_uint4(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hashwide(v.c2) * 0xFAAF07DDu + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 hashwide(float4x4 v) => fold_to_uint4(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hashwide(v.c2) * 0xFAAF07DDu + hashwide(v.c3) * 0x6E2BF6A9u + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 hashwide(half2 v) { uint h = unchecked((uint)v.x.value * 0x6E624EB7u + (uint)v.y.value * 0x7383ED49u + 0x9E3779B9u); return fold_to_uint2(new uint2(unchecked((h ^ ((uint)v.x.value * 0x91475DF7u + 0xFAAF07DDu))), unchecked((h ^ ((uint)v.y.value * 0x55E84827u + 0x625C45BDu))))); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 hashwide(half3 v) { uint h = unchecked((uint)v.x.value * 0x6E624EB7u + (uint)v.y.value * 0x7383ED49u + (uint)v.z.value * 0xDD49C23Bu + 0x9E3779B9u); return fold_to_uint3(new uint3(unchecked((h ^ ((uint)v.x.value * 0x91475DF7u + 0xFAAF07DDu))), unchecked((h ^ ((uint)v.y.value * 0x55E84827u + 0x625C45BDu))), unchecked((h ^ ((uint)v.z.value * 0x90A285BBu + 0xC9F27FCBu))))); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 hashwide(half4 v) { uint h = unchecked((uint)v.x.value * 0x6E624EB7u + (uint)v.y.value * 0x7383ED49u + (uint)v.z.value * 0xDD49C23Bu + (uint)v.w.value * 0xEBD0D005u + 0x9E3779B9u); return fold_to_uint4(new uint4(unchecked((h ^ ((uint)v.x.value * 0x91475DF7u + 0xFAAF07DDu))), unchecked((h ^ ((uint)v.y.value * 0x55E84827u + 0x625C45BDu))), unchecked((h ^ ((uint)v.z.value * 0x90A285BBu + 0xC9F27FCBu))), unchecked((h ^ ((uint)v.w.value * 0x5D19E1D5u + 0x6D2523B1u))))); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 hashwide(int2 v) { uint h = unchecked((uint)v.x * 0x6E624EB7u + (uint)v.y * 0x7383ED49u + 0x9E3779B9u); return fold_to_uint2(new uint2(unchecked((h ^ ((uint)v.x * 0x91475DF7u + 0xFAAF07DDu))), unchecked((h ^ ((uint)v.y * 0x55E84827u + 0x625C45BDu))))); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 hashwide(int2x2 v) => fold_to_uint2(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 hashwide(int2x3 v) => fold_to_uint2(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hashwide(v.c2) * 0xFAAF07DDu + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 hashwide(int2x4 v) => fold_to_uint2(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hashwide(v.c2) * 0xFAAF07DDu + hashwide(v.c3) * 0x6E2BF6A9u + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 hashwide(int3 v) { uint h = unchecked((uint)v.x * 0x6E624EB7u + (uint)v.y * 0x7383ED49u + (uint)v.z * 0xDD49C23Bu + 0x9E3779B9u); return fold_to_uint3(new uint3(unchecked((h ^ ((uint)v.x * 0x91475DF7u + 0xFAAF07DDu))), unchecked((h ^ ((uint)v.y * 0x55E84827u + 0x625C45BDu))), unchecked((h ^ ((uint)v.z * 0x90A285BBu + 0xC9F27FCBu))))); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 hashwide(int3x2 v) => fold_to_uint3(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 hashwide(int3x3 v) => fold_to_uint3(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hashwide(v.c2) * 0xFAAF07DDu + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 hashwide(int3x4 v) => fold_to_uint3(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hashwide(v.c2) * 0xFAAF07DDu + hashwide(v.c3) * 0x6E2BF6A9u + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 hashwide(int4 v) { uint h = unchecked((uint)v.x * 0x6E624EB7u + (uint)v.y * 0x7383ED49u + (uint)v.z * 0xDD49C23Bu + (uint)v.w * 0xEBD0D005u + 0x9E3779B9u); return fold_to_uint4(new uint4(unchecked((h ^ ((uint)v.x * 0x91475DF7u + 0xFAAF07DDu))), unchecked((h ^ ((uint)v.y * 0x55E84827u + 0x625C45BDu))), unchecked((h ^ ((uint)v.z * 0x90A285BBu + 0xC9F27FCBu))), unchecked((h ^ ((uint)v.w * 0x5D19E1D5u + 0x6D2523B1u))))); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 hashwide(int4x2 v) => fold_to_uint4(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 hashwide(int4x3 v) => fold_to_uint4(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hashwide(v.c2) * 0xFAAF07DDu + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 hashwide(int4x4 v) => fold_to_uint4(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hashwide(v.c2) * 0xFAAF07DDu + hashwide(v.c3) * 0x6E2BF6A9u + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 hashwide(uint2 v) { uint h = unchecked(v.x * 0x6E624EB7u + v.y * 0x7383ED49u + 0x9E3779B9u); return fold_to_uint2(new uint2(unchecked((h ^ (v.x * 0x91475DF7u + 0xFAAF07DDu))), unchecked((h ^ (v.y * 0x55E84827u + 0x625C45BDu))))); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 hashwide(uint2x2 v) => fold_to_uint2(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 hashwide(uint2x3 v) => fold_to_uint2(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hashwide(v.c2) * 0xFAAF07DDu + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 hashwide(uint2x4 v) => fold_to_uint2(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hashwide(v.c2) * 0xFAAF07DDu + hashwide(v.c3) * 0x6E2BF6A9u + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 hashwide(uint3 v) { uint h = unchecked(v.x * 0x6E624EB7u + v.y * 0x7383ED49u + v.z * 0xDD49C23Bu + 0x9E3779B9u); return fold_to_uint3(new uint3(unchecked((h ^ (v.x * 0x91475DF7u + 0xFAAF07DDu))), unchecked((h ^ (v.y * 0x55E84827u + 0x625C45BDu))), unchecked((h ^ (v.z * 0x90A285BBu + 0xC9F27FCBu))))); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 hashwide(uint3x2 v) => fold_to_uint3(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 hashwide(uint3x3 v) => fold_to_uint3(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hashwide(v.c2) * 0xFAAF07DDu + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 hashwide(uint3x4 v) => fold_to_uint3(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hashwide(v.c2) * 0xFAAF07DDu + hashwide(v.c3) * 0x6E2BF6A9u + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 hashwide(uint4 v) { uint h = unchecked(v.x * 0x6E624EB7u + v.y * 0x7383ED49u + v.z * 0xDD49C23Bu + v.w * 0xEBD0D005u + 0x9E3779B9u); return fold_to_uint4(new uint4(unchecked((h ^ (v.x * 0x91475DF7u + 0xFAAF07DDu))), unchecked((h ^ (v.y * 0x55E84827u + 0x625C45BDu))), unchecked((h ^ (v.z * 0x90A285BBu + 0xC9F27FCBu))), unchecked((h ^ (v.w * 0x5D19E1D5u + 0x6D2523B1u))))); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 hashwide(uint4x2 v) => fold_to_uint4(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 hashwide(uint4x3 v) => fold_to_uint4(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hashwide(v.c2) * 0xFAAF07DDu + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 hashwide(uint4x4 v) => fold_to_uint4(unchecked(hashwide(v.c0) * 0x6E624EB7u + hashwide(v.c1) * 0x91475DF7u + hashwide(v.c2) * 0xFAAF07DDu + hashwide(v.c3) * 0x6E2BF6A9u + hash(v) + 0x9E3779B9u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 isfinite(double2 x) => new bool2(isfinite(x.x), isfinite(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3 isfinite(double3 x) => new bool3(isfinite(x.x), isfinite(x.y), isfinite(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4 isfinite(double4 x) => new bool4(isfinite(x.x), isfinite(x.y), isfinite(x.z), isfinite(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 isfinite(float2 x) => new bool2(isfinite(x.x), isfinite(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3 isfinite(float3 x) => new bool3(isfinite(x.x), isfinite(x.y), isfinite(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4 isfinite(float4 x) => new bool4(isfinite(x.x), isfinite(x.y), isfinite(x.z), isfinite(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 isinf(double2 x) => new bool2(isinf(x.x), isinf(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3 isinf(double3 x) => new bool3(isinf(x.x), isinf(x.y), isinf(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4 isinf(double4 x) => new bool4(isinf(x.x), isinf(x.y), isinf(x.z), isinf(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 isinf(float2 x) => new bool2(isinf(x.x), isinf(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3 isinf(float3 x) => new bool3(isinf(x.x), isinf(x.y), isinf(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4 isinf(float4 x) => new bool4(isinf(x.x), isinf(x.y), isinf(x.z), isinf(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 isnan(double2 x) => new bool2(isnan(x.x), isnan(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3 isnan(double3 x) => new bool3(isnan(x.x), isnan(x.y), isnan(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4 isnan(double4 x) => new bool4(isnan(x.x), isnan(x.y), isnan(x.z), isnan(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 isnan(float2 x) => new bool2(isnan(x.x), isnan(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3 isnan(float3 x) => new bool3(isnan(x.x), isnan(x.y), isnan(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4 isnan(float4 x) => new bool4(isnan(x.x), isnan(x.y), isnan(x.z), isnan(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 ispow2(int2 x) => new bool2(ispow2(x.x), ispow2(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3 ispow2(int3 x) => new bool3(ispow2(x.x), ispow2(x.y), ispow2(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4 ispow2(int4 x) => new bool4(ispow2(x.x), ispow2(x.y), ispow2(x.z), ispow2(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 ispow2(uint2 x) => new bool2(ispow2(x.x), ispow2(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3 ispow2(uint3 x) => new bool3(ispow2(x.x), ispow2(x.y), ispow2(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4 ispow2(uint4 x) => new bool4(ispow2(x.x), ispow2(x.y), ispow2(x.z), ispow2(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double length(double x) => abs(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float length(float x) => abs(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double length(double2 x) => sqrt(dot(x, x));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double length(double3 x) => sqrt(dot(x, x));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double length(double4 x) => sqrt(dot(x, x));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float length(float2 x) => sqrt(dot(x, x));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float length(float3 x) => sqrt(dot(x, x));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float length(float4 x) => sqrt(dot(x, x));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double lengthsq(double x) => x * x;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float lengthsq(float x) => x * x;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double lengthsq(double2 x) => dot(x, x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double lengthsq(double3 x) => dot(x, x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double lengthsq(double4 x) => dot(x, x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float lengthsq(float2 x) => dot(x, x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float lengthsq(float3 x) => dot(x, x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float lengthsq(float4 x) => dot(x, x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 lerp(double2 start, double2 end, double t) => new double2(lerp(start.x, end.x, t), lerp(start.y, end.y, t));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 lerp(double2 start, double2 end, double2 t) => new double2(lerp(start.x, end.x, t.x), lerp(start.y, end.y, t.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 lerp(double3 start, double3 end, double t) => new double3(lerp(start.x, end.x, t), lerp(start.y, end.y, t), lerp(start.z, end.z, t));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 lerp(double3 start, double3 end, double3 t) => new double3(lerp(start.x, end.x, t.x), lerp(start.y, end.y, t.y), lerp(start.z, end.z, t.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 lerp(double4 start, double4 end, double t) => new double4(lerp(start.x, end.x, t), lerp(start.y, end.y, t), lerp(start.z, end.z, t), lerp(start.w, end.w, t));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 lerp(double4 start, double4 end, double4 t) => new double4(lerp(start.x, end.x, t.x), lerp(start.y, end.y, t.y), lerp(start.z, end.z, t.z), lerp(start.w, end.w, t.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 lerp(float2 start, float2 end, float t) => new float2(lerp(start.x, end.x, t), lerp(start.y, end.y, t));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 lerp(float2 start, float2 end, float2 t) => new float2(lerp(start.x, end.x, t.x), lerp(start.y, end.y, t.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 lerp(float3 start, float3 end, float t) => new float3(lerp(start.x, end.x, t), lerp(start.y, end.y, t), lerp(start.z, end.z, t));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 lerp(float3 start, float3 end, float3 t) => new float3(lerp(start.x, end.x, t.x), lerp(start.y, end.y, t.y), lerp(start.z, end.z, t.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 lerp(float4 start, float4 end, float t) => new float4(lerp(start.x, end.x, t), lerp(start.y, end.y, t), lerp(start.z, end.z, t), lerp(start.w, end.w, t));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 lerp(float4 start, float4 end, float4 t) => new float4(lerp(start.x, end.x, t.x), lerp(start.y, end.y, t.y), lerp(start.z, end.z, t.z), lerp(start.w, end.w, t.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 log10(double2 x) => new double2(log10(x.x), log10(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 log10(double3 x) => new double3(log10(x.x), log10(x.y), log10(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 log10(double4 x) => new double4(log10(x.x), log10(x.y), log10(x.z), log10(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 log10(float2 x) => new float2(log10(x.x), log10(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 log10(float3 x) => new float3(log10(x.x), log10(x.y), log10(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 log10(float4 x) => new float4(log10(x.x), log10(x.y), log10(x.z), log10(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 log2(double2 x) => new double2(log2(x.x), log2(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 log2(double3 x) => new double3(log2(x.x), log2(x.y), log2(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 log2(double4 x) => new double4(log2(x.x), log2(x.y), log2(x.z), log2(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 log2(float2 x) => new float2(log2(x.x), log2(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 log2(float3 x) => new float3(log2(x.x), log2(x.y), log2(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 log2(float4 x) => new float4(log2(x.x), log2(x.y), log2(x.z), log2(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 log(double2 x) => new double2(log(x.x), log(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 log(double3 x) => new double3(log(x.x), log(x.y), log(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 log(double4 x) => new double4(log(x.x), log(x.y), log(x.z), log(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 log(float2 x) => new float2(log(x.x), log(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 log(float3 x) => new float3(log(x.x), log(x.y), log(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 log(float4 x) => new float4(log(x.x), log(x.y), log(x.z), log(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 lzcnt(int2 x) => new int2(lzcnt(x.x), lzcnt(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3 lzcnt(int3 x) => new int3(lzcnt(x.x), lzcnt(x.y), lzcnt(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4 lzcnt(int4 x) => new int4(lzcnt(x.x), lzcnt(x.y), lzcnt(x.z), lzcnt(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 lzcnt(uint2 x) => new int2(lzcnt(x.x), lzcnt(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3 lzcnt(uint3 x) => new int3(lzcnt(x.x), lzcnt(x.y), lzcnt(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4 lzcnt(uint4 x) => new int4(lzcnt(x.x), lzcnt(x.y), lzcnt(x.z), lzcnt(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 mad(double2 mulA, double2 mulB, double2 addC) => new double2(mad(mulA.x, mulB.x, addC.x), mad(mulA.y, mulB.y, addC.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 mad(double3 mulA, double3 mulB, double3 addC) => new double3(mad(mulA.x, mulB.x, addC.x), mad(mulA.y, mulB.y, addC.y), mad(mulA.z, mulB.z, addC.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 mad(double4 mulA, double4 mulB, double4 addC) => new double4(mad(mulA.x, mulB.x, addC.x), mad(mulA.y, mulB.y, addC.y), mad(mulA.z, mulB.z, addC.z), mad(mulA.w, mulB.w, addC.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 mad(float2 mulA, float2 mulB, float2 addC) => new float2(mad(mulA.x, mulB.x, addC.x), mad(mulA.y, mulB.y, addC.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 mad(float3 mulA, float3 mulB, float3 addC) => new float3(mad(mulA.x, mulB.x, addC.x), mad(mulA.y, mulB.y, addC.y), mad(mulA.z, mulB.z, addC.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 mad(float4 mulA, float4 mulB, float4 addC) => new float4(mad(mulA.x, mulB.x, addC.x), mad(mulA.y, mulB.y, addC.y), mad(mulA.z, mulB.z, addC.z), mad(mulA.w, mulB.w, addC.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 mad(int2 mulA, int2 mulB, int2 addC) => new int2(mad(mulA.x, mulB.x, addC.x), mad(mulA.y, mulB.y, addC.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3 mad(int3 mulA, int3 mulB, int3 addC) => new int3(mad(mulA.x, mulB.x, addC.x), mad(mulA.y, mulB.y, addC.y), mad(mulA.z, mulB.z, addC.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4 mad(int4 mulA, int4 mulB, int4 addC) => new int4(mad(mulA.x, mulB.x, addC.x), mad(mulA.y, mulB.y, addC.y), mad(mulA.z, mulB.z, addC.z), mad(mulA.w, mulB.w, addC.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 mad(uint2 mulA, uint2 mulB, uint2 addC) => new uint2(mad(mulA.x, mulB.x, addC.x), mad(mulA.y, mulB.y, addC.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 mad(uint3 mulA, uint3 mulB, uint3 addC) => new uint3(mad(mulA.x, mulB.x, addC.x), mad(mulA.y, mulB.y, addC.y), mad(mulA.z, mulB.z, addC.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 mad(uint4 mulA, uint4 mulB, uint4 addC) => new uint4(mad(mulA.x, mulB.x, addC.x), mad(mulA.y, mulB.y, addC.y), mad(mulA.z, mulB.z, addC.z), mad(mulA.w, mulB.w, addC.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 max(double2 x, double2 y) => new double2(max(x.x, y.x), max(x.y, y.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 max(double3 x, double3 y) => new double3(max(x.x, y.x), max(x.y, y.y), max(x.z, y.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 max(double4 x, double4 y) => new double4(max(x.x, y.x), max(x.y, y.y), max(x.z, y.z), max(x.w, y.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 max(float2 x, float2 y) => new float2(max(x.x, y.x), max(x.y, y.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 max(float3 x, float3 y) => new float3(max(x.x, y.x), max(x.y, y.y), max(x.z, y.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 max(float4 x, float4 y) => new float4(max(x.x, y.x), max(x.y, y.y), max(x.z, y.z), max(x.w, y.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 max(int2 x, int2 y) => new int2(max(x.x, y.x), max(x.y, y.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3 max(int3 x, int3 y) => new int3(max(x.x, y.x), max(x.y, y.y), max(x.z, y.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4 max(int4 x, int4 y) => new int4(max(x.x, y.x), max(x.y, y.y), max(x.z, y.z), max(x.w, y.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 max(uint2 x, uint2 y) => new uint2(max(x.x, y.x), max(x.y, y.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 max(uint3 x, uint3 y) => new uint3(max(x.x, y.x), max(x.y, y.y), max(x.z, y.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 max(uint4 x, uint4 y) => new uint4(max(x.x, y.x), max(x.y, y.y), max(x.z, y.z), max(x.w, y.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 min(double2 x, double2 y) => new double2(min(x.x, y.x), min(x.y, y.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 min(double3 x, double3 y) => new double3(min(x.x, y.x), min(x.y, y.y), min(x.z, y.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 min(double4 x, double4 y) => new double4(min(x.x, y.x), min(x.y, y.y), min(x.z, y.z), min(x.w, y.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 min(float2 x, float2 y) => new float2(min(x.x, y.x), min(x.y, y.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 min(float3 x, float3 y) => new float3(min(x.x, y.x), min(x.y, y.y), min(x.z, y.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 min(float4 x, float4 y) => new float4(min(x.x, y.x), min(x.y, y.y), min(x.z, y.z), min(x.w, y.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 min(int2 x, int2 y) => new int2(min(x.x, y.x), min(x.y, y.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3 min(int3 x, int3 y) => new int3(min(x.x, y.x), min(x.y, y.y), min(x.z, y.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4 min(int4 x, int4 y) => new int4(min(x.x, y.x), min(x.y, y.y), min(x.z, y.z), min(x.w, y.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 min(uint2 x, uint2 y) => new uint2(min(x.x, y.x), min(x.y, y.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 min(uint3 x, uint3 y) => new uint3(min(x.x, y.x), min(x.y, y.y), min(x.z, y.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 min(uint4 x, uint4 y) => new uint4(min(x.x, y.x), min(x.y, y.y), min(x.z, y.z), min(x.w, y.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 modf(double2 x, out double2 i) { i = trunc(x); return x - i; }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 modf(double3 x, out double3 i) { i = trunc(x); return x - i; }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 modf(double4 x, out double4 i) { i = trunc(x); return x - i; }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 modf(float2 x, out float2 i) { i = trunc(x); return x - i; }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 modf(float3 x, out float3 i) { i = trunc(x); return x - i; }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 modf(float4 x, out float4 i) { i = trunc(x); return x - i; }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 normalize(double2 x) => rsqrt(dot(x, x)) * x;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 normalize(double3 x) => rsqrt(dot(x, x)) * x;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 normalize(double4 x) => rsqrt(dot(x, x)) * x;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 normalize(float2 x) => rsqrt(dot(x, x)) * x;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 normalize(float3 x) => rsqrt(dot(x, x)) * x;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 normalize(float4 x) => rsqrt(dot(x, x)) * x;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 normalizesafe(double2 x, double2 defaultvalue = default) { double len = dot(x, x); return select(defaultvalue, x * rsqrt(len), len > DBL_MIN_NORMAL); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 normalizesafe(double3 x, double3 defaultvalue = default) { double len = dot(x, x); return select(defaultvalue, x * rsqrt(len), len > DBL_MIN_NORMAL); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 normalizesafe(double4 x, double4 defaultvalue = default) { double len = dot(x, x); return select(defaultvalue, x * rsqrt(len), len > DBL_MIN_NORMAL); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 normalizesafe(float2 x, float2 defaultvalue = default) { float len = dot(x, x); return select(defaultvalue, x * rsqrt(len), len > FLT_MIN_NORMAL); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 normalizesafe(float3 x, float3 defaultvalue = default) { float len = dot(x, x); return select(defaultvalue, x * rsqrt(len), len > FLT_MIN_NORMAL); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 normalizesafe(float4 x, float4 defaultvalue = default) { float len = dot(x, x); return select(defaultvalue, x * rsqrt(len), len > FLT_MIN_NORMAL); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 pow(double2 x, double2 y) => new double2(pow(x.x, y.x), pow(x.y, y.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 pow(double3 x, double3 y) => new double3(pow(x.x, y.x), pow(x.y, y.y), pow(x.z, y.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 pow(double4 x, double4 y) => new double4(pow(x.x, y.x), pow(x.y, y.y), pow(x.z, y.z), pow(x.w, y.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 pow(float2 x, float2 y) => new float2(pow(x.x, y.x), pow(x.y, y.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 pow(float3 x, float3 y) => new float3(pow(x.x, y.x), pow(x.y, y.y), pow(x.z, y.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 pow(float4 x, float4 y) => new float4(pow(x.x, y.x), pow(x.y, y.y), pow(x.z, y.z), pow(x.w, y.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 project(double2 a, double2 ontoB) => (dot(a, ontoB) / dot(ontoB, ontoB)) * ontoB;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 project(double3 a, double3 ontoB) => (dot(a, ontoB) / dot(ontoB, ontoB)) * ontoB;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 project(double4 a, double4 ontoB) => (dot(a, ontoB) / dot(ontoB, ontoB)) * ontoB;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 project(float2 a, float2 ontoB) => (dot(a, ontoB) / dot(ontoB, ontoB)) * ontoB;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 project(float3 a, float3 ontoB) => (dot(a, ontoB) / dot(ontoB, ontoB)) * ontoB;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 project(float4 a, float4 ontoB) => (dot(a, ontoB) / dot(ontoB, ontoB)) * ontoB;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 projectsafe(double2 a, double2 ontoB, double2 defaultValue = default) { double proj = dot(ontoB, ontoB); return select(defaultValue, (dot(a, ontoB) / proj) * ontoB, proj > DBL_MIN_NORMAL); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 projectsafe(double3 a, double3 ontoB, double3 defaultValue = default) { double proj = dot(ontoB, ontoB); return select(defaultValue, (dot(a, ontoB) / proj) * ontoB, proj > DBL_MIN_NORMAL); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 projectsafe(double4 a, double4 ontoB, double4 defaultValue = default) { double proj = dot(ontoB, ontoB); return select(defaultValue, (dot(a, ontoB) / proj) * ontoB, proj > DBL_MIN_NORMAL); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 projectsafe(float2 a, float2 ontoB, float2 defaultValue = default) { float proj = dot(ontoB, ontoB); return select(defaultValue, (dot(a, ontoB) / proj) * ontoB, proj > FLT_MIN_NORMAL); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 projectsafe(float3 a, float3 ontoB, float3 defaultValue = default) { float proj = dot(ontoB, ontoB); return select(defaultValue, (dot(a, ontoB) / proj) * ontoB, proj > FLT_MIN_NORMAL); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 projectsafe(float4 a, float4 ontoB, float4 defaultValue = default) { float proj = dot(ontoB, ontoB); return select(defaultValue, (dot(a, ontoB) / proj) * ontoB, proj > FLT_MIN_NORMAL); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 radians(double2 x) => new double2(radians(x.x), radians(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 radians(double3 x) => new double3(radians(x.x), radians(x.y), radians(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 radians(double4 x) => new double4(radians(x.x), radians(x.y), radians(x.z), radians(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 radians(float2 x) => new float2(radians(x.x), radians(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 radians(float3 x) => new float3(radians(x.x), radians(x.y), radians(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 radians(float4 x) => new float4(radians(x.x), radians(x.y), radians(x.z), radians(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 rcp(double2 x) => new double2(rcp(x.x), rcp(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 rcp(double3 x) => new double3(rcp(x.x), rcp(x.y), rcp(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 rcp(double4 x) => new double4(rcp(x.x), rcp(x.y), rcp(x.z), rcp(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 rcp(float2 x) => new float2(rcp(x.x), rcp(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 rcp(float3 x) => new float3(rcp(x.x), rcp(x.y), rcp(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 rcp(float4 x) => new float4(rcp(x.x), rcp(x.y), rcp(x.z), rcp(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 reflect(double2 i, double2 n) => i - 2.0 * n * dot(i, n);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 reflect(double3 i, double3 n) => i - 2.0 * n * dot(i, n);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 reflect(double4 i, double4 n) => i - 2.0 * n * dot(i, n);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 reflect(float2 i, float2 n) => i - 2.0f * n * dot(i, n);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 reflect(float3 i, float3 n) => i - 2.0f * n * dot(i, n);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 reflect(float4 i, float4 n) => i - 2.0f * n * dot(i, n);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 refract(double2 i, double2 n, double indexOfRefraction) { double ni = dot(n, i); double k = 1.0 - indexOfRefraction * indexOfRefraction * (1.0 - ni * ni); return select(indexOfRefraction * i - (indexOfRefraction * ni + sqrt(k)) * n, 0.0, k < 0.0); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 refract(double3 i, double3 n, double indexOfRefraction) { double ni = dot(n, i); double k = 1.0 - indexOfRefraction * indexOfRefraction * (1.0 - ni * ni); return select(indexOfRefraction * i - (indexOfRefraction * ni + sqrt(k)) * n, 0.0, k < 0.0); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 refract(double4 i, double4 n, double indexOfRefraction) { double ni = dot(n, i); double k = 1.0 - indexOfRefraction * indexOfRefraction * (1.0 - ni * ni); return select(indexOfRefraction * i - (indexOfRefraction * ni + sqrt(k)) * n, 0.0, k < 0.0); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 refract(float2 i, float2 n, float indexOfRefraction) { float ni = dot(n, i); float k = 1.0f - indexOfRefraction * indexOfRefraction * (1.0f - ni * ni); return select(indexOfRefraction * i - (indexOfRefraction * ni + sqrt(k)) * n, 0.0f, k < 0.0f); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 refract(float3 i, float3 n, float indexOfRefraction) { float ni = dot(n, i); float k = 1.0f - indexOfRefraction * indexOfRefraction * (1.0f - ni * ni); return select(indexOfRefraction * i - (indexOfRefraction * ni + sqrt(k)) * n, 0.0f, k < 0.0f); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 refract(float4 i, float4 n, float indexOfRefraction) { float ni = dot(n, i); float k = 1.0f - indexOfRefraction * indexOfRefraction * (1.0f - ni * ni); return select(indexOfRefraction * i - (indexOfRefraction * ni + sqrt(k)) * n, 0.0f, k < 0.0f); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 remap(double2 srcStart, double2 srcEnd, double2 dstStart, double2 dstEnd, double2 x) => lerp(dstStart, dstEnd, unlerp(srcStart, srcEnd, x));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 remap(double3 srcStart, double3 srcEnd, double3 dstStart, double3 dstEnd, double3 x) => lerp(dstStart, dstEnd, unlerp(srcStart, srcEnd, x));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 remap(double4 srcStart, double4 srcEnd, double4 dstStart, double4 dstEnd, double4 x) => lerp(dstStart, dstEnd, unlerp(srcStart, srcEnd, x));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 remap(float2 srcStart, float2 srcEnd, float2 dstStart, float2 dstEnd, float2 x) => lerp(dstStart, dstEnd, unlerp(srcStart, srcEnd, x));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 remap(float3 srcStart, float3 srcEnd, float3 dstStart, float3 dstEnd, float3 x) => lerp(dstStart, dstEnd, unlerp(srcStart, srcEnd, x));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 remap(float4 srcStart, float4 srcEnd, float4 dstStart, float4 dstEnd, float4 x) => lerp(dstStart, dstEnd, unlerp(srcStart, srcEnd, x));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 reversebits(int2 x) => new int2(reversebits(x.x), reversebits(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3 reversebits(int3 x) => new int3(reversebits(x.x), reversebits(x.y), reversebits(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4 reversebits(int4 x) => new int4(reversebits(x.x), reversebits(x.y), reversebits(x.z), reversebits(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 reversebits(uint2 x) => new uint2(reversebits(x.x), reversebits(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 reversebits(uint3 x) => new uint3(reversebits(x.x), reversebits(x.y), reversebits(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 reversebits(uint4 x) => new uint4(reversebits(x.x), reversebits(x.y), reversebits(x.z), reversebits(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 rol(int2 x, int n) => new int2(rol(x.x, n), rol(x.y, n));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3 rol(int3 x, int n) => new int3(rol(x.x, n), rol(x.y, n), rol(x.z, n));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4 rol(int4 x, int n) => new int4(rol(x.x, n), rol(x.y, n), rol(x.z, n), rol(x.w, n));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 rol(uint2 x, int n) => new uint2(rol(x.x, n), rol(x.y, n));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 rol(uint3 x, int n) => new uint3(rol(x.x, n), rol(x.y, n), rol(x.z, n));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 rol(uint4 x, int n) => new uint4(rol(x.x, n), rol(x.y, n), rol(x.z, n), rol(x.w, n));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 ror(int2 x, int n) => new int2(ror(x.x, n), ror(x.y, n));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3 ror(int3 x, int n) => new int3(ror(x.x, n), ror(x.y, n), ror(x.z, n));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4 ror(int4 x, int n) => new int4(ror(x.x, n), ror(x.y, n), ror(x.z, n), ror(x.w, n));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 ror(uint2 x, int n) => new uint2(ror(x.x, n), ror(x.y, n));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 ror(uint3 x, int n) => new uint3(ror(x.x, n), ror(x.y, n), ror(x.z, n));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 ror(uint4 x, int n) => new uint4(ror(x.x, n), ror(x.y, n), ror(x.z, n), ror(x.w, n));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 round(double2 x) => new double2(round(x.x), round(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 round(double3 x) => new double3(round(x.x), round(x.y), round(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 round(double4 x) => new double4(round(x.x), round(x.y), round(x.z), round(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 round(float2 x) => new float2(round(x.x), round(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 round(float3 x) => new float3(round(x.x), round(x.y), round(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 round(float4 x) => new float4(round(x.x), round(x.y), round(x.z), round(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 rsqrt(double2 x) => new double2(rsqrt(x.x), rsqrt(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 rsqrt(double3 x) => new double3(rsqrt(x.x), rsqrt(x.y), rsqrt(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 rsqrt(double4 x) => new double4(rsqrt(x.x), rsqrt(x.y), rsqrt(x.z), rsqrt(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 rsqrt(float2 x) => new float2(rsqrt(x.x), rsqrt(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 rsqrt(float3 x) => new float3(rsqrt(x.x), rsqrt(x.y), rsqrt(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 rsqrt(float4 x) => new float4(rsqrt(x.x), rsqrt(x.y), rsqrt(x.z), rsqrt(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 saturate(double2 x) => new double2(saturate(x.x), saturate(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 saturate(double3 x) => new double3(saturate(x.x), saturate(x.y), saturate(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 saturate(double4 x) => new double4(saturate(x.x), saturate(x.y), saturate(x.z), saturate(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 saturate(float2 x) => new float2(saturate(x.x), saturate(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 saturate(float3 x) => new float3(saturate(x.x), saturate(x.y), saturate(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 saturate(float4 x) => new float4(saturate(x.x), saturate(x.y), saturate(x.z), saturate(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double select(double falseValue, double trueValue, bool test) => test ? trueValue : falseValue;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int select(int falseValue, int trueValue, bool test) => test ? trueValue : falseValue;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static long select(long falseValue, long trueValue, bool test) => test ? trueValue : falseValue;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float select(float falseValue, float trueValue, bool test) => test ? trueValue : falseValue;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint select(uint falseValue, uint trueValue, bool test) => test ? trueValue : falseValue;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ulong select(ulong falseValue, ulong trueValue, bool test) => test ? trueValue : falseValue;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 select(double2 falseValue, double2 trueValue, bool test) => test ? trueValue : falseValue;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 select(double2 falseValue, double2 trueValue, bool2 test) => new double2(test.x ? trueValue.x : falseValue.x, test.y ? trueValue.y : falseValue.y);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 select(double3 falseValue, double3 trueValue, bool test) => test ? trueValue : falseValue;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 select(double3 falseValue, double3 trueValue, bool3 test) => new double3(test.x ? trueValue.x : falseValue.x, test.y ? trueValue.y : falseValue.y, test.z ? trueValue.z : falseValue.z);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 select(double4 falseValue, double4 trueValue, bool test) => test ? trueValue : falseValue;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 select(double4 falseValue, double4 trueValue, bool4 test) => new double4(test.x ? trueValue.x : falseValue.x, test.y ? trueValue.y : falseValue.y, test.z ? trueValue.z : falseValue.z, test.w ? trueValue.w : falseValue.w);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 select(float2 falseValue, float2 trueValue, bool test) => test ? trueValue : falseValue;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 select(float2 falseValue, float2 trueValue, bool2 test) => new float2(test.x ? trueValue.x : falseValue.x, test.y ? trueValue.y : falseValue.y);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 select(float3 falseValue, float3 trueValue, bool test) => test ? trueValue : falseValue;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 select(float3 falseValue, float3 trueValue, bool3 test) => new float3(test.x ? trueValue.x : falseValue.x, test.y ? trueValue.y : falseValue.y, test.z ? trueValue.z : falseValue.z);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 select(float4 falseValue, float4 trueValue, bool test) => test ? trueValue : falseValue;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 select(float4 falseValue, float4 trueValue, bool4 test) => new float4(test.x ? trueValue.x : falseValue.x, test.y ? trueValue.y : falseValue.y, test.z ? trueValue.z : falseValue.z, test.w ? trueValue.w : falseValue.w);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 select(int2 falseValue, int2 trueValue, bool test) => test ? trueValue : falseValue;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 select(int2 falseValue, int2 trueValue, bool2 test) => new int2(test.x ? trueValue.x : falseValue.x, test.y ? trueValue.y : falseValue.y);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3 select(int3 falseValue, int3 trueValue, bool test) => test ? trueValue : falseValue;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3 select(int3 falseValue, int3 trueValue, bool3 test) => new int3(test.x ? trueValue.x : falseValue.x, test.y ? trueValue.y : falseValue.y, test.z ? trueValue.z : falseValue.z);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4 select(int4 falseValue, int4 trueValue, bool test) => test ? trueValue : falseValue;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4 select(int4 falseValue, int4 trueValue, bool4 test) => new int4(test.x ? trueValue.x : falseValue.x, test.y ? trueValue.y : falseValue.y, test.z ? trueValue.z : falseValue.z, test.w ? trueValue.w : falseValue.w);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 select(uint2 falseValue, uint2 trueValue, bool test) => test ? trueValue : falseValue;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 select(uint2 falseValue, uint2 trueValue, bool2 test) => new uint2(test.x ? trueValue.x : falseValue.x, test.y ? trueValue.y : falseValue.y);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 select(uint3 falseValue, uint3 trueValue, bool test) => test ? trueValue : falseValue;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 select(uint3 falseValue, uint3 trueValue, bool3 test) => new uint3(test.x ? trueValue.x : falseValue.x, test.y ? trueValue.y : falseValue.y, test.z ? trueValue.z : falseValue.z);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 select(uint4 falseValue, uint4 trueValue, bool test) => test ? trueValue : falseValue;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 select(uint4 falseValue, uint4 trueValue, bool4 test) => new uint4(test.x ? trueValue.x : falseValue.x, test.y ? trueValue.y : falseValue.y, test.z ? trueValue.z : falseValue.z, test.w ? trueValue.w : falseValue.w);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool shuffle(bool2 left, bool2 right, math.ShuffleComponent x) => select_shuffle_component(left, right, x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 shuffle(bool2 left, bool2 right, math.ShuffleComponent x, math.ShuffleComponent y) => new bool2(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3 shuffle(bool2 left, bool2 right, math.ShuffleComponent x, math.ShuffleComponent y, math.ShuffleComponent z) => new bool3(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y), select_shuffle_component(left, right, z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4 shuffle(bool2 left, bool2 right, math.ShuffleComponent x, math.ShuffleComponent y, math.ShuffleComponent z, math.ShuffleComponent w) => new bool4(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y), select_shuffle_component(left, right, z), select_shuffle_component(left, right, w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool shuffle(bool3 left, bool3 right, math.ShuffleComponent x) => select_shuffle_component(left, right, x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 shuffle(bool3 left, bool3 right, math.ShuffleComponent x, math.ShuffleComponent y) => new bool2(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3 shuffle(bool3 left, bool3 right, math.ShuffleComponent x, math.ShuffleComponent y, math.ShuffleComponent z) => new bool3(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y), select_shuffle_component(left, right, z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4 shuffle(bool3 left, bool3 right, math.ShuffleComponent x, math.ShuffleComponent y, math.ShuffleComponent z, math.ShuffleComponent w) => new bool4(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y), select_shuffle_component(left, right, z), select_shuffle_component(left, right, w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool shuffle(bool4 left, bool4 right, math.ShuffleComponent x) => select_shuffle_component(left, right, x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2 shuffle(bool4 left, bool4 right, math.ShuffleComponent x, math.ShuffleComponent y) => new bool2(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool3 shuffle(bool4 left, bool4 right, math.ShuffleComponent x, math.ShuffleComponent y, math.ShuffleComponent z) => new bool3(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y), select_shuffle_component(left, right, z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool4 shuffle(bool4 left, bool4 right, math.ShuffleComponent x, math.ShuffleComponent y, math.ShuffleComponent z, math.ShuffleComponent w) => new bool4(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y), select_shuffle_component(left, right, z), select_shuffle_component(left, right, w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double shuffle(double2 left, double2 right, math.ShuffleComponent x) => select_shuffle_component(left, right, x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 shuffle(double2 left, double2 right, math.ShuffleComponent x, math.ShuffleComponent y) => new double2(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 shuffle(double2 left, double2 right, math.ShuffleComponent x, math.ShuffleComponent y, math.ShuffleComponent z) => new double3(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y), select_shuffle_component(left, right, z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 shuffle(double2 left, double2 right, math.ShuffleComponent x, math.ShuffleComponent y, math.ShuffleComponent z, math.ShuffleComponent w) => new double4(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y), select_shuffle_component(left, right, z), select_shuffle_component(left, right, w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double shuffle(double3 left, double3 right, math.ShuffleComponent x) => select_shuffle_component(left, right, x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 shuffle(double3 left, double3 right, math.ShuffleComponent x, math.ShuffleComponent y) => new double2(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 shuffle(double3 left, double3 right, math.ShuffleComponent x, math.ShuffleComponent y, math.ShuffleComponent z) => new double3(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y), select_shuffle_component(left, right, z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 shuffle(double3 left, double3 right, math.ShuffleComponent x, math.ShuffleComponent y, math.ShuffleComponent z, math.ShuffleComponent w) => new double4(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y), select_shuffle_component(left, right, z), select_shuffle_component(left, right, w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double shuffle(double4 left, double4 right, math.ShuffleComponent x) => select_shuffle_component(left, right, x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 shuffle(double4 left, double4 right, math.ShuffleComponent x, math.ShuffleComponent y) => new double2(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 shuffle(double4 left, double4 right, math.ShuffleComponent x, math.ShuffleComponent y, math.ShuffleComponent z) => new double3(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y), select_shuffle_component(left, right, z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 shuffle(double4 left, double4 right, math.ShuffleComponent x, math.ShuffleComponent y, math.ShuffleComponent z, math.ShuffleComponent w) => new double4(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y), select_shuffle_component(left, right, z), select_shuffle_component(left, right, w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float shuffle(float2 left, float2 right, math.ShuffleComponent x) => select_shuffle_component(left, right, x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 shuffle(float2 left, float2 right, math.ShuffleComponent x, math.ShuffleComponent y) => new float2(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 shuffle(float2 left, float2 right, math.ShuffleComponent x, math.ShuffleComponent y, math.ShuffleComponent z) => new float3(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y), select_shuffle_component(left, right, z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 shuffle(float2 left, float2 right, math.ShuffleComponent x, math.ShuffleComponent y, math.ShuffleComponent z, math.ShuffleComponent w) => new float4(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y), select_shuffle_component(left, right, z), select_shuffle_component(left, right, w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float shuffle(float3 left, float3 right, math.ShuffleComponent x) => select_shuffle_component(left, right, x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 shuffle(float3 left, float3 right, math.ShuffleComponent x, math.ShuffleComponent y) => new float2(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 shuffle(float3 left, float3 right, math.ShuffleComponent x, math.ShuffleComponent y, math.ShuffleComponent z) => new float3(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y), select_shuffle_component(left, right, z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 shuffle(float3 left, float3 right, math.ShuffleComponent x, math.ShuffleComponent y, math.ShuffleComponent z, math.ShuffleComponent w) => new float4(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y), select_shuffle_component(left, right, z), select_shuffle_component(left, right, w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float shuffle(float4 left, float4 right, math.ShuffleComponent x) => select_shuffle_component(left, right, x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 shuffle(float4 left, float4 right, math.ShuffleComponent x, math.ShuffleComponent y) => new float2(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 shuffle(float4 left, float4 right, math.ShuffleComponent x, math.ShuffleComponent y, math.ShuffleComponent z) => new float3(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y), select_shuffle_component(left, right, z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 shuffle(float4 left, float4 right, math.ShuffleComponent x, math.ShuffleComponent y, math.ShuffleComponent z, math.ShuffleComponent w) => new float4(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y), select_shuffle_component(left, right, z), select_shuffle_component(left, right, w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int shuffle(int2 left, int2 right, math.ShuffleComponent x) => select_shuffle_component(left, right, x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 shuffle(int2 left, int2 right, math.ShuffleComponent x, math.ShuffleComponent y) => new int2(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3 shuffle(int2 left, int2 right, math.ShuffleComponent x, math.ShuffleComponent y, math.ShuffleComponent z) => new int3(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y), select_shuffle_component(left, right, z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4 shuffle(int2 left, int2 right, math.ShuffleComponent x, math.ShuffleComponent y, math.ShuffleComponent z, math.ShuffleComponent w) => new int4(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y), select_shuffle_component(left, right, z), select_shuffle_component(left, right, w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int shuffle(int3 left, int3 right, math.ShuffleComponent x) => select_shuffle_component(left, right, x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 shuffle(int3 left, int3 right, math.ShuffleComponent x, math.ShuffleComponent y) => new int2(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3 shuffle(int3 left, int3 right, math.ShuffleComponent x, math.ShuffleComponent y, math.ShuffleComponent z) => new int3(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y), select_shuffle_component(left, right, z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4 shuffle(int3 left, int3 right, math.ShuffleComponent x, math.ShuffleComponent y, math.ShuffleComponent z, math.ShuffleComponent w) => new int4(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y), select_shuffle_component(left, right, z), select_shuffle_component(left, right, w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int shuffle(int4 left, int4 right, math.ShuffleComponent x) => select_shuffle_component(left, right, x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 shuffle(int4 left, int4 right, math.ShuffleComponent x, math.ShuffleComponent y) => new int2(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3 shuffle(int4 left, int4 right, math.ShuffleComponent x, math.ShuffleComponent y, math.ShuffleComponent z) => new int3(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y), select_shuffle_component(left, right, z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4 shuffle(int4 left, int4 right, math.ShuffleComponent x, math.ShuffleComponent y, math.ShuffleComponent z, math.ShuffleComponent w) => new int4(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y), select_shuffle_component(left, right, z), select_shuffle_component(left, right, w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint shuffle(uint2 left, uint2 right, math.ShuffleComponent x) => select_shuffle_component(left, right, x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 shuffle(uint2 left, uint2 right, math.ShuffleComponent x, math.ShuffleComponent y) => new uint2(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 shuffle(uint2 left, uint2 right, math.ShuffleComponent x, math.ShuffleComponent y, math.ShuffleComponent z) => new uint3(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y), select_shuffle_component(left, right, z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 shuffle(uint2 left, uint2 right, math.ShuffleComponent x, math.ShuffleComponent y, math.ShuffleComponent z, math.ShuffleComponent w) => new uint4(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y), select_shuffle_component(left, right, z), select_shuffle_component(left, right, w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint shuffle(uint3 left, uint3 right, math.ShuffleComponent x) => select_shuffle_component(left, right, x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 shuffle(uint3 left, uint3 right, math.ShuffleComponent x, math.ShuffleComponent y) => new uint2(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 shuffle(uint3 left, uint3 right, math.ShuffleComponent x, math.ShuffleComponent y, math.ShuffleComponent z) => new uint3(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y), select_shuffle_component(left, right, z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 shuffle(uint3 left, uint3 right, math.ShuffleComponent x, math.ShuffleComponent y, math.ShuffleComponent z, math.ShuffleComponent w) => new uint4(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y), select_shuffle_component(left, right, z), select_shuffle_component(left, right, w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint shuffle(uint4 left, uint4 right, math.ShuffleComponent x) => select_shuffle_component(left, right, x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 shuffle(uint4 left, uint4 right, math.ShuffleComponent x, math.ShuffleComponent y) => new uint2(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 shuffle(uint4 left, uint4 right, math.ShuffleComponent x, math.ShuffleComponent y, math.ShuffleComponent z) => new uint3(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y), select_shuffle_component(left, right, z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 shuffle(uint4 left, uint4 right, math.ShuffleComponent x, math.ShuffleComponent y, math.ShuffleComponent z, math.ShuffleComponent w) => new uint4(select_shuffle_component(left, right, x), select_shuffle_component(left, right, y), select_shuffle_component(left, right, z), select_shuffle_component(left, right, w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 sign(double2 x) => new double2(sign(x.x), sign(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 sign(double3 x) => new double3(sign(x.x), sign(x.y), sign(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 sign(double4 x) => new double4(sign(x.x), sign(x.y), sign(x.z), sign(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 sign(float2 x) => new float2(sign(x.x), sign(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 sign(float3 x) => new float3(sign(x.x), sign(x.y), sign(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 sign(float4 x) => new float4(sign(x.x), sign(x.y), sign(x.z), sign(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 sign(int2 x) => new int2(sign(x.x), sign(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3 sign(int3 x) => new int3(sign(x.x), sign(x.y), sign(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4 sign(int4 x) => new int4(sign(x.x), sign(x.y), sign(x.z), sign(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 sin(double2 x) => new double2(sin(x.x), sin(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 sin(double3 x) => new double3(sin(x.x), sin(x.y), sin(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 sin(double4 x) => new double4(sin(x.x), sin(x.y), sin(x.z), sin(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 sin(float2 x) => new float2(sin(x.x), sin(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 sin(float3 x) => new float3(sin(x.x), sin(x.y), sin(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 sin(float4 x) => new float4(sin(x.x), sin(x.y), sin(x.z), sin(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void sincos(double2 x, out double2 s, out double2 c) { s = sin(x); c = cos(x); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void sincos(double3 x, out double3 s, out double3 c) { s = sin(x); c = cos(x); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void sincos(double4 x, out double4 s, out double4 c) { s = sin(x); c = cos(x); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void sincos(float2 x, out float2 s, out float2 c) { s = sin(x); c = cos(x); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void sincos(float3 x, out float3 s, out float3 c) { s = sin(x); c = cos(x); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void sincos(float4 x, out float4 s, out float4 c) { s = sin(x); c = cos(x); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 sinh(double2 x) => new double2(sinh(x.x), sinh(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 sinh(double3 x) => new double3(sinh(x.x), sinh(x.y), sinh(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 sinh(double4 x) => new double4(sinh(x.x), sinh(x.y), sinh(x.z), sinh(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 sinh(float2 x) => new float2(sinh(x.x), sinh(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 sinh(float3 x) => new float3(sinh(x.x), sinh(x.y), sinh(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 sinh(float4 x) => new float4(sinh(x.x), sinh(x.y), sinh(x.z), sinh(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 smoothstep(double2 xMin, double2 xMax, double2 x) => new double2(smoothstep(xMin.x, xMax.x, x.x), smoothstep(xMin.y, xMax.y, x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 smoothstep(double3 xMin, double3 xMax, double3 x) => new double3(smoothstep(xMin.x, xMax.x, x.x), smoothstep(xMin.y, xMax.y, x.y), smoothstep(xMin.z, xMax.z, x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 smoothstep(double4 xMin, double4 xMax, double4 x) => new double4(smoothstep(xMin.x, xMax.x, x.x), smoothstep(xMin.y, xMax.y, x.y), smoothstep(xMin.z, xMax.z, x.z), smoothstep(xMin.w, xMax.w, x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 smoothstep(float2 xMin, float2 xMax, float2 x) => new float2(smoothstep(xMin.x, xMax.x, x.x), smoothstep(xMin.y, xMax.y, x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 smoothstep(float3 xMin, float3 xMax, float3 x) => new float3(smoothstep(xMin.x, xMax.x, x.x), smoothstep(xMin.y, xMax.y, x.y), smoothstep(xMin.z, xMax.z, x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 smoothstep(float4 xMin, float4 xMax, float4 x) => new float4(smoothstep(xMin.x, xMax.x, x.x), smoothstep(xMin.y, xMax.y, x.y), smoothstep(xMin.z, xMax.z, x.z), smoothstep(xMin.w, xMax.w, x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 sqrt(double2 x) => new double2(sqrt(x.x), sqrt(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 sqrt(double3 x) => new double3(sqrt(x.x), sqrt(x.y), sqrt(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 sqrt(double4 x) => new double4(sqrt(x.x), sqrt(x.y), sqrt(x.z), sqrt(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 sqrt(float2 x) => new float2(sqrt(x.x), sqrt(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 sqrt(float3 x) => new float3(sqrt(x.x), sqrt(x.y), sqrt(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 sqrt(float4 x) => new float4(sqrt(x.x), sqrt(x.y), sqrt(x.z), sqrt(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 square(double2 x) => new double2(square(x.x), square(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 square(double3 x) => new double3(square(x.x), square(x.y), square(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 square(double4 x) => new double4(square(x.x), square(x.y), square(x.z), square(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 square(float2 x) => new float2(square(x.x), square(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 square(float3 x) => new float3(square(x.x), square(x.y), square(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 square(float4 x) => new float4(square(x.x), square(x.y), square(x.z), square(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 square(int2 x) => new int2(square(x.x), square(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3 square(int3 x) => new int3(square(x.x), square(x.y), square(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4 square(int4 x) => new int4(square(x.x), square(x.y), square(x.z), square(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 square(uint2 x) => new uint2(square(x.x), square(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint3 square(uint3 x) => new uint3(square(x.x), square(x.y), square(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 square(uint4 x) => new uint4(square(x.x), square(x.y), square(x.z), square(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 step(double2 threshold, double2 x) => new double2(step(threshold.x, x.x), step(threshold.y, x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 step(double3 threshold, double3 x) => new double3(step(threshold.x, x.x), step(threshold.y, x.y), step(threshold.z, x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 step(double4 threshold, double4 x) => new double4(step(threshold.x, x.x), step(threshold.y, x.y), step(threshold.z, x.z), step(threshold.w, x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 step(float2 threshold, float2 x) => new float2(step(threshold.x, x.x), step(threshold.y, x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 step(float3 threshold, float3 x) => new float3(step(threshold.x, x.x), step(threshold.y, x.y), step(threshold.z, x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 step(float4 threshold, float4 x) => new float4(step(threshold.x, x.x), step(threshold.y, x.y), step(threshold.z, x.z), step(threshold.w, x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 tan(double2 x) => new double2(tan(x.x), tan(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 tan(double3 x) => new double3(tan(x.x), tan(x.y), tan(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 tan(double4 x) => new double4(tan(x.x), tan(x.y), tan(x.z), tan(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 tan(float2 x) => new float2(tan(x.x), tan(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 tan(float3 x) => new float3(tan(x.x), tan(x.y), tan(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 tan(float4 x) => new float4(tan(x.x), tan(x.y), tan(x.z), tan(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 tanh(double2 x) => new double2(tanh(x.x), tanh(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 tanh(double3 x) => new double3(tanh(x.x), tanh(x.y), tanh(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 tanh(double4 x) => new double4(tanh(x.x), tanh(x.y), tanh(x.z), tanh(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 tanh(float2 x) => new float2(tanh(x.x), tanh(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 tanh(float3 x) => new float3(tanh(x.x), tanh(x.y), tanh(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 tanh(float4 x) => new float4(tanh(x.x), tanh(x.y), tanh(x.z), tanh(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 trunc(double2 x) => new double2(trunc(x.x), trunc(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 trunc(double3 x) => new double3(trunc(x.x), trunc(x.y), trunc(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 trunc(double4 x) => new double4(trunc(x.x), trunc(x.y), trunc(x.z), trunc(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 trunc(float2 x) => new float2(trunc(x.x), trunc(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 trunc(float3 x) => new float3(trunc(x.x), trunc(x.y), trunc(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 trunc(float4 x) => new float4(trunc(x.x), trunc(x.y), trunc(x.z), trunc(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 tzcnt(int2 x) => new int2(tzcnt(x.x), tzcnt(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3 tzcnt(int3 x) => new int3(tzcnt(x.x), tzcnt(x.y), tzcnt(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4 tzcnt(int4 x) => new int4(tzcnt(x.x), tzcnt(x.y), tzcnt(x.z), tzcnt(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 tzcnt(uint2 x) => new int2(tzcnt(x.x), tzcnt(x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int3 tzcnt(uint3 x) => new int3(tzcnt(x.x), tzcnt(x.y), tzcnt(x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int4 tzcnt(uint4 x) => new int4(tzcnt(x.x), tzcnt(x.y), tzcnt(x.z), tzcnt(x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2 unlerp(double2 start, double2 end, double2 x) => new double2(unlerp(start.x, end.x, x.x), unlerp(start.y, end.y, x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 unlerp(double3 start, double3 end, double3 x) => new double3(unlerp(start.x, end.x, x.x), unlerp(start.y, end.y, x.y), unlerp(start.z, end.z, x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4 unlerp(double4 start, double4 end, double4 x) => new double4(unlerp(start.x, end.x, x.x), unlerp(start.y, end.y, x.y), unlerp(start.z, end.z, x.z), unlerp(start.w, end.w, x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2 unlerp(float2 start, float2 end, float2 x) => new float2(unlerp(start.x, end.x, x.x), unlerp(start.y, end.y, x.y));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 unlerp(float3 start, float3 end, float3 x) => new float3(unlerp(start.x, end.x, x.x), unlerp(start.y, end.y, x.y), unlerp(start.z, end.z, x.z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 unlerp(float4 start, float4 end, float4 x) => new float4(unlerp(start.x, end.x, x.x), unlerp(start.y, end.y, x.y), unlerp(start.z, end.z, x.z), unlerp(start.w, end.w, x.w));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool select_shuffle_component(bool2 a, bool2 b, ShuffleComponent component)
        {
            switch (component)
            {
                case ShuffleComponent.LeftX: return a.x;
                case ShuffleComponent.LeftY: return a.y;
                case ShuffleComponent.RightX: return b.x;
                case ShuffleComponent.RightY: return b.y;
                default: throw new System.ArgumentException("Invalid shuffle component: " + component);
            }
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool select_shuffle_component(bool3 a, bool3 b, ShuffleComponent component)
        {
            switch (component)
            {
                case ShuffleComponent.LeftX: return a.x;
                case ShuffleComponent.LeftY: return a.y;
                case ShuffleComponent.LeftZ: return a.z;
                case ShuffleComponent.RightX: return b.x;
                case ShuffleComponent.RightY: return b.y;
                case ShuffleComponent.RightZ: return b.z;
                default: throw new System.ArgumentException("Invalid shuffle component: " + component);
            }
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool select_shuffle_component(bool4 a, bool4 b, ShuffleComponent component)
        {
            switch (component)
            {
                case ShuffleComponent.LeftX: return a.x;
                case ShuffleComponent.LeftY: return a.y;
                case ShuffleComponent.LeftZ: return a.z;
                case ShuffleComponent.LeftW: return a.w;
                case ShuffleComponent.RightX: return b.x;
                case ShuffleComponent.RightY: return b.y;
                case ShuffleComponent.RightZ: return b.z;
                case ShuffleComponent.RightW: return b.w;
                default: throw new System.ArgumentException("Invalid shuffle component: " + component);
            }
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int select_shuffle_component(int2 a, int2 b, ShuffleComponent component)
        {
            switch (component)
            {
                case ShuffleComponent.LeftX: return a.x;
                case ShuffleComponent.LeftY: return a.y;
                case ShuffleComponent.RightX: return b.x;
                case ShuffleComponent.RightY: return b.y;
                default: throw new System.ArgumentException("Invalid shuffle component: " + component);
            }
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int select_shuffle_component(int3 a, int3 b, ShuffleComponent component)
        {
            switch (component)
            {
                case ShuffleComponent.LeftX: return a.x;
                case ShuffleComponent.LeftY: return a.y;
                case ShuffleComponent.LeftZ: return a.z;
                case ShuffleComponent.RightX: return b.x;
                case ShuffleComponent.RightY: return b.y;
                case ShuffleComponent.RightZ: return b.z;
                default: throw new System.ArgumentException("Invalid shuffle component: " + component);
            }
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int select_shuffle_component(int4 a, int4 b, ShuffleComponent component)
        {
            switch (component)
            {
                case ShuffleComponent.LeftX: return a.x;
                case ShuffleComponent.LeftY: return a.y;
                case ShuffleComponent.LeftZ: return a.z;
                case ShuffleComponent.LeftW: return a.w;
                case ShuffleComponent.RightX: return b.x;
                case ShuffleComponent.RightY: return b.y;
                case ShuffleComponent.RightZ: return b.z;
                case ShuffleComponent.RightW: return b.w;
                default: throw new System.ArgumentException("Invalid shuffle component: " + component);
            }
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static uint select_shuffle_component(uint2 a, uint2 b, ShuffleComponent component)
        {
            switch (component)
            {
                case ShuffleComponent.LeftX: return a.x;
                case ShuffleComponent.LeftY: return a.y;
                case ShuffleComponent.RightX: return b.x;
                case ShuffleComponent.RightY: return b.y;
                default: throw new System.ArgumentException("Invalid shuffle component: " + component);
            }
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static uint select_shuffle_component(uint3 a, uint3 b, ShuffleComponent component)
        {
            switch (component)
            {
                case ShuffleComponent.LeftX: return a.x;
                case ShuffleComponent.LeftY: return a.y;
                case ShuffleComponent.LeftZ: return a.z;
                case ShuffleComponent.RightX: return b.x;
                case ShuffleComponent.RightY: return b.y;
                case ShuffleComponent.RightZ: return b.z;
                default: throw new System.ArgumentException("Invalid shuffle component: " + component);
            }
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static uint select_shuffle_component(uint4 a, uint4 b, ShuffleComponent component)
        {
            switch (component)
            {
                case ShuffleComponent.LeftX: return a.x;
                case ShuffleComponent.LeftY: return a.y;
                case ShuffleComponent.LeftZ: return a.z;
                case ShuffleComponent.LeftW: return a.w;
                case ShuffleComponent.RightX: return b.x;
                case ShuffleComponent.RightY: return b.y;
                case ShuffleComponent.RightZ: return b.z;
                case ShuffleComponent.RightW: return b.w;
                default: throw new System.ArgumentException("Invalid shuffle component: " + component);
            }
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static float select_shuffle_component(float2 a, float2 b, ShuffleComponent component)
        {
            switch (component)
            {
                case ShuffleComponent.LeftX: return a.x;
                case ShuffleComponent.LeftY: return a.y;
                case ShuffleComponent.RightX: return b.x;
                case ShuffleComponent.RightY: return b.y;
                default: throw new System.ArgumentException("Invalid shuffle component: " + component);
            }
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static float select_shuffle_component(float3 a, float3 b, ShuffleComponent component)
        {
            switch (component)
            {
                case ShuffleComponent.LeftX: return a.x;
                case ShuffleComponent.LeftY: return a.y;
                case ShuffleComponent.LeftZ: return a.z;
                case ShuffleComponent.RightX: return b.x;
                case ShuffleComponent.RightY: return b.y;
                case ShuffleComponent.RightZ: return b.z;
                default: throw new System.ArgumentException("Invalid shuffle component: " + component);
            }
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static float select_shuffle_component(float4 a, float4 b, ShuffleComponent component)
        {
            switch (component)
            {
                case ShuffleComponent.LeftX: return a.x;
                case ShuffleComponent.LeftY: return a.y;
                case ShuffleComponent.LeftZ: return a.z;
                case ShuffleComponent.LeftW: return a.w;
                case ShuffleComponent.RightX: return b.x;
                case ShuffleComponent.RightY: return b.y;
                case ShuffleComponent.RightZ: return b.z;
                case ShuffleComponent.RightW: return b.w;
                default: throw new System.ArgumentException("Invalid shuffle component: " + component);
            }
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static double select_shuffle_component(double2 a, double2 b, ShuffleComponent component)
        {
            switch (component)
            {
                case ShuffleComponent.LeftX: return a.x;
                case ShuffleComponent.LeftY: return a.y;
                case ShuffleComponent.RightX: return b.x;
                case ShuffleComponent.RightY: return b.y;
                default: throw new System.ArgumentException("Invalid shuffle component: " + component);
            }
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static double select_shuffle_component(double3 a, double3 b, ShuffleComponent component)
        {
            switch (component)
            {
                case ShuffleComponent.LeftX: return a.x;
                case ShuffleComponent.LeftY: return a.y;
                case ShuffleComponent.LeftZ: return a.z;
                case ShuffleComponent.RightX: return b.x;
                case ShuffleComponent.RightY: return b.y;
                case ShuffleComponent.RightZ: return b.z;
                default: throw new System.ArgumentException("Invalid shuffle component: " + component);
            }
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static double select_shuffle_component(double4 a, double4 b, ShuffleComponent component)
        {
            switch (component)
            {
                case ShuffleComponent.LeftX: return a.x;
                case ShuffleComponent.LeftY: return a.y;
                case ShuffleComponent.LeftZ: return a.z;
                case ShuffleComponent.LeftW: return a.w;
                case ShuffleComponent.RightX: return b.x;
                case ShuffleComponent.RightY: return b.y;
                case ShuffleComponent.RightZ: return b.z;
                case ShuffleComponent.RightW: return b.w;
                default: throw new System.ArgumentException("Invalid shuffle component: " + component);
            }
        }
    }
}
