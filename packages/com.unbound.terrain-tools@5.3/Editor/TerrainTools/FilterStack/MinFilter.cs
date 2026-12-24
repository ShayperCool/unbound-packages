using System;
using UnityEngine;

namespace UnityEditor.TerrainTools
{
    [Serializable]
    internal class MinFilter : Filter
    {
        private static readonly int s_MinId = Shader.PropertyToID("_Min");

        [SerializeField]
        public float value = 1f;

        public override string GetDisplayName() => "Min";
        public override string GetToolTip() => "Outputs the minimum of the brush mask and a constant value.";

        protected override void OnEval(FilterContext fc, RenderTexture sourceRenderTexture, RenderTexture destinationRenderTexture)
        {
            Material mat = FilterUtility.builtinMaterial;
            mat.SetFloat(s_MinId, value);
            Graphics.Blit(sourceRenderTexture, destinationRenderTexture, mat, (int)FilterUtility.BuiltinPasses.Min);
        }
    }
}
