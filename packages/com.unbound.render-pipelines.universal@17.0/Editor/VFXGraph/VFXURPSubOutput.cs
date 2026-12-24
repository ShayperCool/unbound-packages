#if HAS_VFX_GRAPH
using System;
using UnityEditor.VFX;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEditor.VFX.URP
{
    internal class VFXURPSubOutput : VFXSRPSubOutput
    {
        public override bool supportsMotionVector => owner != null && owner.isBlendModeOpaque;

        public override string GetBlendModeStr()
        {
            if (owner == null) return string.Empty;
            switch (owner.blendMode)
            {
                case VFXAbstractRenderedOutput.BlendMode.Additive:
                    return "Blend SrcAlpha One";
                case VFXAbstractRenderedOutput.BlendMode.Alpha:
                    return "Blend SrcAlpha OneMinusSrcAlpha";
                case VFXAbstractRenderedOutput.BlendMode.AlphaPremultiplied:
                    return "Blend One OneMinusSrcAlpha";
                default:
                    return string.Empty;
            }
        }

        public override string GetRenderQueueStr()
        {
            if (owner == null) return "Geometry";
            return owner.isBlendModeOpaque ? "Geometry" : "Transparent";
        }
    }
}
#endif
