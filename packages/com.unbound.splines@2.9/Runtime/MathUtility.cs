using Unity.Mathematics;

namespace UnityEngine.Splines
{
    internal static class MathUtility
    {
        public static bool All(float4x4 a, float4x4 b)
        {
            return math.all(a.c0 == b.c0)
                && math.all(a.c1 == b.c1)
                && math.all(a.c2 == b.c2)
                && math.all(a.c3 == b.c3);
        }

        public static float3 MultiplyVector(float4x4 matrix, float3 vector)
        {
            return math.rotate(matrix, vector);
        }

        public static quaternion ExtractOrthonormalRotation(float4x4 matrix)
        {
            float3 c0 = matrix.c0.xyz;
            float3 c1 = matrix.c1.xyz;
            float3 c2 = matrix.c2.xyz;

            float l0 = math.length(c0);
            float l1 = math.length(c1);
            float l2 = math.length(c2);

            if (l0 <= 1e-6f || l1 <= 1e-6f || l2 <= 1e-6f)
                return quaternion.identity;

            float3 x = c0 / l0;
            float3 y = c1 / l1;
            float3 z = c2 / l2;

            // Ensure right-handed orthonormal basis via Gram-Schmidt
            z = math.cross(x, y);
            float lz = math.length(z);
            if (lz <= 1e-6f)
                return quaternion.identity;
            z /= lz;
            // Preserve handedness if determinant was negative
            if (math.dot(z, c2) < 0f)
                z = -z;
            y = math.cross(z, x);
            float ly = math.length(y);
            if (ly <= 1e-6f)
                return quaternion.identity;
            y /= ly;

            var rotMat = new float3x3(x, y, z);
            if (math.determinant(rotMat) < 0f)
                rotMat.c2 = -rotMat.c2;

            quaternion q = new quaternion(rotMat);
            return math.lengthsq(q.value) > 1e-12f && !math.any(math.isnan(q.value))
                ? math.normalize(q)
                : quaternion.identity;
        }

        public static float3 SafeNormalize(float3 v, float3 fallback)
        {
            float lenSq = math.lengthsq(v);
            if (lenSq <= 1e-12f)
                return fallback;
            return v * math.rsqrt(lenSq);
        }

        public static float3 Orthogonalize(float3 vec, float3 normal)
        {
            float3 proj = vec - math.dot(vec, normal) * normal;
            float lenSq = math.lengthsq(proj);
            if (lenSq > 1e-10f)
                return proj * math.rsqrt(lenSq);

            // Pick a deterministic perpendicular fallback
            float3 refAxis = math.abs(normal.y) < 0.9f ? new float3(0f, 1f, 0f) : new float3(1f, 0f, 0f);
            float3 perp = math.cross(normal, refAxis);
            float perpLenSq = math.lengthsq(perp);
            return perpLenSq > 1e-10f ? perp * math.rsqrt(perpLenSq) : new float3(0f, 1f, 0f);
        }

        public static float3 RotateAroundAxis(float3 v, float3 unitAxis, float angleRad)
        {
            math.sincos(angleRad, out float s, out float c);
            return v * c + math.cross(unitAxis, v) * s + unitAxis * (math.dot(unitAxis, v) * (1f - c));
        }

        public static bool Approximately(float a, float b, float eps = 1e-5f)
        {
            return math.abs(a - b) <= eps;
        }
    }
}
