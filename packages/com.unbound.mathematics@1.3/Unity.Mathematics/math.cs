// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
using System;
using System.Runtime.CompilerServices;

namespace Unity.Mathematics
{
    public static partial class math
    {
        public const float E = 2.71828182845904523536f;
        public const double E_DBL = 2.71828182845904523536;
        public const float LOG2E = 1.44269504088896340736f;
        public const double LOG2E_DBL = 1.44269504088896340736;
        public const float LOG10E = 0.434294481903251827651f;
        public const double LOG10E_DBL = 0.434294481903251827651;
        public const float LN2 = 0.693147180559945309417f;
        public const double LN2_DBL = 0.693147180559945309417;
        public const float LN10 = 2.30258509299404568402f;
        public const double LN10_DBL = 2.30258509299404568402;
        public const float PI = 3.14159265358979323846f;
        public const double PI_DBL = 3.14159265358979323846;
        public const float PI2 = 6.28318530717958647692f;
        public const double PI2_DBL = 6.28318530717958647692;
        public const float TAU = 6.28318530717958647692f;
        public const double TAU_DBL = 6.28318530717958647692;
        public const float PIHALF = 1.57079632679489661923f;
        public const double PIHALF_DBL = 1.57079632679489661923;
        public const float SQRT2 = 1.41421356237309504880f;
        public const double SQRT2_DBL = 1.41421356237309504880;
        public const float EPSILON = 1.1920928955078125e-7f;
        public const double EPSILON_DBL = 2.22044604925031308085e-16;
        public const float FLT_MIN_NORMAL = 1.175494351e-38f;
        public const double DBL_MIN_NORMAL = 2.2250738585072014e-308;
        public const float INFINITY = float.PositiveInfinity;
        public const double INFINITY_DBL = double.PositiveInfinity;
        public const float NAN = float.NaN;
        public const double NAN_DBL = double.NaN;
        public const float TODEGREES = 57.2957795130823208768f;
        public const double TODEGREES_DBL = 57.2957795130823208768;
        public const float TORADIANS = 0.01745329251994329577f;
        public const double TORADIANS_DBL = 0.01745329251994329577;

        public enum RotationOrder : byte
        {
            XYZ = 0,
            XZY = 1,
            YXZ = 2,
            YZX = 3,
            ZXY = 4,
            ZYX = 5,
            Default = ZXY
        }

        public enum ShuffleComponent : byte
        {
            LeftX = 0,
            LeftY = 1,
            LeftZ = 2,
            LeftW = 3,
            RightX = 4,
            RightY = 5,
            RightZ = 6,
            RightW = 7
        }

        // Basis direction helpers
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float3 up() => new float3(0.0f, 1.0f, 0.0f);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float3 down() => new float3(0.0f, -1.0f, 0.0f);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float3 forward() => new float3(0.0f, 0.0f, 1.0f);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float3 back() => new float3(0.0f, 0.0f, -1.0f);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float3 left() => new float3(-1.0f, 0.0f, 0.0f);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float3 right() => new float3(1.0f, 0.0f, 0.0f);

        // Bit reinterpretation
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe int asint(float x) => *(int*)&x;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int asint(uint x) => (int)x;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe uint asuint(float x) => *(uint*)&x;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint asuint(int x) => (uint)x;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe float asfloat(int x) => *(float*)&x;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe float asfloat(uint x) => *(float*)&x;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe long aslong(double x) => *(long*)&x;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static long aslong(ulong x) => (long)x;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe ulong asulong(double x) => *(ulong*)&x;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ulong asulong(long x) => (ulong)x;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe double asdouble(long x) => *(double*)&x;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe double asdouble(ulong x) => *(double*)&x;

        // Classification
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static bool isfinite(float x) => (asuint(x) & 0x7FFFFFFFu) < 0x7F800000u;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static bool isfinite(double x) => (asulong(x) & 0x7FFFFFFFFFFFFFFFUL) < 0x7FF0000000000000UL;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static bool isinf(float x) => (asuint(x) & 0x7FFFFFFFu) == 0x7F800000u;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static bool isinf(double x) => (asulong(x) & 0x7FFFFFFFFFFFFFFFUL) == 0x7FF0000000000000UL;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static bool isnan(float x) => (asuint(x) & 0x7FFFFFFFu) > 0x7F800000u;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static bool isnan(double x) => (asulong(x) & 0x7FFFFFFFFFFFFFFFUL) > 0x7FF0000000000000UL;

        // Basic scalar arithmetic (matching HLSL NaN and signed-zero semantics)
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int abs(int x) => Math.Abs(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static long abs(long x) => Math.Abs(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float abs(float x) => MathF.Abs(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double abs(double x) => Math.Abs(x);

        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int min(int x, int y) => x < y ? x : y;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static uint min(uint x, uint y) => x < y ? x : y;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static long min(long x, long y) => x < y ? x : y;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static ulong min(ulong x, ulong y) => x < y ? x : y;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float min(float x, float y) => float.IsNaN(y) || x < y ? x : y;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double min(double x, double y) => double.IsNaN(y) || x < y ? x : y;

        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int max(int x, int y) => x > y ? x : y;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static uint max(uint x, uint y) => x > y ? x : y;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static long max(long x, long y) => x > y ? x : y;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static ulong max(ulong x, ulong y) => x > y ? x : y;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float max(float x, float y) => float.IsNaN(y) || x > y ? x : y;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double max(double x, double y) => double.IsNaN(y) || x > y ? x : y;

        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int clamp(int valueToClamp, int lowerBound, int upperBound) => max(lowerBound, min(upperBound, valueToClamp));
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static uint clamp(uint valueToClamp, uint lowerBound, uint upperBound) => max(lowerBound, min(upperBound, valueToClamp));
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static long clamp(long valueToClamp, long lowerBound, long upperBound) => max(lowerBound, min(upperBound, valueToClamp));
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static ulong clamp(ulong valueToClamp, ulong lowerBound, ulong upperBound) => max(lowerBound, min(upperBound, valueToClamp));
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float clamp(float valueToClamp, float lowerBound, float upperBound) => max(lowerBound, min(upperBound, valueToClamp));
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double clamp(double valueToClamp, double lowerBound, double upperBound) => max(lowerBound, min(upperBound, valueToClamp));

        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float saturate(float x) => clamp(x, 0.0f, 1.0f);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double saturate(double x) => clamp(x, 0.0, 1.0);

        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int sign(int x) => (x > 0 ? 1 : 0) - (x < 0 ? 1 : 0);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float sign(float x) => (x > 0.0f ? 1.0f : 0.0f) - (x < 0.0f ? 1.0f : 0.0f);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double sign(double x) => (x > 0.0 ? 1.0 : 0.0) - (x < 0.0 ? 1.0 : 0.0);

        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int square(int x) => x * x;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static uint square(uint x) => x * x;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float square(float x) => x * x;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double square(double x) => x * x;

        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int mad(int a, int b, int c) => a * b + c;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static uint mad(uint a, uint b, uint c) => a * b + c;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static long mad(long a, long b, long c) => a * b + c;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static ulong mad(ulong a, ulong b, ulong c) => a * b + c;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float mad(float a, float b, float c) => a * b + c;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double mad(double a, double b, double c) => a * b + c;

        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float lerp(float start, float end, float t) => start + t * (end - start);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double lerp(double start, double end, double t) => start + t * (end - start);

        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float unlerp(float start, float end, float x) => (x - start) / (end - start);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double unlerp(double start, double end, double x) => (x - start) / (end - start);

        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float remap(float srcStart, float srcEnd, float dstStart, float dstEnd, float x) => lerp(dstStart, dstEnd, unlerp(srcStart, srcEnd, x));
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double remap(double srcStart, double srcEnd, double dstStart, double dstEnd, double x) => lerp(dstStart, dstEnd, unlerp(srcStart, srcEnd, x));

        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float step(float threshold, float x) => x >= threshold ? 1.0f : 0.0f;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double step(double threshold, double x) => x >= threshold ? 1.0 : 0.0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float smoothstep(float xMin, float xMax, float x)
        {
            float t = saturate((x - xMin) / (xMax - xMin));
            return t * t * (3.0f - 2.0f * t);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double smoothstep(double xMin, double xMax, double x)
        {
            double t = saturate((x - xMin) / (xMax - xMin));
            return t * t * (3.0 - 2.0 * t);
        }

        // Rounding and remainder
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float floor(float x) => MathF.Floor(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double floor(double x) => Math.Floor(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float ceil(float x) => MathF.Ceiling(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double ceil(double x) => Math.Ceiling(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float round(float x) => MathF.Round(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double round(double x) => Math.Round(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float trunc(float x) => MathF.Truncate(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double trunc(double x) => Math.Truncate(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float frac(float x) => x - floor(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double frac(double x) => x - floor(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float fmod(float x, float y) => x % y;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double fmod(double x, double y) => x % y;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float modf(float x, out float i)
        {
            i = trunc(x);
            return x - i;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double modf(double x, out double i)
        {
            i = trunc(x);
            return x - i;
        }

        // Powers, roots, exponentials, logarithms
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float rcp(float x) => 1.0f / x;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double rcp(double x) => 1.0 / x;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float sqrt(float x) => MathF.Sqrt(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double sqrt(double x) => Math.Sqrt(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float rsqrt(float x) => 1.0f / MathF.Sqrt(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double rsqrt(double x) => 1.0 / Math.Sqrt(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float pow(float x, float y) => MathF.Pow(x, y);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double pow(double x, double y) => Math.Pow(x, y);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float exp(float x) => MathF.Exp(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double exp(double x) => Math.Exp(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float exp2(float x) => MathF.Exp(x * LN2);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double exp2(double x) => Math.Exp(x * LN2_DBL);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float exp10(float x) => MathF.Exp(x * LN10);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double exp10(double x) => Math.Exp(x * LN10_DBL);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float log(float x) => MathF.Log(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double log(double x) => Math.Log(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float log2(float x) => MathF.Log(x) * LOG2E;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double log2(double x) => Math.Log(x) * LOG2E_DBL;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float log10(float x) => MathF.Log10(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double log10(double x) => Math.Log10(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float chgsign(float x, float y) => asfloat(asuint(x) ^ (asuint(y) & 0x80000000u));

        // Trigonometry
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float degrees(float x) => x * TODEGREES;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double degrees(double x) => x * TODEGREES_DBL;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float radians(float x) => x * TORADIANS;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double radians(double x) => x * TORADIANS_DBL;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float sin(float x) => MathF.Sin(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double sin(double x) => Math.Sin(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float cos(float x) => MathF.Cos(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double cos(double x) => Math.Cos(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float tan(float x) => MathF.Tan(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double tan(double x) => Math.Tan(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float asin(float x) => MathF.Asin(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double asin(double x) => Math.Asin(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float acos(float x) => MathF.Acos(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double acos(double x) => Math.Acos(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float atan(float x) => MathF.Atan(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double atan(double x) => Math.Atan(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float atan2(float y, float x) => MathF.Atan2(y, x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double atan2(double y, double x) => Math.Atan2(y, x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float sinh(float x) => MathF.Sinh(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double sinh(double x) => Math.Sinh(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float cosh(float x) => MathF.Cosh(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double cosh(double x) => Math.Cosh(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float tanh(float x) => MathF.Tanh(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double tanh(double x) => Math.Tanh(x);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void sincos(float x, out float s, out float c)
        {
            s = MathF.Sin(x);
            c = MathF.Cos(x);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void sincos(double x, out double s, out double c)
        {
            s = Math.Sin(x);
            c = Math.Cos(x);
        }

        // Bit manipulation (pure netstandard2.1, branchless SWAR)
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int countbits(uint x)
        {
            x = x - ((x >> 1) & 0x55555555u);
            x = (x & 0x33333333u) + ((x >> 2) & 0x33333333u);
            return (int)((((x + (x >> 4)) & 0x0F0F0F0Fu) * 0x01010101u) >> 24);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int countbits(int x) => countbits((uint)x);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int countbits(ulong x) => countbits((uint)x) + countbits((uint)(x >> 32));

        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int countbits(long x) => countbits((ulong)x);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int lzcnt(uint x)
        {
            if (x == 0u) return 32;
            int n = 0;
            if ((x & 0xFFFF0000u) == 0u) { n += 16; x <<= 16; }
            if ((x & 0xFF000000u) == 0u) { n += 8; x <<= 8; }
            if ((x & 0xF0000000u) == 0u) { n += 4; x <<= 4; }
            if ((x & 0xC0000000u) == 0u) { n += 2; x <<= 2; }
            if ((x & 0x80000000u) == 0u) { n += 1; }
            return n;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int lzcnt(int x) => lzcnt((uint)x);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int lzcnt(ulong x)
        {
            uint hi = (uint)(x >> 32);
            return hi != 0u ? lzcnt(hi) : 32 + lzcnt((uint)x);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int lzcnt(long x) => lzcnt((ulong)x);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int tzcnt(uint x)
        {
            if (x == 0u) return 32;
            int n = 0;
            if ((x & 0x0000FFFFu) == 0u) { n += 16; x >>= 16; }
            if ((x & 0x000000FFu) == 0u) { n += 8; x >>= 8; }
            if ((x & 0x0000000Fu) == 0u) { n += 4; x >>= 4; }
            if ((x & 0x00000003u) == 0u) { n += 2; x >>= 2; }
            if ((x & 0x00000001u) == 0u) { n += 1; }
            return n;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int tzcnt(int x) => tzcnt((uint)x);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int tzcnt(ulong x)
        {
            uint lo = (uint)x;
            return lo != 0u ? tzcnt(lo) : 32 + tzcnt((uint)(x >> 32));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int tzcnt(long x) => tzcnt((ulong)x);

        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static uint rol(uint x, int n) => (x << n) | (x >> (32 - n));
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int rol(int x, int n) => (int)rol((uint)x, n);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static ulong rol(ulong x, int n) => (x << n) | (x >> (64 - n));
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static long rol(long x, int n) => (long)rol((ulong)x, n);

        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static uint ror(uint x, int n) => (x >> n) | (x << (32 - n));
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int ror(int x, int n) => (int)ror((uint)x, n);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static ulong ror(ulong x, int n) => (x >> n) | (x << (64 - n));
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static long ror(long x, int n) => (long)ror((ulong)x, n);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint reversebits(uint x)
        {
            x = ((x >> 1) & 0x55555555u) | ((x & 0x55555555u) << 1);
            x = ((x >> 2) & 0x33333333u) | ((x & 0x33333333u) << 2);
            x = ((x >> 4) & 0x0F0F0F0Fu) | ((x & 0x0F0F0F0Fu) << 4);
            x = ((x >> 8) & 0x00FF00FFu) | ((x & 0x00FF00FFu) << 8);
            return (x >> 16) | (x << 16);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int reversebits(int x) => (int)reversebits((uint)x);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ulong reversebits(ulong x)
        {
            return ((ulong)reversebits((uint)x) << 32) | reversebits((uint)(x >> 32));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static long reversebits(long x) => (long)reversebits((ulong)x);

        // Power-of-two & integer log2
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static bool ispow2(int x) => x > 0 && (x & (x - 1)) == 0;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static bool ispow2(uint x) => x != 0u && (x & (x - 1u)) == 0u;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int ceilpow2(int x)
        {
            unchecked
            {
                x -= 1;
                x |= x >> 1;
                x |= x >> 2;
                x |= x >> 4;
                x |= x >> 8;
                x |= x >> 16;
                return x + 1;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint ceilpow2(uint x)
        {
            unchecked
            {
                x -= 1u;
                x |= x >> 1;
                x |= x >> 2;
                x |= x >> 4;
                x |= x >> 8;
                x |= x >> 16;
                return x + 1u;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static long ceilpow2(long x)
        {
            unchecked
            {
                x -= 1L;
                x |= x >> 1;
                x |= x >> 2;
                x |= x >> 4;
                x |= x >> 8;
                x |= x >> 16;
                x |= x >> 32;
                return x + 1L;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ulong ceilpow2(ulong x)
        {
            unchecked
            {
                x -= 1UL;
                x |= x >> 1;
                x |= x >> 2;
                x |= x >> 4;
                x |= x >> 8;
                x |= x >> 16;
                x |= x >> 32;
                return x + 1UL;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int ceillog2(int x) => 32 - lzcnt(unchecked(x - 1));
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int ceillog2(uint x) => 32 - lzcnt(unchecked(x - 1u));
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int floorlog2(int x) => 31 - lzcnt(x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int floorlog2(uint x) => 31 - lzcnt(x);

        // Masking and stream compaction
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int bitmask(bool4 value)
        {
            int mask = 0;
            if (value.x) mask |= 1;
            if (value.y) mask |= 2;
            if (value.z) mask |= 4;
            if (value.w) mask |= 8;
            return mask;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe int compress(int* output, int index, int4 val, bool4 mask)
        {
            if (mask.x) output[index++] = val.x;
            if (mask.y) output[index++] = val.y;
            if (mask.z) output[index++] = val.z;
            if (mask.w) output[index++] = val.w;
            return index;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe int compress(uint* output, int index, uint4 val, bool4 mask)
        {
            if (mask.x) output[index++] = val.x;
            if (mask.y) output[index++] = val.y;
            if (mask.z) output[index++] = val.z;
            if (mask.w) output[index++] = val.w;
            return index;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe int compress(float* output, int index, float4 val, bool4 mask)
        {
            if (mask.x) output[index++] = val.x;
            if (mask.y) output[index++] = val.y;
            if (mask.z) output[index++] = val.z;
            if (mask.w) output[index++] = val.w;
            return index;
        }

        // Orthonormal basis (Duff et al. 2017 branchless frisvad-improved construction)
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void orthonormal_basis(float3 normal, out float3 basis1, out float3 basis2)
        {
            float sign = normal.z >= 0.0f ? 1.0f : -1.0f;
            float a = -1.0f / (sign + normal.z);
            float b = normal.x * normal.y * a;
            basis1 = new float3(1.0f + sign * normal.x * normal.x * a, sign * b, -sign * normal.x);
            basis2 = new float3(b, sign + normal.y * normal.y * a, -normal.y);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void orthonormal_basis(double3 normal, out double3 basis1, out double3 basis2)
        {
            double sign = normal.z >= 0.0 ? 1.0 : -1.0;
            double a = -1.0 / (sign + normal.z);
            double b = normal.x * normal.y * a;
            basis1 = new double3(1.0 + sign * normal.x * normal.x * a, sign * b, -sign * normal.x);
            basis2 = new double3(b, sign + normal.y * normal.y * a, -normal.y);
        }

        // Hashing utilities (Murmur3-style avalanche finalizer)
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static uint fold_to_uint(uint h)
        {
            unchecked
            {
                h ^= h >> 16;
                h *= 0x85EBCA6Bu;
                h ^= h >> 13;
                h *= 0xC2B2AE35u;
                h ^= h >> 16;
                return h;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static uint fold_double(double v)
        {
            ulong bits = asulong(v);
            return unchecked((uint)bits ^ (uint)(bits >> 32));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static uint2 fold_to_uint2(uint2 v) => new uint2(fold_to_uint(v.x), fold_to_uint(v.y));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static uint3 fold_to_uint3(uint3 v) => new uint3(fold_to_uint(v.x), fold_to_uint(v.y), fold_to_uint(v.z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static uint4 fold_to_uint4(uint4 v) => new uint4(fold_to_uint(v.x), fold_to_uint(v.y), fold_to_uint(v.z), fold_to_uint(v.w));

        /// <summary>Deterministic non-cryptographic buffer hash (Murmur3-32 style).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe uint hash(void* pBuffer, int numBytes, uint seed = 0)
        {
            unchecked
            {
                const uint c1 = 0xCC9E2D51u;
                const uint c2 = 0x1B873593u;
                uint h = seed ^ 0x9E3779B9u;
                byte* ptr = (byte*)pBuffer;
                int blocks = numBytes >> 2;

                for (int i = 0; i < blocks; i++)
                {
                    uint k = *(uint*)(ptr + (i << 2));
                    k *= c1;
                    k = rol(k, 15);
                    k *= c2;
                    h ^= k;
                    h = rol(h, 13);
                    h = h * 5u + 0xE6546B64u;
                }

                byte* tail = ptr + (blocks << 2);
                uint k1 = 0u;
                switch (numBytes & 3)
                {
                    case 3:
                        k1 ^= (uint)tail[2] << 16;
                        goto case 2;
                    case 2:
                        k1 ^= (uint)tail[1] << 8;
                        goto case 1;
                    case 1:
                        k1 ^= tail[0];
                        k1 *= c1;
                        k1 = rol(k1, 15);
                        k1 *= c2;
                        h ^= k1;
                        break;
                }

                h ^= (uint)numBytes;
                return fold_to_uint(h);
            }
        }
    }
}
