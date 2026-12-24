using System;
using System.Runtime.CompilerServices;

namespace UnityEngine.U2D.Animation
{
    // The palette is borrowed for one batch and never escapes its caller's fixed/stack scope.
    internal readonly unsafe ref struct BoneDeformBatchedJob
    {
        private readonly Matrix4x4* m_Matrices;
        private readonly int m_Count;

        public BoneDeformBatchedJob(Matrix4x4* matrices, int count)
        {
            m_Matrices = matrices;
            m_Count = count;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private Vector3 Contribution(int index, float weight, Vector3 value, bool point)
        {
            if (weight <= 0f || (uint)index >= (uint)m_Count)
                return default;

            ref Matrix4x4 m = ref m_Matrices[index];
            return (point ? m.MultiplyPoint3x4(value) : m.MultiplyVector(value)) * weight;
        }

        // Transform each input before weighting. Blending the matrices first changes
        // the rounded coordinates at triangle edges and texture sampling boundaries.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private Vector3 Blend(Vector3 value, in BoneWeight weights, bool point)
        {
            return Contribution(weights.boneIndex0, weights.weight0, value, point)
                 + Contribution(weights.boneIndex1, weights.weight1, value, point)
                 + Contribution(weights.boneIndex2, weights.weight2, value, point)
                 + Contribution(weights.boneIndex3, weights.weight3, value, point);
        }

        public Vector3 Position(Vector3 position, in BoneWeight weights) => Blend(position, weights, true);

        public Vector4 Tangent(Vector4 tangent, in BoneWeight weights)
        {
            Vector3 t = Blend(tangent, weights, false);
            // A zero-length tangent produces NaN xyz in 10.2. Keep its handedness.
            t *= 1f / MathF.Sqrt(Vector3.Dot(t, t));
            return new Vector4(t.x, t.y, t.z, tangent.w);
        }

        public Vector3 Normal(Vector3 normal, in BoneWeight weights)
        {
            // Cofactor of the blended linear transform, including mirrored scales.
            Vector3 x = Blend(Vector3.right, weights, false);
            Vector3 y = Blend(Vector3.up, weights, false);
            Vector3 z = Blend(Vector3.forward, weights, false);
            Vector3 n = Vector3.Cross(y, z) * normal.x
                      + Vector3.Cross(z, x) * normal.y
                      + Vector3.Cross(x, y) * normal.z;
            float lengthSquared = Vector3.Dot(n, n);
            return lengthSquared > 1e-12f ? n * (1f / MathF.Sqrt(lengthSquared)) : normal;
        }
    }
}
