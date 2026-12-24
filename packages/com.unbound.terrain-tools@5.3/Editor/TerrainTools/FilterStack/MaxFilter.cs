using System;
using UnityEngine;

namespace UnityEditor.TerrainTools
{
    [Serializable]
    internal class MaxFilter : Filter
    {
        private static readonly int s_MaxId = Shader.PropertyToID("_Max");

        [SerializeField]
        public float value;

        public override string GetDisplayName() => "Max";
        public override string GetToolTip() => "Outputs the maximum of the brush mask and a constant value.";

        protected override void OnEval(FilterContext fc, RenderTexture sourceRenderTexture, RenderTexture destinationRenderTexture)
        {
            Material mat = FilterUtility.builtinMaterial;
            mat.SetFloat(s_MaxId, value);
            Graphics.Blit(sourceRenderTexture, destinationRenderTexture, mat, (int)FilterUtility.BuiltinPasses.Max);
        }
    }
}
