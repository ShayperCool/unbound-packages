using System;
using UnityEngine;

namespace UnityEditor.TerrainTools
{
    [Serializable]
    internal class ClampFilter : Filter
    {
        private static readonly int s_ClampRangeId = Shader.PropertyToID("_ClampRange");

        [SerializeField]
        public Vector2 range = new Vector2(0f, 1f);

        public override string GetDisplayName() => "Clamp";
        public override string GetToolTip() => "Clamps the current brush mask values to the specified min/max range.";

        protected override void OnEval(FilterContext fc, RenderTexture sourceRenderTexture, RenderTexture destinationRenderTexture)
        {
            Material mat = FilterUtility.builtinMaterial;
            mat.SetVector(s_ClampRangeId, new Vector4(range.x, range.y, 0f, 0f));
            Graphics.Blit(sourceRenderTexture, destinationRenderTexture, mat, (int)FilterUtility.BuiltinPasses.Clamp);
        }
    }
}
