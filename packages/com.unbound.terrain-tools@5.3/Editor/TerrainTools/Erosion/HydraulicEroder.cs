using System;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace UnityEditor.TerrainTools.Erosion
{
    [Serializable]
    internal class HydraulicEroder : ITerrainEroder
    {
        [SerializeField] public HydraulicErosionSettings m_ErosionSettings = new HydraulicErosionSettings();
        [SerializeField] private bool m_ShowControls = true;
        [SerializeField] private bool m_ShowAdvancedUI = false;
        [SerializeField] private bool m_ShowThermalUI = false;
        [SerializeField] private bool m_ShowWaterUI = false;
        [SerializeField] private bool m_ShowSedimentUI = false;
        [SerializeField] private bool m_ShowRiverBankUI = false;

        internal RenderTexture inputHeightmap;
        internal RenderTexture outputHeightmap;

        public void ErodeHeightmap(Vector3 terrainDimensions, Rect domainRect, Vector2 texelSize, bool invertEffect = false)
        {
            if (inputHeightmap == null || outputHeightmap == null)
                return;

            ComputeShader cs = ComputeUtility.GetComputeShader("Hydraulic");
            if (cs == null || !SystemInfo.supportsComputeShaders)
            {
                Graphics.Blit(inputHeightmap, outputHeightmap);
                return;
            }

            int w = outputHeightmap.width;
            int h = outputHeightmap.height;
            int gx = Mathf.CeilToInt(w / 8f);
            int gy = Mathf.CeilToInt(h / 8f);
            int iterations = Mathf.Clamp(m_ErosionSettings != null && m_ErosionSettings.m_HydroIterations != null ? m_ErosionSettings.m_HydroIterations.value : 1, 1, 256);

            var rFloatDesc = RTUtils.GetDescriptorRW(w, h, 0, GraphicsFormat.R32_SFloat);
            var rgFloatDesc = RTUtils.GetDescriptorRW(w, h, 0, GraphicsFormat.R32G32_SFloat);
            var rgbaFloatDesc = RTUtils.GetDescriptorRW(w, h, 0, GraphicsFormat.R32G32B32A32_SFloat);

            RTHandle h0 = null;
            RTHandle h1 = null;
            RTHandle w0 = null;
            RTHandle w1 = null;
            RTHandle v0 = null;
            RTHandle v1 = null;
            RTHandle f0 = null;
            RTHandle f1 = null;
            RTHandle s0 = null;
            RTHandle s1 = null;
            RTHandle eroded = null;
            try
            {
                h0 = RTUtils.GetTempHandle(rFloatDesc);
                h1 = RTUtils.GetTempHandle(rFloatDesc);
                w0 = RTUtils.GetTempHandle(rFloatDesc);
                w1 = RTUtils.GetTempHandle(rFloatDesc);
                v0 = RTUtils.GetTempHandle(rgFloatDesc);
                v1 = RTUtils.GetTempHandle(rgFloatDesc);
                f0 = RTUtils.GetTempHandle(rgbaFloatDesc);
                f1 = RTUtils.GetTempHandle(rgbaFloatDesc);
                s0 = RTUtils.GetTempHandle(rFloatDesc);
                s1 = RTUtils.GetTempHandle(rFloatDesc);
                eroded = RTUtils.GetTempHandle(rFloatDesc);
                // 5.3.4 Vulkan/GLES3 fix: unpack packed terrain heights to plain floats before compute dispatch.
                HeightmapUnpack.Blit(inputHeightmap, h0.RT);
                Graphics.Blit(Texture2D.blackTexture, w0.RT);
                Graphics.Blit(Texture2D.blackTexture, v0.RT);
                Graphics.Blit(Texture2D.blackTexture, f0.RT);
                Graphics.Blit(Texture2D.blackTexture, s0.RT);

                int kFlow = cs.FindKernel("SimulateWaterFlow");
                int kErode = cs.FindKernel("HydraulicErosion");
                float dt = m_ErosionSettings != null && m_ErosionSettings.m_HydroTimeDelta != null && m_ErosionSettings.m_HydroTimeDelta.value > 0f ? m_ErosionSettings.m_HydroTimeDelta.value : 0.05f;
                float g = m_ErosionSettings != null ? Mathf.Abs(m_ErosionSettings.m_GravitationalConstant) : 9.81f;
                float effectScalar = invertEffect ? -1f : 1f;

                cs.SetFloat("DT", dt);
                cs.SetFloat("EffectScalar", effectScalar);
                cs.SetVector("RiverBedScalars", new Vector4(0.5f, 0.5f, 0.5f, 0.5f));
                cs.SetVector("SedimentScalars", new Vector4(0.5f, 0.5f, 0.5f, 0.02f));
                cs.SetVector("WaterTransportScalars", new Vector4(0.5f, 0.25f, g, 0.5f));
                cs.SetVector("dxdy", new Vector4(Mathf.Max(texelSize.x, 1e-4f), Mathf.Max(texelSize.y, 1e-4f), 0f, 0f));
                cs.SetVector("terrainDim", new Vector4(terrainDimensions.x, terrainDimensions.y, terrainDimensions.z, 1f));
                cs.SetVector("texDim", new Vector4(w, h, 1f / w, 1f / h));

                for (int i = 0; i < iterations; i++)
                {
                    cs.SetTexture(kFlow, "TerrainHeightPrev", h0.RT);
                    cs.SetTexture(kFlow, "WaterPrev", w0.RT);
                    cs.SetTexture(kFlow, "Water", w1.RT);
                    cs.SetTexture(kFlow, "WaterVel", v1.RT);
                    cs.SetTexture(kFlow, "FluxPrev", f0.RT);
                    cs.SetTexture(kFlow, "Flux", f1.RT);
                    cs.SetTexture(kFlow, "PrecipMask", Texture2D.whiteTexture);
                    cs.Dispatch(kFlow, gx, gy, 1);

                    cs.SetTexture(kErode, "TerrainHeightPrev", h0.RT);
                    cs.SetTexture(kErode, "TerrainHeight", h1.RT);
                    cs.SetTexture(kErode, "WaterVelPrev", v1.RT);
                    cs.SetTexture(kErode, "SedimentPrev", s0.RT);
                    cs.SetTexture(kErode, "Sediment", s1.RT);
                    cs.SetTexture(kErode, "Hardness", Texture2D.whiteTexture);
                    cs.SetTexture(kErode, "Collision", Texture2D.blackTexture);
                    cs.SetTexture(kErode, "Eroded", eroded.RT);
                    cs.Dispatch(kErode, gx, gy, 1);

                    (h0, h1) = (h1, h0);
                    (w0, w1) = (w1, w0);
                    (v0, v1) = (v1, v0);
                    (f0, f1) = (f1, f0);
                    (s0, s1) = (s1, s0);
                }

                HeightmapUnpack.PackBlit(h0.RT, outputHeightmap);
            }
            finally
            {
                if (eroded != null) RTUtils.Release(eroded);
                if (s1 != null) RTUtils.Release(s1);
                if (s0 != null) RTUtils.Release(s0);
                if (f1 != null) RTUtils.Release(f1);
                if (f0 != null) RTUtils.Release(f0);
                if (v1 != null) RTUtils.Release(v1);
                if (v0 != null) RTUtils.Release(v0);
                if (w1 != null) RTUtils.Release(w1);
                if (w0 != null) RTUtils.Release(w0);
                if (h1 != null) RTUtils.Release(h1);
                if (h0 != null) RTUtils.Release(h0);
            }
        }

        public void ResetTool() { m_ErosionSettings = new HydraulicErosionSettings(); }
    }
}
