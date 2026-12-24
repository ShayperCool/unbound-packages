#if SHADERGRAPH_INSTALLED
using System;
using UnityEditor.Rendering.Canvas.ShaderGraph;

namespace UnityEditor.Rendering.Universal.ShaderGraph
{
    [Serializable]
    internal sealed partial class UniversalCanvasSubTarget : CanvasSubTarget<UniversalTarget>
    {
        protected override string pipelineTag => UniversalTarget.kPipelineTag;
    }
}
#endif
