using System;
using UnityEngine;

namespace UnityEditor.TerrainTools
{
    [Serializable]
    internal class ConcavityFilter : Filter
    {
        private static Material s_ConcavityMaterial;
        private static readonly int s_HeightmapId = Shader.PropertyToID("_Heightmap");
        private static readonly int s_RemapTexId = Shader.PropertyToID("_RemapTex");
        private static readonly int s_EpsilonId = Shader.PropertyToID("_ConcavityEpsilon");
        private static readonly int s_ScalarId = Shader.PropertyToID("_ConcavityScalar");
        private static readonly int s_StrengthId = Shader.PropertyToID("_EffectStrength");

        [SerializeField]
        private float m_ConcavityEpsilon = 1f;

        [SerializeField]
        private float m_ConcavityScalar = 1f;

        [SerializeField]
        private float m_ConcavityStrength = 1f;

        [SerializeField]
        private AnimationCurve m_ConcavityRemapCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

        private Texture2D m_RemapTex;

        public override string GetDisplayName() => "Concavity";
        public override string GetToolTip() => "Masks the brush based on local terrain concavity and convexity.";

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
            if (heightHandle == null || heightHandle.RT == null)
            {
                Graphics.Blit(sourceRenderTexture, destinationRenderTexture);
                return;
            }

            Utility.AnimationCurveToRenderTexture(m_ConcavityRemapCurve, ref m_RemapTex);

            ComputeShader cs = ComputeUtility.GetComputeShader("Concavity");
            if (cs != null && SystemInfo.supportsComputeShaders)
            {
                RTHandle rwOut = RTUtils.GetTempHandle(RTUtils.GetDescriptorRW(destinationRenderTexture.width, destinationRenderTexture.height, 0, FilterUtility.defaultFormat));
                try
                {
                    int kernel = cs.FindKernel("ConcavityMultiply");
                    cs.SetTexture(kernel, "In_BaseMaskTex", sourceRenderTexture);
                    cs.SetTexture(kernel, "In_HeightTex", heightHandle.RT);
                    cs.SetTexture(kernel, "RemapTex", m_RemapTex);
                    cs.SetTexture(kernel, "OutputTex", rwOut.RT);
                    cs.SetFloat("EffectStrength", m_ConcavityStrength);
                    cs.SetInt("RemapTexRes", m_RemapTex.width);
                    cs.SetVector("TextureResolution", new Vector4(destinationRenderTexture.width, destinationRenderTexture.height, m_ConcavityEpsilon, m_ConcavityScalar));
                    cs.Dispatch(kernel, Mathf.CeilToInt(destinationRenderTexture.width / 8f), Mathf.CeilToInt(destinationRenderTexture.height / 8f), 1);
                    Graphics.Blit(rwOut.RT, destinationRenderTexture);
                    return;
                }
                finally
                {
                    RTUtils.Release(rwOut);
                }
            }

            if (s_ConcavityMaterial == null)
            {
                Shader s = Shader.Find("Hidden/TerrainTools/PaintConcavity");
                if (s != null) s_ConcavityMaterial = new Material(s) { hideFlags = HideFlags.HideAndDontSave };
            }
            if (s_ConcavityMaterial != null)
            {
                s_ConcavityMaterial.SetTexture(s_HeightmapId, heightHandle.RT);
                s_ConcavityMaterial.SetTexture(s_RemapTexId, m_RemapTex);
                s_ConcavityMaterial.SetFloat(s_EpsilonId, m_ConcavityEpsilon);
                s_ConcavityMaterial.SetFloat(s_ScalarId, m_ConcavityScalar);
                s_ConcavityMaterial.SetFloat(s_StrengthId, m_ConcavityStrength);
                Graphics.Blit(sourceRenderTexture, destinationRenderTexture, s_ConcavityMaterial, 0);
            }
            else
            {
                Graphics.Blit(sourceRenderTexture, destinationRenderTexture);
            }
        }
    }
}
