using System;
using UnityEngine;

namespace UnityEditor.TerrainTools
{
    [Serializable]
    internal class RemapFilter : Filter
    {
        private static readonly int s_RemapRangesId = Shader.PropertyToID("_RemapRanges");

        [SerializeField]
        private Vector2 m_FromRange = new Vector2(0f, 1f);

        [SerializeField]
        private Vector2 m_ToRange = new Vector2(0f, 1f);

        public override string GetDisplayName() => "Remap";
        public override string GetToolTip() => "Remaps brush mask values from one range into another.";

        protected override void OnEval(FilterContext fc, RenderTexture sourceRenderTexture, RenderTexture destinationRenderTexture)
        {
            Material mat = FilterUtility.builtinMaterial;
            mat.SetVector(s_RemapRangesId, new Vector4(m_FromRange.x, m_FromRange.y, m_ToRange.x, m_ToRange.y));
            Graphics.Blit(sourceRenderTexture, destinationRenderTexture, mat, (int)FilterUtility.BuiltinPasses.Remap);
        }
    }
}
