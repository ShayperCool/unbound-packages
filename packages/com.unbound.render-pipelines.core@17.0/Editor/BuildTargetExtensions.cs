// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering
{
    public static partial class BuildTargetExtensions
    {
        public static bool TryGetRenderPipelineAssets<T>(this global::UnityEditor.BuildTarget buildTarget, global::System.Collections.Generic.List<T> srpAssets) where T : global::UnityEngine.Rendering.RenderPipelineAsset
        {
            if (srpAssets == null)
                return false;
            srpAssets.Clear();
            var def = global::UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline as T;
            if (def != null && !srpAssets.Contains(def))
                srpAssets.Add(def);
            int qCount = global::UnityEngine.QualitySettings.names != null ? global::UnityEngine.QualitySettings.names.Length : 0;
            for (int i = 0; i < qCount; i++)
            {
                var qrp = global::UnityEngine.QualitySettings.GetRenderPipelineAssetAt(i) as T;
                if (qrp != null && !srpAssets.Contains(qrp))
                    srpAssets.Add(qrp);
            }
            return srpAssets.Count > 0;
        }
    }
}
