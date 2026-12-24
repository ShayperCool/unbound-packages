using System;
using UnityEngine;

namespace UnityEditor.TerrainTools
{
    [Serializable]
    internal class LayerFilter : Filter
    {
        private static readonly int s_SplatmapId = Shader.PropertyToID("_Splatmap");
        private static readonly int s_LayerIndexId = Shader.PropertyToID("_LayerIndex");
        private static readonly int s_SharpnessRangesId = Shader.PropertyToID("_SharpnessRanges");

        [SerializeField]
        public string splatmapKeyword = "_Splatmap";

        [SerializeField]
        public int layerIndex;

        [SerializeField]
        public Vector2 sharpness = new Vector2(0f, 1f);

        public override string GetDisplayName() => "Layer";
        public override string GetToolTip() => "Masks the brush using a terrain splatmap layer weight.";

        protected override void OnEval(FilterContext fc, RenderTexture sourceRenderTexture, RenderTexture destinationRenderTexture)
        {
            string kw = string.IsNullOrEmpty(splatmapKeyword) ? FilterContext.Keywords.Splatmap : splatmapKeyword;
            string layerKey = $"{kw}_Layer{layerIndex}";

            string resolvedKey = layerKey;
            RTHandle splatHandle = fc?.rtHandleCollection?[layerKey];
            if (splatHandle == null || splatHandle.RT == null)
            {
                resolvedKey = kw;
                splatHandle = fc?.rtHandleCollection?[kw];
            }
            if (splatHandle == null || splatHandle.RT == null)
            {
                Graphics.Blit(sourceRenderTexture, destinationRenderTexture);
                return;
            }

            bool isSingleChannel = fc.intProperties != null && fc.intProperties.TryGetValue(resolvedKey + "_SingleChannel", out int sc) && sc != 0;
            int channelIndex = isSingleChannel ? 0 : (layerIndex & 3);

            Material mat = FilterUtility.builtinMaterial;
            mat.SetTexture(s_SplatmapId, splatHandle.RT);
            mat.SetInt(s_LayerIndexId, channelIndex);
            mat.SetVector(s_SharpnessRangesId, new Vector4(sharpness.x, sharpness.y, 0f, 0f));
            Graphics.Blit(sourceRenderTexture, destinationRenderTexture, mat, (int)FilterUtility.BuiltinPasses.Layer);
        }
    }
}
