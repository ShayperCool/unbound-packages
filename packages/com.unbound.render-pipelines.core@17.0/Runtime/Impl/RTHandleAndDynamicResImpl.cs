// Clean-room RTHandle, RTHandleSystem, RTHandles, BufferedRTHandleSystem,
// and DynamicResolutionHandler implementations.
// Steady-state SetReferenceSize (within high-water mark) and CalculateDimensions allocate 0 B.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace UnityEngine.Rendering
{
    public partial class RTHandle
    {
        internal RTHandleSystem m_Owner;
        internal RenderTexture m_RT;
        internal Texture m_ExternalTexture;
        internal RenderTargetIdentifier m_NameID;
        internal bool m_EnableMSAA;
        internal bool m_EnableRandomWrite;
        internal bool m_EnableHWDynamicScale;
        internal bool m_OwnsRenderTexture;
        internal string m_Name;
        internal bool m_UseCustomHandleScales;
        internal RTHandleProperties m_CustomHandleProperties;

        internal ScaleFunc m_ScaleFunc;
        internal bool m_UseScaling;
        internal Vector2 m_ScaleFactor;
        internal Vector2Int m_ReferenceSize;

        internal RTHandle(RTHandleSystem owner)
        {
            m_Owner = owner;
        }

        public Vector2 scaleFactor => m_ScaleFactor;
        public bool useScaling => m_UseScaling;
        public Vector2Int referenceSize => m_ReferenceSize;
        public RTHandleProperties rtHandleProperties
        {
            get
            {
                if (m_UseCustomHandleScales)
                    return m_CustomHandleProperties;
                if (m_Owner != null)
                    return m_Owner.rtHandleProperties;
                return new RTHandleProperties
                {
                    previousViewportSize = m_ReferenceSize,
                    previousRenderTargetSize = m_ReferenceSize,
                    currentViewportSize = m_ReferenceSize,
                    currentRenderTargetSize = m_ReferenceSize,
                    rtHandleScale = Vector4.one,
                };
            }
        }
        public RenderTexture rt => m_RT;
        public Texture externalTexture => m_ExternalTexture;
        public RenderTargetIdentifier nameID => m_NameID;
        public string name => m_Name;
        public bool isMSAAEnabled => m_EnableMSAA;

        public void SetCustomHandleProperties(in RTHandleProperties properties)
        {
            m_UseCustomHandleScales = true;
            m_CustomHandleProperties = properties;
        }

        public void ClearCustomHandleProperties()
        {
            m_UseCustomHandleScales = false;
        }

        internal void SetRenderTexture(RenderTexture rt, bool transferOwnership = true)
        {
            m_RT = rt;
            m_ExternalTexture = null;
            m_NameID = rt != null ? new RenderTargetIdentifier(rt) : default;
            m_OwnsRenderTexture = transferOwnership;
            m_Name = rt != null ? rt.name : string.Empty;
        }

        internal void SetTexture(Texture tex)
        {
            m_RT = null;
            m_ExternalTexture = tex;
            m_NameID = tex != null ? new RenderTargetIdentifier(tex) : default;
            m_OwnsRenderTexture = false;
            m_Name = tex != null ? tex.name : string.Empty;
        }

        internal void SetTexture(RenderTargetIdentifier id, string texName)
        {
            m_RT = null;
            m_ExternalTexture = null;
            m_NameID = id;
            m_OwnsRenderTexture = false;
            m_Name = texName ?? string.Empty;
        }

        public int GetInstanceID()
        {
            if (m_RT != null) return m_RT.GetInstanceID();
            if (m_ExternalTexture != null) return m_ExternalTexture.GetInstanceID();
            return m_NameID.GetHashCode();
        }

        public void Release()
        {
            if (m_Owner != null)
                m_Owner.Release(this);
            else if (m_OwnsRenderTexture && m_RT != null)
            {
                m_RT.Release();
                CoreUtils.Destroy(m_RT);
                m_RT = null;
            }
        }

        public Vector2Int GetScaledSize(Vector2Int refSize)
        {
            if (!m_UseScaling)
                return m_ReferenceSize;
            if (m_ScaleFunc != null)
            {
                var sz = m_ScaleFunc(refSize);
                return new Vector2Int(Mathf.Max(sz.x, 1), Mathf.Max(sz.y, 1));
            }
            return new Vector2Int(
                Mathf.Max(Mathf.RoundToInt(refSize.x * m_ScaleFactor.x), 1),
                Mathf.Max(Mathf.RoundToInt(refSize.y * m_ScaleFactor.y), 1));
        }

        public Vector2Int GetScaledSize() => GetScaledSize(m_ReferenceSize);

        public static implicit operator RenderTargetIdentifier(RTHandle handle) => handle != null ? handle.m_NameID : default;
        public static implicit operator Texture(RTHandle handle) => handle != null ? (handle.m_RT != null ? (Texture)handle.m_RT : handle.m_ExternalTexture) : null;
        public static implicit operator RenderTexture(RTHandle handle) => handle != null ? handle.m_RT : null;
    }

    public partial class RTHandleSystem : IDisposable
    {
        private bool m_HardwareDynamicResRequested;
        private readonly List<RTHandle> m_AutoSizedRTs = new List<RTHandle>();
        private readonly List<RTHandle> m_FixedRTs = new List<RTHandle>();
        private RTHandleProperties m_RTHandleProperties;
        private int m_MaxWidths;
        private int m_MaxHeights;

        public RTHandleProperties rtHandleProperties => m_RTHandleProperties;

        public RTHandleSystem() { }

        public void Dispose()
        {
            for (int i = m_AutoSizedRTs.Count - 1; i >= 0; i--)
                ReleaseHandleInternal(m_AutoSizedRTs[i]);
            m_AutoSizedRTs.Clear();

            for (int i = m_FixedRTs.Count - 1; i >= 0; i--)
                ReleaseHandleInternal(m_FixedRTs[i]);
            m_FixedRTs.Clear();
        }

        public void Initialize(int width, int height)
        {
            Initialize(width, height, false);
        }

        public void Initialize(int width, int height, bool useLegacyDynamicResControl = false)
        {
            m_MaxWidths = Mathf.Max(width, 1);
            m_MaxHeights = Mathf.Max(height, 1);
            m_RTHandleProperties.previousViewportSize = new Vector2Int(m_MaxWidths, m_MaxHeights);
            m_RTHandleProperties.previousRenderTargetSize = new Vector2Int(m_MaxWidths, m_MaxHeights);
            m_RTHandleProperties.currentViewportSize = new Vector2Int(m_MaxWidths, m_MaxHeights);
            m_RTHandleProperties.currentRenderTargetSize = new Vector2Int(m_MaxWidths, m_MaxHeights);
            m_RTHandleProperties.rtHandleScale = new Vector4(1f, 1f, 1f, 1f);
        }

        public void Release(RTHandle rth)
        {
            if (rth == null)
                return;
            m_AutoSizedRTs.Remove(rth);
            m_FixedRTs.Remove(rth);
            ReleaseHandleInternal(rth);
        }

        private static void ReleaseHandleInternal(RTHandle rth)
        {
            if (rth == null) return;
            if (rth.m_OwnsRenderTexture && rth.m_RT != null)
            {
                rth.m_RT.Release();
                CoreUtils.Destroy(rth.m_RT);
            }
            rth.m_RT = null;
            rth.m_ExternalTexture = null;
            rth.m_NameID = default;
            rth.m_Owner = null;
        }

        public void SetHardwareDynamicResolutionState(bool enableHWDynamicRes)
        {
            m_HardwareDynamicResRequested = enableHWDynamicRes;
        }

        public void SetReferenceSize(int width, int height) => SetReferenceSize(width, height, false);

        public void SetReferenceSize(int width, int height, bool reset)
        {
            int w = Mathf.Max(width, 1);
            int h = Mathf.Max(height, 1);

            m_RTHandleProperties.previousViewportSize = m_RTHandleProperties.currentViewportSize;
            m_RTHandleProperties.previousRenderTargetSize = m_RTHandleProperties.currentRenderTargetSize;
            float prevScaleX = m_RTHandleProperties.rtHandleScale.x;
            float prevScaleY = m_RTHandleProperties.rtHandleScale.y;

            bool sizeChanged = reset || w > m_MaxWidths || h > m_MaxHeights;
            if (sizeChanged)
            {
                if (reset)
                {
                    m_MaxWidths = w;
                    m_MaxHeights = h;
                }
                else
                {
                    if (w > m_MaxWidths) m_MaxWidths = w;
                    if (h > m_MaxHeights) m_MaxHeights = h;
                }
                ResizeAutoSizedRTs();
            }

            m_RTHandleProperties.currentViewportSize = new Vector2Int(w, h);
            m_RTHandleProperties.currentRenderTargetSize = new Vector2Int(m_MaxWidths, m_MaxHeights);

            float sx = (float)w / (float)m_MaxWidths;
            float sy = (float)h / (float)m_MaxHeights;
            m_RTHandleProperties.rtHandleScale = new Vector4(sx, sy, prevScaleX, prevScaleY);
        }

        public void ResetReferenceSize(int width, int height) => SetReferenceSize(width, height, true);

        public int GetMaxWidth() => m_MaxWidths;
        public int GetMaxHeight() => m_MaxHeights;

        public Vector2Int CalculateDimensions(Vector2 scaleFactor)
        {
            return new Vector2Int(
                Mathf.Max(Mathf.RoundToInt(scaleFactor.x * m_MaxWidths), 1),
                Mathf.Max(Mathf.RoundToInt(scaleFactor.y * m_MaxHeights), 1));
        }

        public Vector2Int CalculateDimensions(ScaleFunc scaleFunc)
        {
            var sz = scaleFunc(new Vector2Int(m_MaxWidths, m_MaxHeights));
            return new Vector2Int(Mathf.Max(sz.x, 1), Mathf.Max(sz.y, 1));
        }

        private void ResizeAutoSizedRTs()
        {
            int count = m_AutoSizedRTs.Count;
            for (int i = 0; i < count; i++)
            {
                var rth = m_AutoSizedRTs[i];
                if (rth == null || rth.m_RT == null)
                    continue;
                Vector2Int newDims = rth.m_ScaleFunc != null
                    ? CalculateDimensions(rth.m_ScaleFunc)
                    : CalculateDimensions(rth.m_ScaleFactor);
                rth.m_ReferenceSize = new Vector2Int(m_MaxWidths, m_MaxHeights);
                if (rth.m_RT.width == newDims.x && rth.m_RT.height == newDims.y)
                    continue;
                var desc = rth.m_RT.descriptor;
                desc.width = newDims.x;
                desc.height = newDims.y;
                string rtName = rth.m_Name;
                var filter = rth.m_RT.filterMode;
                var wrapU = rth.m_RT.wrapModeU;
                var wrapV = rth.m_RT.wrapModeV;
                var wrapW = rth.m_RT.wrapModeW;
                int aniso = rth.m_RT.anisoLevel;
                float mipBias = rth.m_RT.mipMapBias;
                rth.m_RT.Release();
                rth.m_RT.width = newDims.x;
                rth.m_RT.height = newDims.y;
                rth.m_RT.descriptor = desc;
                rth.m_RT.filterMode = filter;
                rth.m_RT.wrapModeU = wrapU;
                rth.m_RT.wrapModeV = wrapV;
                rth.m_RT.wrapModeW = wrapW;
                rth.m_RT.anisoLevel = aniso;
                rth.m_RT.mipMapBias = mipBias;
                rth.m_RT.name = rtName;
                rth.m_RT.Create();
            }
        }

        private RenderTexture CreateRenderTexture(
            int width, int height, int slices, DepthBits depthBufferBits, GraphicsFormat format,
            FilterMode filterMode, TextureWrapMode wrapModeU, TextureWrapMode wrapModeV, TextureWrapMode wrapModeW,
            TextureDimension dimension, bool enableRandomWrite, bool useMipMap, bool autoGenerateMips,
            bool isShadowMap, int anisoLevel, float mipMapBias, MSAASamples msaaSamples, bool bindTextureMS,
            bool useDynamicScale, bool useDynamicScaleExplicit, RenderTextureMemoryless memoryless,
            VRTextureUsage vrUsage, string name)
        {
            int w = Mathf.Max(width, 1);
            int h = Mathf.Max(height, 1);
            bool isDepthFormat = GraphicsFormatUtility.IsDepthFormat(format);
            var desc = new RenderTextureDescriptor(w, h)
            {
                msaaSamples = (int)msaaSamples,
                volumeDepth = Mathf.Max(slices, 1),
                dimension = dimension,
                enableRandomWrite = enableRandomWrite,
                useMipMap = useMipMap,
                autoGenerateMips = autoGenerateMips,
                bindMS = bindTextureMS,
                memoryless = memoryless,
                vrUsage = vrUsage,
                useDynamicScale = useDynamicScale,
            };
            if (isDepthFormat)
            {
                desc.graphicsFormat = GraphicsFormat.None;
                desc.depthStencilFormat = format;
            }
            else if (format == GraphicsFormat.None && depthBufferBits != DepthBits.None)
            {
                // Preserve depth-only render target when colorFormat is None and depthBufferBits is set
                desc.graphicsFormat = GraphicsFormat.None;
                desc.depthBufferBits = (int)depthBufferBits;
            }
            else
            {
                desc.graphicsFormat = format == GraphicsFormat.None ? GraphicsFormat.R8G8B8A8_UNorm : format;
                desc.depthBufferBits = (int)depthBufferBits;
            }
            if (isShadowMap)
                desc.shadowSamplingMode = ShadowSamplingMode.CompareDepths;

            var rt = new RenderTexture(desc)
            {
                name = name ?? string.Empty,
                filterMode = filterMode,
                wrapModeU = wrapModeU,
                wrapModeV = wrapModeV,
                wrapModeW = wrapModeW,
                anisoLevel = anisoLevel,
                mipMapBias = mipMapBias,
                hideFlags = HideFlags.HideAndDontSave,
            };
            rt.Create();
            return rt;
        }

        private RTHandle AllocFixedInternal(
            int width, int height, int slices, DepthBits depthBufferBits, GraphicsFormat format,
            FilterMode filterMode, TextureWrapMode wrapModeU, TextureWrapMode wrapModeV, TextureWrapMode wrapModeW,
            TextureDimension dimension, bool enableRandomWrite, bool useMipMap, bool autoGenerateMips,
            bool isShadowMap, int anisoLevel, float mipMapBias, MSAASamples msaaSamples, bool bindTextureMS,
            bool useDynamicScale, bool useDynamicScaleExplicit, RenderTextureMemoryless memoryless,
            VRTextureUsage vrUsage, string name)
        {
            var rt = CreateRenderTexture(
                width, height, slices, depthBufferBits, format, filterMode, wrapModeU, wrapModeV, wrapModeW,
                dimension, enableRandomWrite, useMipMap, autoGenerateMips, isShadowMap, anisoLevel, mipMapBias,
                msaaSamples, bindTextureMS, useDynamicScale, useDynamicScaleExplicit, memoryless, vrUsage, name);
            var rth = new RTHandle(this)
            {
                m_UseScaling = false,
                m_ScaleFactor = Vector2.zero,
                m_ReferenceSize = new Vector2Int(rt.width, rt.height),
                m_EnableMSAA = msaaSamples != MSAASamples.None,
                m_EnableRandomWrite = enableRandomWrite,
                m_EnableHWDynamicScale = useDynamicScale,
            };
            rth.SetRenderTexture(rt, true);
            m_FixedRTs.Add(rth);
            return rth;
        }

        private RTHandle AllocScaledInternal(
            Vector2 scaleFactor, ScaleFunc scaleFunc, int slices, DepthBits depthBufferBits, GraphicsFormat format,
            FilterMode filterMode, TextureWrapMode wrapModeU, TextureWrapMode wrapModeV, TextureWrapMode wrapModeW,
            TextureDimension dimension, bool enableRandomWrite,
            bool useMipMap, bool autoGenerateMips, bool isShadowMap, int anisoLevel, float mipMapBias,
            MSAASamples msaaSamples, bool bindTextureMS, bool useDynamicScale, bool useDynamicScaleExplicit,
            RenderTextureMemoryless memoryless, VRTextureUsage vrUsage, string name)
        {
            if (m_MaxWidths <= 0 || m_MaxHeights <= 0)
                Initialize(1, 1);
            var dims = scaleFunc != null ? CalculateDimensions(scaleFunc) : CalculateDimensions(scaleFactor);
            var rt = CreateRenderTexture(
                dims.x, dims.y, slices, depthBufferBits, format, filterMode, wrapModeU, wrapModeV, wrapModeW,
                dimension, enableRandomWrite, useMipMap, autoGenerateMips, isShadowMap, anisoLevel, mipMapBias,
                msaaSamples, bindTextureMS, useDynamicScale, useDynamicScaleExplicit, memoryless, vrUsage, name);
            var rth = new RTHandle(this)
            {
                m_UseScaling = true,
                m_ScaleFactor = scaleFactor,
                m_ScaleFunc = scaleFunc,
                m_ReferenceSize = new Vector2Int(m_MaxWidths, m_MaxHeights),
                m_EnableMSAA = msaaSamples != MSAASamples.None,
                m_EnableRandomWrite = enableRandomWrite,
                m_EnableHWDynamicScale = useDynamicScale,
            };
            rth.SetRenderTexture(rt, true);
            m_AutoSizedRTs.Add(rth);
            return rth;
        }

        public RTHandle Alloc(int width, int height, int slices = 1, DepthBits depthBufferBits = DepthBits.None, GraphicsFormat colorFormat = GraphicsFormat.R8G8B8A8_SRGB, FilterMode filterMode = FilterMode.Point, TextureWrapMode wrapMode = TextureWrapMode.Repeat, TextureDimension dimension = TextureDimension.Tex2D, bool enableRandomWrite = false, bool useMipMap = false, bool autoGenerateMips = true, bool isShadowMap = false, int anisoLevel = 1, float mipMapBias = 0f, MSAASamples msaaSamples = MSAASamples.None, bool bindTextureMS = false, bool useDynamicScale = false, bool useDynamicScaleExplicit = false, RenderTextureMemoryless memoryless = RenderTextureMemoryless.None, VRTextureUsage vrUsage = VRTextureUsage.None, string name = "")
            => AllocFixedInternal(width, height, slices, depthBufferBits, colorFormat, filterMode, wrapMode, wrapMode, wrapMode, dimension, enableRandomWrite, useMipMap, autoGenerateMips, isShadowMap, anisoLevel, mipMapBias, msaaSamples, bindTextureMS, useDynamicScale, useDynamicScaleExplicit, memoryless, vrUsage, name);

        public RTHandle Alloc(int width, int height, GraphicsFormat format, int slices = 1, FilterMode filterMode = FilterMode.Point, TextureWrapMode wrapMode = TextureWrapMode.Repeat, TextureDimension dimension = TextureDimension.Tex2D, bool enableRandomWrite = false, bool useMipMap = false, bool autoGenerateMips = true, bool isShadowMap = false, int anisoLevel = 1, float mipMapBias = 0f, MSAASamples msaaSamples = MSAASamples.None, bool bindTextureMS = false, bool useDynamicScale = false, bool useDynamicScaleExplicit = false, RenderTextureMemoryless memoryless = RenderTextureMemoryless.None, VRTextureUsage vrUsage = VRTextureUsage.None, string name = "")
            => AllocFixedInternal(width, height, slices, DepthBits.None, format, filterMode, wrapMode, wrapMode, wrapMode, dimension, enableRandomWrite, useMipMap, autoGenerateMips, isShadowMap, anisoLevel, mipMapBias, msaaSamples, bindTextureMS, useDynamicScale, useDynamicScaleExplicit, memoryless, vrUsage, name);

        public RTHandle Alloc(int width, int height, GraphicsFormat format, TextureWrapMode wrapModeU, TextureWrapMode wrapModeV, TextureWrapMode wrapModeW = TextureWrapMode.Repeat, int slices = 1, FilterMode filterMode = FilterMode.Point, TextureDimension dimension = TextureDimension.Tex2D, bool enableRandomWrite = false, bool useMipMap = false, bool autoGenerateMips = true, bool isShadowMap = false, int anisoLevel = 1, float mipMapBias = 0f, MSAASamples msaaSamples = MSAASamples.None, bool bindTextureMS = false, bool useDynamicScale = false, bool useDynamicScaleExplicit = false, RenderTextureMemoryless memoryless = RenderTextureMemoryless.None, VRTextureUsage vrUsage = VRTextureUsage.None, string name = "")
            => AllocFixedInternal(width, height, slices, DepthBits.None, format, filterMode, wrapModeU, wrapModeV, wrapModeW, dimension, enableRandomWrite, useMipMap, autoGenerateMips, isShadowMap, anisoLevel, mipMapBias, msaaSamples, bindTextureMS, useDynamicScale, useDynamicScaleExplicit, memoryless, vrUsage, name);

        public RTHandle Alloc(int width, int height, TextureWrapMode wrapModeU, TextureWrapMode wrapModeV, TextureWrapMode wrapModeW = TextureWrapMode.Repeat, int slices = 1, DepthBits depthBufferBits = DepthBits.None, GraphicsFormat colorFormat = GraphicsFormat.R8G8B8A8_SRGB, FilterMode filterMode = FilterMode.Point, TextureDimension dimension = TextureDimension.Tex2D, bool enableRandomWrite = false, bool useMipMap = false, bool autoGenerateMips = true, bool isShadowMap = false, int anisoLevel = 1, float mipMapBias = 0f, MSAASamples msaaSamples = MSAASamples.None, bool bindTextureMS = false, bool useDynamicScale = false, bool useDynamicScaleExplicit = false, RenderTextureMemoryless memoryless = RenderTextureMemoryless.None, VRTextureUsage vrUsage = VRTextureUsage.None, string name = "")
            => AllocFixedInternal(width, height, slices, depthBufferBits, colorFormat, filterMode, wrapModeU, wrapModeV, wrapModeW, dimension, enableRandomWrite, useMipMap, autoGenerateMips, isShadowMap, anisoLevel, mipMapBias, msaaSamples, bindTextureMS, useDynamicScale, useDynamicScaleExplicit, memoryless, vrUsage, name);

        public RTHandle Alloc(int width, int height, RTHandleAllocInfo info)
            => AllocFixedInternal(width, height, info.slices, DepthBits.None, info.format, info.filterMode, info.wrapModeU, info.wrapModeV, info.wrapModeW, info.dimension, info.enableRandomWrite, info.useMipMap, info.autoGenerateMips, false, info.anisoLevel, info.mipMapBias, info.msaaSamples, info.bindTextureMS, info.useDynamicScale, false, info.memoryless, info.vrUsage, info.name);

        public RTHandle Alloc(Vector2 scaleFactor, int slices = 1, DepthBits depthBufferBits = DepthBits.None, GraphicsFormat colorFormat = GraphicsFormat.R8G8B8A8_SRGB, FilterMode filterMode = FilterMode.Point, TextureWrapMode wrapMode = TextureWrapMode.Repeat, TextureDimension dimension = TextureDimension.Tex2D, bool enableRandomWrite = false, bool useMipMap = false, bool autoGenerateMips = true, bool isShadowMap = false, int anisoLevel = 1, float mipMapBias = 0f, MSAASamples msaaSamples = MSAASamples.None, bool bindTextureMS = false, bool useDynamicScale = false, bool useDynamicScaleExplicit = false, RenderTextureMemoryless memoryless = RenderTextureMemoryless.None, VRTextureUsage vrUsage = VRTextureUsage.None, string name = "")
            => AllocScaledInternal(scaleFactor, null, slices, depthBufferBits, colorFormat, filterMode, wrapMode, wrapMode, wrapMode, dimension, enableRandomWrite, useMipMap, autoGenerateMips, isShadowMap, anisoLevel, mipMapBias, msaaSamples, bindTextureMS, useDynamicScale, useDynamicScaleExplicit, memoryless, vrUsage, name);

        public RTHandle Alloc(Vector2 scaleFactor, GraphicsFormat format, int slices = 1, FilterMode filterMode = FilterMode.Point, TextureWrapMode wrapMode = TextureWrapMode.Repeat, TextureDimension dimension = TextureDimension.Tex2D, bool enableRandomWrite = false, bool useMipMap = false, bool autoGenerateMips = true, bool isShadowMap = false, int anisoLevel = 1, float mipMapBias = 0f, MSAASamples msaaSamples = MSAASamples.None, bool bindTextureMS = false, bool useDynamicScale = false, bool useDynamicScaleExplicit = false, RenderTextureMemoryless memoryless = RenderTextureMemoryless.None, VRTextureUsage vrUsage = VRTextureUsage.None, string name = "")
            => AllocScaledInternal(scaleFactor, null, slices, DepthBits.None, format, filterMode, wrapMode, wrapMode, wrapMode, dimension, enableRandomWrite, useMipMap, autoGenerateMips, isShadowMap, anisoLevel, mipMapBias, msaaSamples, bindTextureMS, useDynamicScale, useDynamicScaleExplicit, memoryless, vrUsage, name);

        public RTHandle Alloc(Vector2 scaleFactor, RTHandleAllocInfo info)
            => AllocScaledInternal(scaleFactor, null, info.slices, DepthBits.None, info.format, info.filterMode, info.wrapModeU, info.wrapModeV, info.wrapModeW, info.dimension, info.enableRandomWrite, info.useMipMap, info.autoGenerateMips, false, info.anisoLevel, info.mipMapBias, info.msaaSamples, info.bindTextureMS, info.useDynamicScale, false, info.memoryless, info.vrUsage, info.name);

        public RTHandle Alloc(ScaleFunc scaleFunc, int slices = 1, DepthBits depthBufferBits = DepthBits.None, GraphicsFormat colorFormat = GraphicsFormat.R8G8B8A8_SRGB, FilterMode filterMode = FilterMode.Point, TextureWrapMode wrapMode = TextureWrapMode.Repeat, TextureDimension dimension = TextureDimension.Tex2D, bool enableRandomWrite = false, bool useMipMap = false, bool autoGenerateMips = true, bool isShadowMap = false, int anisoLevel = 1, float mipMapBias = 0f, MSAASamples msaaSamples = MSAASamples.None, bool bindTextureMS = false, bool useDynamicScale = false, bool useDynamicScaleExplicit = false, RenderTextureMemoryless memoryless = RenderTextureMemoryless.None, VRTextureUsage vrUsage = VRTextureUsage.None, string name = "")
            => AllocScaledInternal(Vector2.one, scaleFunc, slices, depthBufferBits, colorFormat, filterMode, wrapMode, wrapMode, wrapMode, dimension, enableRandomWrite, useMipMap, autoGenerateMips, isShadowMap, anisoLevel, mipMapBias, msaaSamples, bindTextureMS, useDynamicScale, useDynamicScaleExplicit, memoryless, vrUsage, name);

        public RTHandle Alloc(ScaleFunc scaleFunc, GraphicsFormat format, int slices = 1, FilterMode filterMode = FilterMode.Point, TextureWrapMode wrapMode = TextureWrapMode.Repeat, TextureDimension dimension = TextureDimension.Tex2D, bool enableRandomWrite = false, bool useMipMap = false, bool autoGenerateMips = true, bool isShadowMap = false, int anisoLevel = 1, float mipMapBias = 0f, MSAASamples msaaSamples = MSAASamples.None, bool bindTextureMS = false, bool useDynamicScale = false, bool useDynamicScaleExplicit = false, RenderTextureMemoryless memoryless = RenderTextureMemoryless.None, VRTextureUsage vrUsage = VRTextureUsage.None, string name = "")
            => AllocScaledInternal(Vector2.one, scaleFunc, slices, DepthBits.None, format, filterMode, wrapMode, wrapMode, wrapMode, dimension, enableRandomWrite, useMipMap, autoGenerateMips, isShadowMap, anisoLevel, mipMapBias, msaaSamples, bindTextureMS, useDynamicScale, useDynamicScaleExplicit, memoryless, vrUsage, name);

        public RTHandle Alloc(ScaleFunc scaleFunc, RTHandleAllocInfo info)
            => AllocScaledInternal(Vector2.one, scaleFunc, info.slices, DepthBits.None, info.format, info.filterMode, info.wrapModeU, info.wrapModeV, info.wrapModeW, info.dimension, info.enableRandomWrite, info.useMipMap, info.autoGenerateMips, false, info.anisoLevel, info.mipMapBias, info.msaaSamples, info.bindTextureMS, info.useDynamicScale, false, info.memoryless, info.vrUsage, info.name);

        public RTHandle Alloc(Texture texture)
        {
            var rth = new RTHandle(this) { m_UseScaling = false };
            rth.SetTexture(texture);
            if (texture != null)
                rth.m_ReferenceSize = new Vector2Int(texture.width, texture.height);
            return rth;
        }

        public RTHandle Alloc(RenderTexture texture, bool transferOwnership = false)
        {
            var rth = new RTHandle(this) { m_UseScaling = false };
            rth.SetRenderTexture(texture, transferOwnership);
            if (texture != null)
                rth.m_ReferenceSize = new Vector2Int(texture.width, texture.height);
            if (transferOwnership)
                m_FixedRTs.Add(rth);
            return rth;
        }

        public RTHandle Alloc(RenderTargetIdentifier texture) => Alloc(texture, string.Empty);

        public RTHandle Alloc(RenderTargetIdentifier texture, string name)
        {
            var rth = new RTHandle(this) { m_UseScaling = false };
            rth.SetTexture(texture, name);
            return rth;
        }
    }

    public partial class BufferedRTHandleSystem : IDisposable
    {
        private readonly Dictionary<int, RTHandle[]> m_RTHandles = new Dictionary<int, RTHandle[]>();
        private RTHandleSystem m_RTHandleSystem = new RTHandleSystem();
        private bool m_DisposedValue;

        public int maxWidth => m_RTHandleSystem != null ? m_RTHandleSystem.GetMaxWidth() : 0;
        public int maxHeight => m_RTHandleSystem != null ? m_RTHandleSystem.GetMaxHeight() : 0;
        public RTHandleProperties rtHandleProperties => m_RTHandleSystem != null ? m_RTHandleSystem.rtHandleProperties : default;

        public RTHandle GetFrameRT(int bufferId, int frameIndex)
        {
            if (!m_RTHandles.TryGetValue(bufferId, out var handles) || handles == null)
                return null;
            if ((uint)frameIndex >= (uint)handles.Length)
                return null;
            return handles[frameIndex];
        }

        public void AllocBuffer(int bufferId, Func<RTHandleSystem, int, RTHandle> allocator, int bufferCount)
        {
            if (bufferCount <= 0 || allocator == null || m_RTHandleSystem == null)
                return;
            ReleaseBuffer(bufferId);
            var buffer = new RTHandle[bufferCount];
            for (int i = 0; i < bufferCount; i++)
                buffer[i] = allocator(m_RTHandleSystem, i);
            m_RTHandles[bufferId] = buffer;
        }

        public void AllocBuffer(int bufferId, int bufferCount, ref RenderTextureDescriptor descriptor, FilterMode filterMode = FilterMode.Point, TextureWrapMode wrapMode = TextureWrapMode.Repeat, bool isShadowMap = false, int anisoLevel = 1, float mipMapBias = 0f, string name = "")
        {
            if (bufferCount <= 0 || m_RTHandleSystem == null)
                return;
            ReleaseBuffer(bufferId);
            var desc = descriptor;
            GraphicsFormat fmt;
            DepthBits depthBits;
            if (desc.graphicsFormat != GraphicsFormat.None)
            {
                fmt = desc.graphicsFormat;
                depthBits = desc.depthBufferBits > 0 ? (DepthBits)desc.depthBufferBits : DepthBits.None;
            }
            else
            {
                depthBits = DepthBits.None;
                fmt = desc.depthStencilFormat != GraphicsFormat.None
                    ? desc.depthStencilFormat
                    : (desc.depthBufferBits > 0 ? GraphicsFormatUtility.GetDepthStencilFormat(desc.depthBufferBits) : GraphicsFormat.None);
            }
            var buffer = new RTHandle[bufferCount];
            for (int i = 0; i < bufferCount; i++)
            {
                buffer[i] = m_RTHandleSystem.Alloc(
                    Vector2.one,
                    slices: desc.volumeDepth,
                    depthBufferBits: depthBits,
                    colorFormat: fmt,
                    filterMode: filterMode,
                    wrapMode: wrapMode,
                    dimension: desc.dimension,
                    enableRandomWrite: desc.enableRandomWrite,
                    useMipMap: desc.useMipMap,
                    autoGenerateMips: desc.autoGenerateMips,
                    isShadowMap: isShadowMap,
                    anisoLevel: anisoLevel,
                    mipMapBias: mipMapBias,
                    msaaSamples: (MSAASamples)desc.msaaSamples,
                    bindTextureMS: desc.bindMS,
                    useDynamicScale: desc.useDynamicScale,
                    memoryless: desc.memoryless,
                    vrUsage: desc.vrUsage,
                    name: string.IsNullOrEmpty(name) ? $"BufferedRT_{bufferId}_{i}" : $"{name}_{i}");
            }
            m_RTHandles[bufferId] = buffer;
        }

        public void ReleaseBuffer(int bufferId)
        {
            if (m_RTHandles.TryGetValue(bufferId, out var handles))
            {
                for (int i = 0; i < handles.Length; i++)
                    m_RTHandleSystem?.Release(handles[i]);
                m_RTHandles.Remove(bufferId);
            }
        }

        public void SwapAndSetReferenceSize(int width, int height)
        {
            if (m_RTHandleSystem == null)
                return;
            if (m_RTHandleSystem.GetMaxWidth() == 0 || m_RTHandleSystem.GetMaxHeight() == 0)
                m_RTHandleSystem.Initialize(width, height);
            else
                m_RTHandleSystem.SetReferenceSize(width, height);

            foreach (var kv in m_RTHandles)
            {
                var arr = kv.Value;
                if (arr == null || arr.Length <= 1)
                    continue;
                var last = arr[arr.Length - 1];
                for (int i = arr.Length - 1; i > 0; i--)
                    arr[i] = arr[i - 1];
                arr[0] = last;
            }
        }

        public void ResetReferenceSize(int width, int height) => m_RTHandleSystem?.ResetReferenceSize(width, height);

        public int GetNumFramesAllocated(int bufferId) => m_RTHandles.TryGetValue(bufferId, out var h) && h != null ? h.Length : 0;

        public Vector2 CalculateRatioAgainstMaxSize(int width, int height)
        {
            int mw = Mathf.Max(maxWidth, 1);
            int mh = Mathf.Max(maxHeight, 1);
            return new Vector2((float)width / mw, (float)height / mh);
        }

        public void ClearBuffers(CommandBuffer cmd)
        {
            if (cmd == null) return;
            foreach (var kv in m_RTHandles)
            {
                var arr = kv.Value;
                if (arr == null) continue;
                for (int i = 0; i < arr.Length; i++)
                {
                    if (arr[i] != null)
                        CoreUtils.SetRenderTarget(cmd, arr[i], ClearFlag.Color, Color.clear);
                }
            }
        }

        public void ReleaseAll()
        {
            foreach (var kv in m_RTHandles)
            {
                var arr = kv.Value;
                if (arr == null) continue;
                for (int i = 0; i < arr.Length; i++)
                    m_RTHandleSystem.Release(arr[i]);
            }
            m_RTHandles.Clear();
        }

        public void Dispose()
        {
            if (m_DisposedValue) return;
            ReleaseAll();
            m_RTHandleSystem?.Dispose();
            m_RTHandleSystem = null;
            m_DisposedValue = true;
        }
    }

    public partial struct GlobalDynamicResolutionSettings
    {
        public static GlobalDynamicResolutionSettings NewDefault()
        {
            return new GlobalDynamicResolutionSettings
            {
                enabled = false,
                useMipBias = true,
                enableDLSS = false,
                DLSSPerfQualitySetting = 0,
                DLSSInjectionPoint = DynamicResolutionHandler.UpsamplerScheduleType.BeforePost,
                DLSSUseOptimalSettings = false,
                DLSSSharpness = 0.5f,
                fsrOverrideSharpness = false,
                fsrSharpness = 0.92f,
                maxPercentage = 100.0f,
                minPercentage = 100.0f,
                dynResType = DynamicResolutionType.Hardware,
                upsampleFilter = DynamicResUpscaleFilter.CatmullRom,
                forceResolution = false,
                forcedPercentage = 100.0f,
                lowResTransparencyMinimumThreshold = 0.0f,
                rayTracingHalfResThreshold = 50.0f,
                lowResSSGIMinimumThreshold = 50.0f,
                lowResVolumetricCloudsMinimumThreshold = 50.0f,
            };
        }
    }

    public partial class DynamicResolutionHandler
    {
        private static readonly DynamicResolutionHandler s_Instance = new DynamicResolutionHandler();
        public static DynamicResolutionHandler instance => s_Instance;

        private GlobalDynamicResolutionSettings m_Settings = GlobalDynamicResolutionSettings.NewDefault();
        private float m_CurrentFraction = 1.0f;
        private bool m_Enabled;
        private bool m_UseMipBias;
        private bool m_ForceSoftwareFallback;
        private Vector2Int m_LastScaledSize;

        public DynamicResUpscaleFilter filter { get; private set; }
        public Vector2Int finalViewport { get; set; }
        public bool runUpscalerFilterOnFullResolution { get; set; }
        public bool forcingResolution => m_Settings.forceResolution;
        public UpsamplerScheduleType upsamplerSchedule { get; set; }

        public void Update(GlobalDynamicResolutionSettings settings, Action OnResolutionChange = null)
        {
            m_Settings = settings;
            m_Enabled = settings.enabled;
            m_UseMipBias = settings.useMipBias;
            filter = settings.upsampleFilter;
            if (!m_Enabled)
            {
                m_CurrentFraction = 1.0f;
            }
            else if (settings.forceResolution)
            {
                m_CurrentFraction = Mathf.Clamp(settings.forcedPercentage / 100.0f, 0.1f, 1.0f);
            }
            else
            {
                float maxF = Mathf.Clamp(settings.maxPercentage / 100.0f, 0.1f, 1.0f);
                float minF = Mathf.Clamp(settings.minPercentage / 100.0f, 0.1f, maxF);
                m_CurrentFraction = Mathf.Clamp(m_CurrentFraction, minF, maxF);
            }
        }

        public void UpdateAndUseCamera(Camera camera, GlobalDynamicResolutionSettings? settings = null, Action OnResolutionChange = null)
        {
            if (settings.HasValue)
                Update(settings.Value, OnResolutionChange);
        }

        public bool DynamicResolutionEnabled() => m_Enabled;
        public bool HardwareDynamicResIsEnabled() => m_Enabled && !m_ForceSoftwareFallback && m_Settings.dynResType == DynamicResolutionType.Hardware;
        public bool SoftwareDynamicResIsEnabled() => m_Enabled && (m_ForceSoftwareFallback || m_Settings.dynResType == DynamicResolutionType.Software);
        public bool RequestsHardwareDynamicResolution() => m_Enabled && m_Settings.dynResType == DynamicResolutionType.Hardware;
        public void ForceSoftwareFallback() => m_ForceSoftwareFallback = true;
        public float GetCurrentScale() => m_Enabled ? m_CurrentFraction : 1.0f;
        public Vector2 GetResolvedScale() => m_Enabled ? new Vector2(m_CurrentFraction, m_CurrentFraction) : Vector2.one;
        public Vector2Int GetLastScaledSize() => m_LastScaledSize;

        public Vector2Int GetScaledSize(Vector2Int size)
        {
            if (!m_Enabled)
            {
                m_LastScaledSize = size;
                return size;
            }
            m_LastScaledSize = new Vector2Int(
                Mathf.Max(Mathf.CeilToInt(size.x * m_CurrentFraction), 1),
                Mathf.Max(Mathf.CeilToInt(size.y * m_CurrentFraction), 1));
            return m_LastScaledSize;
        }

        public Vector2Int ApplyScalesOnSize(Vector2Int size) => GetScaledSize(size);

        public float CalculateMipBias(Vector2Int inputResolution, Vector2Int outputResolution, bool forceApply = false)
        {
            if ((!m_Enabled || !m_UseMipBias) && !forceApply)
                return 0.0f;
            if (inputResolution.x <= 0 || outputResolution.x <= 0)
                return 0.0f;
            return Mathf.Log((float)inputResolution.x / (float)outputResolution.x, 2.0f);
        }
    }
}
