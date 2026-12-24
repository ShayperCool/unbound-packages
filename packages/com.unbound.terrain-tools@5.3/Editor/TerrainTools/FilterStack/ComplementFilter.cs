using System;
using UnityEngine;

namespace UnityEditor.TerrainTools
{
    [Serializable]
    internal class ComplementFilter : Filter
    {
        private static readonly int s_ComplementId = Shader.PropertyToID("_Complement");

        [SerializeField]
        public float value = 1f;

        public override string GetDisplayName() => "Complement";
        public override string GetToolTip() => "Computes the complement (1 - x) of the brush mask.";

        protected override void OnEval(FilterContext fc, RenderTexture sourceRenderTexture, RenderTexture destinationRenderTexture)
        {
            Material mat = FilterUtility.builtinMaterial;
            mat.SetFloat(s_ComplementId, value);
            Graphics.Blit(sourceRenderTexture, destinationRenderTexture, mat, (int)FilterUtility.BuiltinPasses.Complement);
        }
    }
}
