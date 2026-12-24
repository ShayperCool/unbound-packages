// Clean-room XRPass implementation providing safe non-XR single-view defaults.
using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEngine.Experimental.Rendering
{
    public partial class XRPass
    {
        private XRPassCreateInfo m_CreateInfo;
        private bool m_Enabled;

        public XRPass() { }

        public bool copyDepth => false;
        public ScriptableCullingParameters cullingParams => default;
        public int cullingPassId => 0;
        public bool enabled => m_Enabled;
        public IntPtr foveatedRenderingInfo => IntPtr.Zero;
        public bool hasMotionVectorPass => false;
        public bool hasValidOcclusionMesh => false;
        public ColorGamut hdrDisplayOutputColorGamut => ColorGamut.sRGB;
        public HDROutputUtils.HDRDisplayInformation hdrDisplayOutputInformation => default;
        public bool isFirstCameraPass => true;
        public bool isHDRDisplayOutputActive => false;
        public bool isLastCameraPass => true;
        public RenderTargetIdentifier motionVectorRenderTarget => default;
        public RenderTextureDescriptor motionVectorRenderTargetDesc => default;
        public int multipassId => 0;
        public float occlusionMeshScale => 1.0f;
        public RenderTargetIdentifier renderTarget => default;
        public RenderTextureDescriptor renderTargetDesc => default;
        public bool singlePassEnabled => false;
        public bool spaceWarpRightHandedNDC => false;
        public bool supportsFoveatedRendering => false;
        public int viewCount => m_Enabled ? 1 : 0;

        public Vector4 ApplyXRViewCenterOffset(Vector2 center)
        {
            return new Vector4(center.x, center.y, 0.0f, 0.0f);
        }

        public static XRPass CreateDefault(XRPassCreateInfo createInfo)
        {
            var pass = new XRPass();
            pass.InitBase(createInfo);
            return pass;
        }

        public Mesh GetOcclusionMesh(int viewIndex = 0) => null;
        public Matrix4x4 GetPrevViewMatrix(int viewIndex = 0) => Matrix4x4.identity;
        public bool GetPrevViewValid(int viewIndex = 0) => false;
        public Matrix4x4 GetProjMatrix(int viewIndex = 0) => Matrix4x4.identity;
        public int GetTextureArraySlice(int viewIndex = 0) => 0;
        public Matrix4x4 GetViewMatrix(int viewIndex = 0) => Matrix4x4.identity;
        public Rect GetViewport(int viewIndex = 0) => new Rect(0.0f, 0.0f, 1.0f, 1.0f);

        public void InitBase(XRPassCreateInfo createInfo)
        {
            m_CreateInfo = createInfo;
            m_Enabled = false;
        }

        public virtual void Release() { }
        public void RenderDebugXRViewsFrustum() { }
        public void RenderOcclusionMesh(CommandBuffer cmd, bool renderIntoTexture = false) { }
        public void RenderOcclusionMesh(RasterCommandBuffer cmd, bool renderIntoTexture = false) { }
        public void StartSinglePass(CommandBuffer cmd) { }
        public void StartSinglePass(IRasterCommandBuffer cmd) { }
        public void StopSinglePass(BaseCommandBuffer cmd) { }
        public void StopSinglePass(CommandBuffer cmd) { }
    }
}
