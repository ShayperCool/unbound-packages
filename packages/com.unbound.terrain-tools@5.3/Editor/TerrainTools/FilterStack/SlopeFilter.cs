using System;
using UnityEngine;

namespace UnityEditor.TerrainTools
{
    [Serializable]
    internal class SlopeFilter : Filter
    {
        [SerializeField]
        private float m_Epsilon = 1f;

        [SerializeField]
        private float m_FilterStrength = 1f;

        [SerializeField]
        private AnimationCurve m_RemapCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

        private Texture2D m_RemapTex;

        public override string GetDisplayName() => "Slope";
        public override string GetToolTip() => "Masks the brush based on terrain slope angle.";

        public override void OnDisable()
        {
            if (m_RemapTex != null)
            {
                UnityEngine.Object.DestroyImmediate(m_RemapTex);
                m_RemapTex = null;
            }
        }

        protected override void OnEval(FilterContext fc, RenderTexture sourceRenderTexture, RenderTexture destinationRenderTexture)
        {
            RTHandle heightHandle = fc?.rtHandleCollection?[FilterContext.Keywords.Heightmap];
            ComputeShader cs = ComputeUtility.GetComputeShader("Slope");
            if (heightHandle == null || heightHandle.RT == null || cs == null)
            {
                Graphics.Blit(sourceRenderTexture, destinationRenderTexture);
                return;
            }

            Utility.AnimationCurveToRenderTexture(m_RemapCurve, ref m_RemapTex);
            RTHandle rwOut = RTUtils.GetTempHandle(RTUtils.GetDescriptorRW(destinationRenderTexture.width, destinationRenderTexture.height, 0, FilterUtility.defaultFormat));
            try
            {
                int kernel = cs.FindKernel("GradientMultiply");
                Vector4 terrainDim = new Vector4(100f, 100f, 100f, 1f);
                if (fc.vectorProperties != null && fc.vectorProperties.TryGetValue(FilterContext.Keywords.TerrainScale, out Vector4 ts))
                    terrainDim = ts;

                cs.SetTexture(kernel, "In_BaseMaskTex", sourceRenderTexture);
                cs.SetTexture(kernel, "In_HeightTex", heightHandle.RT);
                cs.SetTexture(kernel, "RemapTex", m_RemapTex);
                cs.SetTexture(kernel, "OutputTex", rwOut.RT);
                cs.SetFloat("EffectStrength", m_FilterStrength);
                cs.SetInt("RemapTexRes", m_RemapTex.width);
                cs.SetVector("TerrainDimensions", terrainDim);
                cs.SetVector("TextureResolution", new Vector4(destinationRenderTexture.width, destinationRenderTexture.height, m_Epsilon, 0f));
                cs.Dispatch(kernel, Mathf.CeilToInt(destinationRenderTexture.width / 8f), Mathf.CeilToInt(destinationRenderTexture.height / 8f), 1);
                Graphics.Blit(rwOut.RT, destinationRenderTexture);
            }
            finally
            {
                RTUtils.Release(rwOut);
            }
        }
    }
}
