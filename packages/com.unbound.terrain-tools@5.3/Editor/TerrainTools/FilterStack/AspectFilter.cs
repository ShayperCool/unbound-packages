using System;
using UnityEngine;

namespace UnityEditor.TerrainTools
{
    [Serializable]
    internal class AspectFilter : Filter
    {
        private static Material s_AspectMaterial;
        private static readonly int s_HeightmapId = Shader.PropertyToID("_Heightmap");
        private static readonly int s_RemapTexId = Shader.PropertyToID("_RemapTex");
        private static readonly int s_AspectValuesId = Shader.PropertyToID("_AspectValues");
        private static readonly int s_EffectStrengthId = Shader.PropertyToID("_EffectStrength");
        private static readonly int s_EpsilonId = Shader.PropertyToID("_Epsilon");

        [SerializeField]
        private float m_Epsilon = 1f;

        [SerializeField]
        private float m_EffectStrength = 1f;

        [SerializeField]
        private AnimationCurve m_RemapCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

        private Texture2D m_RemapTex;

        public override string GetDisplayName() => "Aspect";
        public override string GetToolTip() => "Masks the brush based on terrain facing aspect direction.";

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

            Utility.AnimationCurveToRenderTexture(m_RemapCurve, ref m_RemapTex);
            float rotRad = (fc != null ? fc.brushRotation : 0f) * Mathf.Deg2Rad;
            Vector4 aspectValues = new Vector4(Mathf.Cos(rotRad), Mathf.Sin(rotRad), m_Epsilon, 0f);

            ComputeShader cs = ComputeUtility.GetComputeShader("Aspect");
            if (cs != null && SystemInfo.supportsComputeShaders)
            {
                RTHandle rwOut = RTUtils.GetTempHandle(RTUtils.GetDescriptorRW(destinationRenderTexture.width, destinationRenderTexture.height, 0, FilterUtility.defaultFormat));
                try
                {
                    int kernel = cs.FindKernel("AspectRemap");
                    cs.SetTexture(kernel, "In_BaseMaskTex", sourceRenderTexture);
                    cs.SetTexture(kernel, "In_HeightTex", heightHandle.RT);
                    cs.SetTexture(kernel, "RemapTex", m_RemapTex);
                    cs.SetTexture(kernel, "OutputTex", rwOut.RT);
                    cs.SetVector("AspectValues", aspectValues);
                    cs.SetFloat("EffectStrength", m_EffectStrength);
                    cs.SetInt("RemapTexRes", m_RemapTex.width);
                    cs.Dispatch(kernel, Mathf.CeilToInt(destinationRenderTexture.width / 8f), Mathf.CeilToInt(destinationRenderTexture.height / 8f), 1);
                    Graphics.Blit(rwOut.RT, destinationRenderTexture);
                    return;
                }
                finally
                {
                    RTUtils.Release(rwOut);
                }
            }

            if (s_AspectMaterial == null)
            {
                Shader s = Shader.Find("Hidden/TerrainTools/PaintAspect");
                if (s != null) s_AspectMaterial = new Material(s) { hideFlags = HideFlags.HideAndDontSave };
            }
            if (s_AspectMaterial != null)
            {
                s_AspectMaterial.SetTexture(s_HeightmapId, heightHandle.RT);
                s_AspectMaterial.SetTexture(s_RemapTexId, m_RemapTex);
                s_AspectMaterial.SetVector(s_AspectValuesId, aspectValues);
                s_AspectMaterial.SetFloat(s_EffectStrengthId, m_EffectStrength);
                s_AspectMaterial.SetFloat(s_EpsilonId, m_Epsilon);
                Graphics.Blit(sourceRenderTexture, destinationRenderTexture, s_AspectMaterial, 0);
            }
            else
            {
                Graphics.Blit(sourceRenderTexture, destinationRenderTexture);
            }
        }
    }
}
