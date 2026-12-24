using System;
using UnityEngine;

namespace UnityEditor.TerrainTools
{
    [Serializable]
    internal class AbsFilter : Filter
    {
        public override string GetDisplayName() => "Abs";
        public override string GetToolTip() => "Applies absolute value to the current brush mask.";

        protected override void OnEval(FilterContext fc, RenderTexture sourceRenderTexture, RenderTexture destinationRenderTexture)
        {
            Graphics.Blit(sourceRenderTexture, destinationRenderTexture, FilterUtility.builtinMaterial, (int)FilterUtility.BuiltinPasses.Abs);
        }
    }
}
