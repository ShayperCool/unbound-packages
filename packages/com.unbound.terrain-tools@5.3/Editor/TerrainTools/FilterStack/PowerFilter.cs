using System;
using UnityEngine;

namespace UnityEditor.TerrainTools
{
    [Serializable]
    internal class PowerFilter : Filter
    {
        private static readonly int s_PowId = Shader.PropertyToID("_Pow");

        [SerializeField]
        public float value = 2f;

        public override string GetDisplayName() => "Power";
        public override string GetToolTip() => "Raises the current brush mask to a constant power.";

        protected override void OnEval(FilterContext fc, RenderTexture sourceRenderTexture, RenderTexture destinationRenderTexture)
        {
            Material mat = FilterUtility.builtinMaterial;
            mat.SetFloat(s_PowId, value);
            Graphics.Blit(sourceRenderTexture, destinationRenderTexture, mat, (int)FilterUtility.BuiltinPasses.Power);
        }
    }
}
