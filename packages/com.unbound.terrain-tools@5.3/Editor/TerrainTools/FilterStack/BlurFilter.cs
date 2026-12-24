using System;
using UnityEngine;

namespace UnityEditor.TerrainTools
{
    [Serializable]
    internal class BlurFilter : Filter
    {
        private static Material s_BlurMaterial;
        private static readonly int s_BlurDirectionId = Shader.PropertyToID("_BlurDirection");
        private static readonly int s_KernelSizeId = Shader.PropertyToID("_KernelSize");

        [SerializeField]
        private int m_Amount = 1;

        [SerializeField]
        private float m_Direction = 0f;

        public override string GetDisplayName() => "Blur";
        public override string GetToolTip() => "Blurs the brush mask using a two-pass separable Gaussian blur.";

        private static Material GetBlurMaterial()
        {
            if (s_BlurMaterial == null)
            {
                Shader shader = Shader.Find("Hidden/TerrainTools/Blur");
                if (shader != null)
                    s_BlurMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }
            return s_BlurMaterial;
        }

        protected override void OnEval(FilterContext fc, RenderTexture sourceRenderTexture, RenderTexture destinationRenderTexture)
        {
            Material mat = GetBlurMaterial();
            if (mat == null || m_Amount <= 0)
            {
                Graphics.Blit(sourceRenderTexture, destinationRenderTexture);
                return;
            }

            RTHandle temp = RTUtils.GetTempHandle(destinationRenderTexture.width, destinationRenderTexture.height, 0, FilterUtility.defaultFormat);
            try
            {
                mat.SetInt(s_KernelSizeId, Mathf.Clamp(m_Amount, 1, 8));
                mat.SetVector(s_BlurDirectionId, new Vector4(1f, 0f, m_Direction, 0f));
                Graphics.Blit(sourceRenderTexture, temp.RT, mat, 0);
                mat.SetVector(s_BlurDirectionId, new Vector4(0f, 1f, m_Direction, 0f));
                Graphics.Blit(temp.RT, destinationRenderTexture, mat, 0);
            }
            finally
            {
                RTUtils.Release(temp);
            }
        }
    }
}
