#if SHADERGRAPH_INSTALLED
using System;
using System.Collections.Generic;
using UnityEditor.Rendering.Fullscreen.ShaderGraph;
using UnityEditor.ShaderGraph;
using UnityEditor.ShaderGraph.Serialization;

namespace UnityEditor.Rendering.Universal.ShaderGraph
{
    [Serializable]
    internal sealed partial class UniversalFullscreenSubTarget : FullscreenSubTarget<UniversalTarget>
    {
        protected override string pipelineTag => UniversalTarget.kPipelineTag;

        protected override IncludeCollection pregraphIncludes => new IncludeCollection
        {
            { "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl", IncludeLocation.Pregraph },
            { "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl", IncludeLocation.Pregraph },
            { "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl", IncludeLocation.Pregraph },
            { "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl", IncludeLocation.Pregraph },
            { "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl", IncludeLocation.Pregraph },
            { "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ShaderGraphFunctions.hlsl", IncludeLocation.Pregraph },
        };

        internal void BindFullscreenData(List<JsonData<JsonObject>> datas)
        {
            if (fullscreenData != null)
                return;
            if (datas != null)
            {
                for (int i = 0; i < datas.Count; i++)
                {
                    if (datas[i].value is FullscreenData fd)
                    {
                        fullscreenData = fd;
                        return;
                    }
                }
            }
            fullscreenData = new FullscreenData();
        }
    }
}
#endif
