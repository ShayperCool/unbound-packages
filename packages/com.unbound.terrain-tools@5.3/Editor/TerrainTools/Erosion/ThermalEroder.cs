using System;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace UnityEditor.TerrainTools.Erosion
{
    [Serializable]
    internal class ThermalEroder : ITerrainEroder
    {
        [SerializeField] public int m_AddHeightAmt = 10;
        [SerializeField] public int m_ReposeJitter = 0;
        [SerializeField] public float m_ReposeNoiseScale = 0.5f;
        [SerializeField] public float m_ReposeNoiseAmount = 1f;
        [SerializeField] public Vector2 m_AngleOfRepose = new Vector2(35f, 45f);
        [SerializeField] public float m_dt = 0.0025f;
        [SerializeField] public int m_ThermalIterations = 50;
        [SerializeField] public int m_MatPreset = 8;

        internal RenderTexture inputHeightmap;
        internal RenderTexture outputHeightmap;

        public void ErodeHeightmap(Vector3 terrainDimensions, Rect domainRect, Vector2 texelSize, bool invertEffect = false)
        {
            if (inputHeightmap == null || outputHeightmap == null)
                return;

            ComputeShader cs = ComputeUtility.GetComputeShader("Thermal");
            if (cs == null || !SystemInfo.supportsComputeShaders)
            {
                Graphics.Blit(inputHeightmap, outputHeightmap);
                return;
            }

            int w = outputHeightmap.width;
            int h = outputHeightmap.height;
            int gx = Mathf.CeilToInt(w / 8f);
            int gy = Mathf.CeilToInt(h / 8f);
            int iterations = Mathf.Clamp(m_ThermalIterations, 1, 256);

            var rFloatDesc = RTUtils.GetDescriptorRW(w, h, 0, GraphicsFormat.R32_SFloat);
            RTHandle h0 = null;
            RTHandle h1 = null;
            RTHandle s0 = null;
            RTHandle s1 = null;
            try
            {
                h0 = RTUtils.GetTempHandle(rFloatDesc);
                h1 = RTUtils.GetTempHandle(rFloatDesc);
                s0 = RTUtils.GetTempHandle(rFloatDesc);
                s1 = RTUtils.GetTempHandle(rFloatDesc);
                HeightmapUnpack.Blit(inputHeightmap, h0.RT);
                Graphics.Blit(Texture2D.blackTexture, s0.RT);

                int kernel = cs.FindKernel("ThermalErosion");
                cs.SetFloat("EffectScalar", invertEffect ? -1f : 1f);
                cs.SetFloat("InvDiagMag", 1f / Mathf.Sqrt(2f));
                cs.SetVector("angleOfRepose", new Vector4(m_AngleOfRepose.x, m_AngleOfRepose.y, 0f, 0f));
                cs.SetFloat("dt", m_dt);
                cs.SetVector("dxdy", new Vector4(Mathf.Max(texelSize.x, 1e-4f), Mathf.Max(texelSize.y, 1e-4f), 0f, 0f));
                cs.SetVector("terrainDim", new Vector4(terrainDimensions.x, terrainDimensions.y, terrainDimensions.z, 1f));
                cs.SetVector("texDim", new Vector4(w, h, 1f / w, 1f / h));

                for (int i = 0; i < iterations; i++)
                {
                    cs.SetTexture(kernel, "TerrainHeightPrev", h0.RT);
                    cs.SetTexture(kernel, "TerrainHeight", h1.RT);
                    cs.SetTexture(kernel, "SedimentPrev", s0.RT);
                    cs.SetTexture(kernel, "Sediment", s1.RT);
                    cs.SetTexture(kernel, "Collision", Texture2D.blackTexture);
                    cs.SetTexture(kernel, "Hardness", Texture2D.whiteTexture);
                    cs.SetTexture(kernel, "ReposeMask", Texture2D.whiteTexture);
                    cs.Dispatch(kernel, gx, gy, 1);

                    (h0, h1) = (h1, h0);
                    (s0, s1) = (s1, s0);
                }

                HeightmapUnpack.PackBlit(h0.RT, outputHeightmap);
            }
            finally
            {
                if (s1 != null) RTUtils.Release(s1);
                if (s0 != null) RTUtils.Release(s0);
                if (h1 != null) RTUtils.Release(h1);
                if (h0 != null) RTUtils.Release(h0);
            }
        }

        public void ResetTool()
        {
            m_AddHeightAmt = 10;
            m_ThermalIterations = 50;
            m_dt = 0.0025f;
        }
    }
}
