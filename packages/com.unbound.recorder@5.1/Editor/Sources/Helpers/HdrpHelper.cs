// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using UnityEngine.Rendering;

namespace UnityEditor.Recorder
{
    internal static class HdrpHelper
    {
        public static bool IsHdrpActive()
        {
#if HDRP_AVAILABLE
            var pipeline = RenderPipelineManager.currentPipeline;
            if (pipeline != null)
            {
                string typeName = pipeline.GetType().FullName;
                if (typeName != null && typeName.IndexOf("HDRenderPipeline", System.StringComparison.Ordinal) >= 0)
                    return true;
            }
            var asset = GraphicsSettings.currentRenderPipeline;
            if (asset != null)
            {
                string assetName = asset.GetType().FullName;
                if (assetName != null && assetName.IndexOf("HDRenderPipelineAsset", System.StringComparison.Ordinal) >= 0)
                    return true;
            }
#endif
            return false;
        }

        public static bool IsUrpActive()
        {
#if URP_AVAILABLE
            var pipeline = RenderPipelineManager.currentPipeline;
            if (pipeline != null)
            {
                string typeName = pipeline.GetType().FullName;
                if (typeName != null && typeName.IndexOf("UniversalRenderPipeline", System.StringComparison.Ordinal) >= 0)
                    return true;
            }
#endif
            return false;
        }

        public static string GetActiveRenderPipelineName()
        {
            var pipeline = RenderPipelineManager.currentPipeline;
            if (pipeline != null)
                return pipeline.GetType().Name;
            var asset = GraphicsSettings.currentRenderPipeline;
            if (asset != null)
                return asset.GetType().Name;
            return "BuiltIn";
        }
    }
}
