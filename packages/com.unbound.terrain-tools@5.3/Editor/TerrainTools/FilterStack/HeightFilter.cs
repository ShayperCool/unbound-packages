using System;
using UnityEngine;

namespace UnityEditor.TerrainTools
{
    [Serializable]
    internal class HeightFilter : Filter
    {
        [SerializeField]
        private float m_ConcavityStrength = 1f;

        [SerializeField]
        private Vector2 m_Height = new Vector2(0f, 100f);

        [SerializeField]
        private float m_HeightFeather = 0f;

        [SerializeField]
        private AnimationCurve m_RemapCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

        private Texture2D m_RemapTex;

        public override string GetDisplayName() => "Height";
        public override string GetToolTip() => "Masks the brush based on terrain elevation.";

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
            ComputeShader cs = ComputeUtility.GetComputeShader("Height");
            if (heightHandle == null || heightHandle.RT == null || cs == null)
            {
                Graphics.Blit(sourceRenderTexture, destinationRenderTexture);
                return;
            }

            float terrainSizeY = 100f;
            if (fc.vectorProperties != null && fc.vectorProperties.TryGetValue(FilterContext.Keywords.TerrainScale, out Vector4 ts) && ts.y > 1e-4f)
            {
                terrainSizeY = ts.y;
            }

            Utility.AnimationCurveToRenderTexture(m_RemapCurve, ref m_RemapTex);
            RTHandle rwOut = RTUtils.GetTempHandle(RTUtils.GetDescriptorRW(destinationRenderTexture.width, destinationRenderTexture.height, 0, FilterUtility.defaultFormat));
            try
            {
                int kernel = cs.FindKernel("HeightRemap");
                cs.SetTexture(kernel, "In_BaseMaskTex", sourceRenderTexture);
                cs.SetTexture(kernel, "In_HeightTex", heightHandle.RT);
                cs.SetTexture(kernel, "RemapTex", m_RemapTex);
                cs.SetTexture(kernel, "OutputTex", rwOut.RT);
                cs.SetVector("HeightRange", new Vector4(m_Height.x, m_Height.y, m_HeightFeather, terrainSizeY));
                cs.SetFloat("EffectStrength", m_ConcavityStrength);
                cs.SetInt("RemapTexRes", m_RemapTex.width);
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
