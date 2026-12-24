using System;
using UnityEngine;

namespace UnityEditor.TerrainTools
{
    [Serializable]
    internal class MultiplyFilter : Filter
    {
        private static readonly int s_MultiplyId = Shader.PropertyToID("_Multiply");

        [SerializeField]
        public float value = 1f;

        public override string GetDisplayName() => "Multiply";
        public override string GetToolTip() => "Multiplies the current brush mask by a constant value.";

        protected override void OnEval(FilterContext fc, RenderTexture sourceRenderTexture, RenderTexture destinationRenderTexture)
        {
            Material mat = FilterUtility.builtinMaterial;
            mat.SetFloat(s_MultiplyId, value);
            Graphics.Blit(sourceRenderTexture, destinationRenderTexture, mat, (int)FilterUtility.BuiltinPasses.Multiply);
        }
    }
}
