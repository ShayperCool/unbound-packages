// Clean-room XRSystem implementation for non-XR and XR camera layout coordination.
using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR;

namespace UnityEngine.Experimental.Rendering
{
    public static partial class XRSystem
    {
        public static readonly XRPass emptyPass = new XRPass();
        private static readonly XRLayout s_Layout = new XRLayout();
        private static float s_RenderScale = 1.0f;
        private static MSAASamples s_DisplayMSAASamples = MSAASamples.None;

        public static bool displayActive => false;
        public static bool dumpDebugInfo { get; set; }
        public static FoveatedRenderingCaps foveatedRenderingCaps { get; set; }
        public static bool isHDRDisplayOutputActive => false;
        public static bool singlePassAllowed { get; set; } = true;

        public static void Initialize(Func<XRPassCreateInfo, XRPass> passAllocator, Shader occlusionMeshPS, Shader mirrorViewPS)
        {
            s_Layout.Clear();
        }

        public static void Dispose()
        {
            s_Layout.Clear();
        }

        public static XRLayout NewLayout()
        {
            s_Layout.Clear();
            return s_Layout;
        }

        public static void EndLayout()
        {
            s_Layout.Clear();
        }

        public static XRDisplaySubsystem GetActiveDisplay() => null;

        public static MSAASamples GetDisplayMSAASamples() => s_DisplayMSAASamples;

        public static void SetDisplayMSAASamples(MSAASamples msaaSamples) => s_DisplayMSAASamples = msaaSamples;

        public static float GetRenderViewportScale() => s_RenderScale;

        public static void SetRenderScale(float renderScale) => s_RenderScale = Mathf.Clamp(renderScale, 0.1f, 2.0f);

        public static void RenderMirrorView(CommandBuffer cmd, Camera camera) { }
    }
}
