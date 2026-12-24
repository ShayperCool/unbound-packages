using System;
using UnityEngine;

namespace UnityEditor.TerrainTools
{
    [Serializable]
    internal class AddFilter : Filter
    {
        private static readonly int s_AddId = Shader.PropertyToID("_Add");

        [SerializeField]
        public float value;

        public override string GetDisplayName() => "Add";
        public override string GetToolTip() => "Adds a constant value to the current brush mask.";

        protected override void OnEval(FilterContext fc, RenderTexture sourceRenderTexture, RenderTexture destinationRenderTexture)
        {
            Material mat = FilterUtility.builtinMaterial;
            mat.SetFloat(s_AddId, value);
            Graphics.Blit(sourceRenderTexture, destinationRenderTexture, mat, (int)FilterUtility.BuiltinPasses.Add);
        }
    }
}
