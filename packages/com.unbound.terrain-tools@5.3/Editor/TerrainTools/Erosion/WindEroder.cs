using System;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace UnityEditor.TerrainTools.Erosion
{
    [Serializable]
    internal class WindEroder : ITerrainEroder
    {
        [SerializeField] public TerrainFloatMinMaxValue m_WindSpeed = new TerrainFloatMinMaxValue(5f, 0f, 50f);
        [SerializeField] public float m_WindSpeedJitter = 0f;
        [SerializeField] public TerrainFloatMinMaxValue m_dt = new TerrainFloatMinMaxValue(0.05f, 0.001f, 0.5f);
        public Vector4 m_WindVel = new Vector4(1f, 0f, 0f, 0f);
        [SerializeField] public TerrainIntMinMaxValue m_Iterations = new TerrainIntMinMaxValue(50, 1, 500);
        [SerializeField] public TerrainFloatMinMaxValue m_SimulationScale = new TerrainFloatMinMaxValue(1f, 0.1f, 10f);
        [SerializeField] public TerrainFloatMinMaxValue m_DiffusionRate = new TerrainFloatMinMaxValue(0.1f, 0f, 1f);
        [SerializeField] public TerrainFloatMinMaxValue m_Viscosity = new TerrainFloatMinMaxValue(0.05f, 0f, 1f);
        [SerializeField] public int m_ProjectionSteps = 2;
        [SerializeField] public int m_DiffuseSteps = 1;
        [SerializeField] public TerrainFloatMinMaxValue m_AdvectionVelScale = new TerrainFloatMinMaxValue(1f, 0f, 5f);
        [SerializeField] public TerrainFloatMinMaxValue m_SuspensionRate = new TerrainFloatMinMaxValue(0.5f, 0f, 1f);
        [SerializeField] public TerrainFloatMinMaxValue m_DepositionRate = new TerrainFloatMinMaxValue(0.5f, 0f, 1f);
        [SerializeField] public TerrainFloatMinMaxValue m_SlopeFactor = new TerrainFloatMinMaxValue(0.5f, 0f, 1f);
        [SerializeField] public TerrainFloatMinMaxValue m_DragCoefficient = new TerrainFloatMinMaxValue(0.1f, 0f, 1f);
        [SerializeField] public TerrainFloatMinMaxValue m_ReflectionCoefficient = new TerrainFloatMinMaxValue(0.1f, 0f, 1f);
        [SerializeField] public TerrainFloatMinMaxValue m_AbrasivenessCoefficient = new TerrainFloatMinMaxValue(0.2f, 0f, 1f);
        [SerializeField] public TerrainFloatMinMaxValue m_ThermalTimeDelta = new TerrainFloatMinMaxValue(0.05f, 0.001f, 0.5f);
        [SerializeField] public int m_ThermalIterations = 3;
        [SerializeField] public float m_AngleOfRepose = 45f;

        internal RenderTexture inputHeightmap;
        internal RenderTexture outputHeightmap;

        public void ErodeHeightmap(Vector3 terrainDimensions, Rect domainRect, Vector2 texelSize, bool invertEffect = false)
        {
            if (inputHeightmap == null || outputHeightmap == null)
                return;

            ComputeShader csAeolian = ComputeUtility.GetComputeShader("Aeolian");
            if (csAeolian == null || !SystemInfo.supportsComputeShaders)
            {
                Graphics.Blit(inputHeightmap, outputHeightmap);
                return;
            }

            int w = outputHeightmap.width;
            int h = outputHeightmap.height;
            int gx = Mathf.CeilToInt(w / 8f);
            int gy = Mathf.CeilToInt(h / 8f);
            int iterations = Mathf.Clamp(m_Iterations != null ? m_Iterations.value : 1, 1, 128);

            var rFloatDesc = RTUtils.GetDescriptorRW(w, h, 0, GraphicsFormat.R32_SFloat);
            var rgFloatDesc = RTUtils.GetDescriptorRW(w, h, 0, GraphicsFormat.R32G32_SFloat);
            RTHandle h0 = null;
            RTHandle h1 = null;
            RTHandle s0 = null;
            RTHandle s1 = null;
            RTHandle v0 = null;
            RTHandle v1 = null;
            try
            {
                h0 = RTUtils.GetTempHandle(rFloatDesc);
                h1 = RTUtils.GetTempHandle(rFloatDesc);
                s0 = RTUtils.GetTempHandle(rFloatDesc);
                s1 = RTUtils.GetTempHandle(rFloatDesc);
                v0 = RTUtils.GetTempHandle(rgFloatDesc);
                v1 = RTUtils.GetTempHandle(rgFloatDesc);
                HeightmapUnpack.Blit(inputHeightmap, h0.RT);
                Graphics.Blit(Texture2D.blackTexture, s0.RT);
                using (new ActiveRenderTextureScope(v0.RT))
                {
                    GL.Clear(false, true, new Color(m_WindVel.x, m_WindVel.y, 0f, 1f));
                }

                int kDrag = csAeolian.FindKernel("ApplyHeightfieldDrag");
                int kErode = csAeolian.FindKernel("WindSedimentErode");
                float dt = m_dt != null && m_dt.value > 0f ? m_dt.value : 0.05f;
                csAeolian.SetFloat("AbrasivenessCoefficient", m_AbrasivenessCoefficient != null ? m_AbrasivenessCoefficient.value : 0.2f);
                csAeolian.SetFloat("DepositionRate", m_DepositionRate != null ? m_DepositionRate.value : 0.5f);
                csAeolian.SetFloat("DragCoefficient", m_DragCoefficient != null ? m_DragCoefficient.value : 0.1f);
                csAeolian.SetFloat("ReflectionCoefficient", m_ReflectionCoefficient != null ? m_ReflectionCoefficient.value : 0.1f);
                csAeolian.SetFloat("SlopeFactor", m_SlopeFactor != null ? m_SlopeFactor.value : 0.5f);
                csAeolian.SetFloat("SuspensionRate", (m_SuspensionRate != null ? m_SuspensionRate.value : 0.5f) * (invertEffect ? -1f : 1f));
                csAeolian.SetVector("DomainDim", new Vector4(w, h, 0f, 0f));
                csAeolian.SetVector("terrainScale", new Vector4(terrainDimensions.x, terrainDimensions.y, terrainDimensions.z, 1f));
                csAeolian.SetFloat("dt", dt);
                csAeolian.SetVector("dxdy", new Vector4(Mathf.Max(texelSize.x, 1e-4f), Mathf.Max(texelSize.y, 1e-4f), 0f, 0f));

                for (int i = 0; i < iterations; i++)
                {
                    csAeolian.SetTexture(kDrag, "WindVel", v0.RT);
                    csAeolian.SetTexture(kDrag, "OutWindVel", v1.RT);
                    csAeolian.Dispatch(kDrag, gx, gy, 1);

                    csAeolian.SetTexture(kErode, "InHeightMap", h0.RT);
                    csAeolian.SetTexture(kErode, "OutHeightMap", h1.RT);
                    csAeolian.SetTexture(kErode, "InSediment", s0.RT);
                    csAeolian.SetTexture(kErode, "OutSediment", s1.RT);
                    csAeolian.SetTexture(kErode, "WindVel", v1.RT);
                    csAeolian.Dispatch(kErode, gx, gy, 1);

                    (h0, h1) = (h1, h0);
                    (s0, s1) = (s1, s0);
                    (v0, v1) = (v1, v0);
                }

                HeightmapUnpack.PackBlit(h0.RT, outputHeightmap);
            }
            finally
            {
                if (v1 != null) RTUtils.Release(v1);
                if (v0 != null) RTUtils.Release(v0);
                if (s1 != null) RTUtils.Release(s1);
                if (s0 != null) RTUtils.Release(s0);
                if (h1 != null) RTUtils.Release(h1);
                if (h0 != null) RTUtils.Release(h0);
            }
        }

        public void ResetTool() { }
    }
}
