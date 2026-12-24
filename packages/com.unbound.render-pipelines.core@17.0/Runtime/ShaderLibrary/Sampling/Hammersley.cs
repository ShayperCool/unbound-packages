// Clean-room Hammersley 2D low-discrepancy sequence table initializer & GPU constant binder.
using UnityEngine;

namespace UnityEngine.Rendering
{
    public static partial class Hammersley
    {
        private static bool s_Initialized;
        private static readonly Vector4[] s_Hammersley2dSeq16 = new Vector4[16];
        private static readonly Vector4[] s_Hammersley2dSeq32 = new Vector4[32];
        private static readonly Vector4[] s_Hammersley2dSeq64 = new Vector4[64];
        private static readonly Vector4[] s_Hammersley2dSeq256 = new Vector4[256];

        private static readonly int s_Seq16Id = Shader.PropertyToID("_Hammersley2dSeq16");
        private static readonly int s_Seq32Id = Shader.PropertyToID("_Hammersley2dSeq32");
        private static readonly int s_Seq64Id = Shader.PropertyToID("_Hammersley2dSeq64");
        private static readonly int s_Seq256Id = Shader.PropertyToID("_Hammersley2dSeq256");

        private static float RadicalInverseBase2(uint bits)
        {
            bits = (bits << 16) | (bits >> 16);
            bits = ((bits & 0x55555555u) << 1) | ((bits & 0xAAAAAAAAu) >> 1);
            bits = ((bits & 0x33333333u) << 2) | ((bits & 0xCCCCCCCCu) >> 2);
            bits = ((bits & 0x0F0F0F0Fu) << 4) | ((bits & 0xF0F0F0F0u) >> 4);
            bits = ((bits & 0x00FF00FFu) << 8) | ((bits & 0xFF00FF00u) >> 8);
            return bits * 2.3283064365386963e-10f;
        }

        private static void FillSequence(Vector4[] dst)
        {
            float invN = 1.0f / dst.Length;
            for (int i = 0; i < dst.Length; i++)
                dst[i] = new Vector4(i * invN, RadicalInverseBase2((uint)i), 0f, 0f);
        }

        public static void Initialize()
        {
            if (s_Initialized)
                return;
            FillSequence(s_Hammersley2dSeq16);
            FillSequence(s_Hammersley2dSeq32);
            FillSequence(s_Hammersley2dSeq64);
            FillSequence(s_Hammersley2dSeq256);
            s_Initialized = true;
        }

        public static void BindConstants(CommandBuffer cmd, ComputeShader cs)
        {
            if (cmd == null || cs == null)
                return;
            if (!s_Initialized)
                Initialize();
            cmd.SetComputeVectorArrayParam(cs, s_Seq16Id, s_Hammersley2dSeq16);
            cmd.SetComputeVectorArrayParam(cs, s_Seq32Id, s_Hammersley2dSeq32);
            cmd.SetComputeVectorArrayParam(cs, s_Seq64Id, s_Hammersley2dSeq64);
            cmd.SetComputeVectorArrayParam(cs, s_Seq256Id, s_Hammersley2dSeq256);
        }
    }
}
