// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
using System.Runtime.CompilerServices;
using Unity.IL2CPP.CompilerServices;

namespace Unity.Mathematics
{
    [Il2CppEagerStaticClassConstruction]
    public static class svd
    {
        public const float k_EpsilonDeterminant = 1e-6f;
        public const float k_EpsilonRCP = 1e-9f;
        public const float k_EpsilonNormalSqrt = 1e-15f;
        public const float k_EpsilonNormal = 1e-30f;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void JacobiRotate(ref float s_pp, ref float s_qq, ref float s_pq, ref float s_pr, ref float s_qr, ref float3 vp, ref float3 vq)
        {
            if (math.abs(s_pq) <= k_EpsilonNormalSqrt)
                return;

            float tau = (s_qq - s_pp) / (2.0f * s_pq);
            float t = tau >= 0.0f
                ? 1.0f / (tau + math.sqrt(1.0f + tau * tau))
                : -1.0f / (-tau + math.sqrt(1.0f + tau * tau));
            float c = math.rsqrt(1.0f + t * t);
            float s = t * c;

            float app = c * c * s_pp - 2.0f * s * c * s_pq + s * s * s_qq;
            float aqq = s * s * s_pp + 2.0f * s * c * s_pq + c * c * s_qq;
            float apr = c * s_pr - s * s_qr;
            float aqr = s * s_pr + c * s_qr;

            s_pp = app;
            s_qq = aqq;
            s_pq = 0.0f;
            s_pr = apr;
            s_qr = aqr;

            float3 newVp = c * vp - s * vq;
            float3 newVq = s * vp + c * vq;
            vp = newVp;
            vq = newVq;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void DecomposeSVD(float3x3 a, out float3x3 u, out float3 sigma, out float3x3 v)
        {
            // Form symmetric matrix S = A^T * A
            float s00 = math.dot(a.c0, a.c0);
            float s11 = math.dot(a.c1, a.c1);
            float s22 = math.dot(a.c2, a.c2);
            float s01 = math.dot(a.c0, a.c1);
            float s02 = math.dot(a.c0, a.c2);
            float s12 = math.dot(a.c1, a.c2);

            float3 v0 = new float3(1.0f, 0.0f, 0.0f);
            float3 v1 = new float3(0.0f, 1.0f, 0.0f);
            float3 v2 = new float3(0.0f, 0.0f, 1.0f);

            // 5 cyclic Jacobi sweeps diagonalize 3x3 symmetric S to float32 precision
            for (int sweep = 0; sweep < 5; sweep++)
            {
                JacobiRotate(ref s00, ref s11, ref s01, ref s02, ref s12, ref v0, ref v1);
                JacobiRotate(ref s00, ref s22, ref s02, ref s01, ref s12, ref v0, ref v2);
                JacobiRotate(ref s11, ref s22, ref s12, ref s01, ref s02, ref v1, ref v2);
            }

            // B = A * V
            float3 b0 = math.mul(a, v0);
            float3 b1 = math.mul(a, v1);
            float3 b2 = math.mul(a, v2);

            float n0 = math.dot(b0, b0);
            float n1 = math.dot(b1, b1);
            float n2 = math.dot(b2, b2);

            // Sort columns descending by norm squared (preserving det(V) = +1 by negating one column on swap)
            if (n0 < n1)
            {
                (n0, n1) = (n1, n0);
                (b0, b1) = (b1, -b0);
                (v0, v1) = (v1, -v0);
            }
            if (n0 < n2)
            {
                (n0, n2) = (n2, n0);
                (b0, b2) = (b2, -b0);
                (v0, v2) = (v2, -v0);
            }
            if (n1 < n2)
            {
                (n1, n2) = (n2, n1);
                (b1, b2) = (b2, -b1);
                (v1, v2) = (v2, -v1);
            }

            // Orthonormalize B into proper rotation U (det(U) = +1)
            float3 u0, u1, u2;
            float sig0, sig1, sig2;

            if (n0 > k_EpsilonNormal)
            {
                float inv0 = math.rsqrt(n0);
                u0 = b0 * inv0;
                sig0 = n0 * inv0;

                float3 b1Ortho = b1 - math.dot(u0, b1) * u0;
                float n1Ortho = math.dot(b1Ortho, b1Ortho);
                if (n1Ortho > k_EpsilonNormal)
                {
                    float inv1 = math.rsqrt(n1Ortho);
                    u1 = b1Ortho * inv1;
                    sig1 = math.dot(u1, b1);
                    u2 = math.cross(u0, u1);
                    sig2 = math.dot(u2, b2);
                }
                else
                {
                    math.orthonormal_basis(u0, out u1, out u2);
                    // Ensure right-handed frame: cross(u0, u1) == u2
                    u2 = math.cross(u0, u1);
                    sig1 = 0.0f;
                    sig2 = 0.0f;
                }
            }
            else
            {
                u0 = new float3(1.0f, 0.0f, 0.0f);
                u1 = new float3(0.0f, 1.0f, 0.0f);
                u2 = new float3(0.0f, 0.0f, 1.0f);
                sig0 = 0.0f;
                sig1 = 0.0f;
                sig2 = 0.0f;
            }

            u = new float3x3(u0, u1, u2);
            sigma = new float3(sig0, sig1, sig2);
            v = new float3x3(v0, v1, v2);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 svdInverse(float3x3 a)
        {
            DecomposeSVD(a, out float3x3 u, out float3 s, out float3x3 v);
            float3 invS = new float3(
                math.abs(s.x) > k_EpsilonDeterminant ? 1.0f / s.x : 0.0f,
                math.abs(s.y) > k_EpsilonDeterminant ? 1.0f / s.y : 0.0f,
                math.abs(s.z) > k_EpsilonDeterminant ? 1.0f / s.z : 0.0f);
            return math.mul(math.mulScale(v, invS), math.transpose(u));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static quaternion svdRotation(float3x3 a)
        {
            DecomposeSVD(a, out float3x3 u, out _, out float3x3 v);
            float3x3 r = math.mul(u, math.transpose(v));
            return math.normalizesafe(new quaternion(r));
        }
    }
}
