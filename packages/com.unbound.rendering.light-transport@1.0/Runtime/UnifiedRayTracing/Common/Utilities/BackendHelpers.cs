namespace UnityEngine.Rendering.UnifiedRayTracing
{
    internal static class BackendHelpers
    {
        public static uint DivUp(uint value, uint divisor)
        {
            return (value + divisor - 1u) / divisor;
        }

        public static int DivUp(int value, int divisor)
        {
            return (value + divisor - 1) / divisor;
        }

        public static ulong AlignUp(ulong value, ulong alignment)
        {
            return (value + alignment - 1ul) & ~(alignment - 1ul);
        }

        /// <summary>
        /// Computes the inverse-transpose normal matrix transposed for HLSL row-major mul(M, v)
        /// (which equals M.inverse in Unity's column-major Matrix4x4 storage).
        /// </summary>
        public static Matrix4x4 ComputeNormalMatrixForHlsl(in Matrix4x4 localToWorld)
        {
            Matrix4x4 inv = localToWorld.inverse;
            // Zero translation row/column so only the 3x3 normal transform applies.
            inv.m03 = 0f;
            inv.m13 = 0f;
            inv.m23 = 0f;
            inv.m30 = 0f;
            inv.m31 = 0f;
            inv.m32 = 0f;
            inv.m33 = 1f;
            return inv;
        }
    }
}
