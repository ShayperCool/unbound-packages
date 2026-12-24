// Clean-room ContextContainer, CommandBufferPool, Raster/Compute/UnsafeCommandBuffer,
// CommandBufferHelpers, TextureDesc, BufferDesc, TextureHandle, BufferHandle,
// RenderGraph, RenderGraphBuilder, and RenderGraphUtils implementations.
// Designed for 0 B steady-state GC allocation, true O(V+E) backward-reachability dead-pass
// culling, pooled transient RenderTextures & GraphicsBuffers with EndFrame aging/eviction,
// MRT support, persistent shared textures, and real GPU command submission.
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RendererUtils;

namespace UnityEngine.Rendering
{
    public partial class ContextContainer : IDisposable
    {
        private static class TypeId<T>
        {
            public static readonly uint Value = s_TypeCount++;
        }

        private static uint s_TypeCount;

        private struct ItemSlot
        {
            public ContextItem Storage;
            public bool IsCreated;
        }

        private ItemSlot[] m_Items = new ItemSlot[64];
        private uint[] m_ActiveIds = new uint[64];
        private int m_ActiveCount;

        public ContextContainer() { }

        public T Get<T>() where T : ContextItem, new()
        {
            uint id = TypeId<T>.Value;
            if (!Contains(id))
                throw new InvalidOperationException($"Type {typeof(T).FullName} has not been created yet.");
            return (T)m_Items[id].Storage;
        }

        public T Create<T>() where T : ContextItem, new()
        {
            uint id = TypeId<T>.Value;
            if (Contains(id))
                throw new InvalidOperationException($"Type {typeof(T).FullName} has already been created.");
            return CreateAndGetData<T>(id);
        }

        public T GetOrCreate<T>() where T : ContextItem, new()
        {
            uint id = TypeId<T>.Value;
            if (Contains(id))
                return (T)m_Items[id].Storage;
            return CreateAndGetData<T>(id);
        }

        public bool Contains<T>() where T : ContextItem, new() => Contains(TypeId<T>.Value);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private bool Contains(uint typeId) => typeId < (uint)m_Items.Length && m_Items[typeId].IsCreated;

        private T CreateAndGetData<T>(uint typeId) where T : ContextItem, new()
        {
            if (typeId >= (uint)m_Items.Length)
            {
                int newLen = m_Items.Length;
                while (newLen <= (int)typeId) newLen *= 2;
                Array.Resize(ref m_Items, newLen);
            }
            ref var slot = ref m_Items[typeId];
            if (slot.Storage == null)
                slot.Storage = new T();
            slot.IsCreated = true;
            if (m_ActiveCount >= m_ActiveIds.Length)
                Array.Resize(ref m_ActiveIds, m_ActiveIds.Length * 2);
            m_ActiveIds[m_ActiveCount++] = typeId;
            return (T)slot.Storage;
        }

        public void Dispose()
        {
            for (int i = 0; i < m_ActiveCount; i++)
            {
                uint id = m_ActiveIds[i];
                m_Items[id].Storage?.Reset();
                m_Items[id].IsCreated = false;
            }
            m_ActiveCount = 0;
        }
    }

    public static partial class CommandBufferPool
    {
        private static readonly ObjectPool<CommandBuffer> s_BufferPool = new ObjectPool<CommandBuffer>(null, x => x.Clear());

        public static CommandBuffer Get()
        {
            var cmd = s_BufferPool.Get();
            cmd.name = string.Empty;
            return cmd;
        }

        public static CommandBuffer Get(string name)
        {
            var cmd = s_BufferPool.Get();
            cmd.name = name;
            return cmd;
        }

        public static void Release(CommandBuffer buffer)
        {
            if (buffer != null)
                s_BufferPool.Release(buffer);
        }
    }

    public partial class BaseCommandBuffer
    {
        internal void SetWrapped(CommandBuffer cmd) => m_WrappedCommandBuffer = cmd;
        public string name => m_WrappedCommandBuffer != null ? m_WrappedCommandBuffer.name : string.Empty;
        public int sizeInBytes => m_WrappedCommandBuffer != null ? m_WrappedCommandBuffer.sizeInBytes : 0;
    }

    public partial class RasterCommandBuffer
    {
        public void ClearRenderTarget(bool clearDepth, bool clearColor, Color backgroundColor)
            => m_WrappedCommandBuffer?.ClearRenderTarget(clearDepth, clearColor, backgroundColor);
        public void ClearRenderTarget(bool clearDepth, bool clearColor, Color backgroundColor, float depth)
            => m_WrappedCommandBuffer?.ClearRenderTarget(clearDepth, clearColor, backgroundColor, depth);
        public void ClearRenderTarget(bool clearDepth, bool clearColor, Color backgroundColor, float depth, uint stencil)
            => m_WrappedCommandBuffer?.ClearRenderTarget(clearDepth, clearColor, backgroundColor, depth, stencil);
        public void ClearRenderTarget(RTClearFlags clearFlags, Color backgroundColor, float depth, uint stencil)
            => m_WrappedCommandBuffer?.ClearRenderTarget(clearFlags, backgroundColor, depth, stencil);
        public void ClearRenderTarget(RTClearFlags clearFlags, Color[] backgroundColors, float depth, uint stencil)
            => m_WrappedCommandBuffer?.ClearRenderTarget(clearFlags, backgroundColors, depth, stencil);

        public void SetViewport(Rect pixelRect) => m_WrappedCommandBuffer?.SetViewport(pixelRect);
        public void EnableScissorRect(Rect scissor) => m_WrappedCommandBuffer?.EnableScissorRect(scissor);
        public void DisableScissorRect() => m_WrappedCommandBuffer?.DisableScissorRect();

        public void EnableShaderKeyword(string keyword) => m_WrappedCommandBuffer?.EnableShaderKeyword(keyword);
        public void DisableShaderKeyword(string keyword) => m_WrappedCommandBuffer?.DisableShaderKeyword(keyword);
        public void EnableKeyword(in GlobalKeyword keyword) => m_WrappedCommandBuffer?.EnableKeyword(in keyword);
        public void DisableKeyword(in GlobalKeyword keyword) => m_WrappedCommandBuffer?.DisableKeyword(in keyword);
        public void SetKeyword(in GlobalKeyword keyword, bool value) => m_WrappedCommandBuffer?.SetKeyword(in keyword, value);
        public void EnableKeyword(Material material, in LocalKeyword keyword) => m_WrappedCommandBuffer?.EnableKeyword(material, in keyword);
        public void DisableKeyword(Material material, in LocalKeyword keyword) => m_WrappedCommandBuffer?.DisableKeyword(material, in keyword);
        public void SetKeyword(Material material, in LocalKeyword keyword, bool value) => m_WrappedCommandBuffer?.SetKeyword(material, in keyword, value);

        public void BeginSample(string name) => m_WrappedCommandBuffer?.BeginSample(name);
        public void EndSample(string name) => m_WrappedCommandBuffer?.EndSample(name);
        public void BeginSample(CustomSampler sampler) => m_WrappedCommandBuffer?.BeginSample(sampler);
        public void EndSample(CustomSampler sampler) => m_WrappedCommandBuffer?.EndSample(sampler);
        public void BeginSample(Unity.Profiling.ProfilerMarker marker) => m_WrappedCommandBuffer?.BeginSample(marker);
        public void EndSample(Unity.Profiling.ProfilerMarker marker) => m_WrappedCommandBuffer?.EndSample(marker);

        public void DrawProcedural(Matrix4x4 matrix, Material material, int shaderPass, MeshTopology topology, int vertexCount, int instanceCount, MaterialPropertyBlock properties)
            => m_WrappedCommandBuffer?.DrawProcedural(matrix, material, shaderPass, topology, vertexCount, instanceCount, properties);
        public void DrawProcedural(Matrix4x4 matrix, Material material, int shaderPass, MeshTopology topology, int vertexCount, int instanceCount)
            => m_WrappedCommandBuffer?.DrawProcedural(matrix, material, shaderPass, topology, vertexCount, instanceCount);
        public void DrawProcedural(Matrix4x4 matrix, Material material, int shaderPass, MeshTopology topology, int vertexCount)
            => m_WrappedCommandBuffer?.DrawProcedural(matrix, material, shaderPass, topology, vertexCount);
        public void DrawMesh(Mesh mesh, Matrix4x4 matrix, Material material, int submeshIndex, int shaderPass, MaterialPropertyBlock properties)
            => m_WrappedCommandBuffer?.DrawMesh(mesh, matrix, material, submeshIndex, shaderPass, properties);
        public void DrawMesh(Mesh mesh, Matrix4x4 matrix, Material material, int submeshIndex, int shaderPass)
            => m_WrappedCommandBuffer?.DrawMesh(mesh, matrix, material, submeshIndex, shaderPass);
        public void DrawMesh(Mesh mesh, Matrix4x4 matrix, Material material, int submeshIndex)
            => m_WrappedCommandBuffer?.DrawMesh(mesh, matrix, material, submeshIndex);
        public void DrawMesh(Mesh mesh, Matrix4x4 matrix, Material material)
            => m_WrappedCommandBuffer?.DrawMesh(mesh, matrix, material);
        public void DrawRendererList(RendererList rendererList)
            => m_WrappedCommandBuffer?.DrawRendererList(rendererList);

        public void SetGlobalFloat(int nameID, float value) => m_WrappedCommandBuffer?.SetGlobalFloat(nameID, value);
        public void SetGlobalFloat(string name, float value) => m_WrappedCommandBuffer?.SetGlobalFloat(name, value);
        public void SetGlobalInt(int nameID, int value) => m_WrappedCommandBuffer?.SetGlobalInt(nameID, value);
        public void SetGlobalInt(string name, int value) => m_WrappedCommandBuffer?.SetGlobalInt(name, value);
        public void SetGlobalInteger(int nameID, int value) => m_WrappedCommandBuffer?.SetGlobalInteger(nameID, value);
        public void SetGlobalInteger(string name, int value) => m_WrappedCommandBuffer?.SetGlobalInteger(name, value);
        public void SetGlobalVector(int nameID, Vector4 value) => m_WrappedCommandBuffer?.SetGlobalVector(nameID, value);
        public void SetGlobalVector(string name, Vector4 value) => m_WrappedCommandBuffer?.SetGlobalVector(name, value);
        public void SetGlobalColor(int nameID, Color value) => m_WrappedCommandBuffer?.SetGlobalColor(nameID, value);
        public void SetGlobalColor(string name, Color value) => m_WrappedCommandBuffer?.SetGlobalColor(name, value);
        public void SetGlobalMatrix(int nameID, Matrix4x4 value) => m_WrappedCommandBuffer?.SetGlobalMatrix(nameID, value);
        public void SetGlobalMatrix(string name, Matrix4x4 value) => m_WrappedCommandBuffer?.SetGlobalMatrix(name, value);
        public void SetGlobalTexture(int nameID, RenderGraphModule.TextureHandle value) => m_WrappedCommandBuffer?.SetGlobalTexture(nameID, (RenderTargetIdentifier)value);
        public void SetGlobalTexture(string name, RenderGraphModule.TextureHandle value) => m_WrappedCommandBuffer?.SetGlobalTexture(name, (RenderTargetIdentifier)value);
        public void SetGlobalTexture(int nameID, RenderGraphModule.TextureHandle value, RenderTextureSubElement element) => m_WrappedCommandBuffer?.SetGlobalTexture(nameID, (RenderTargetIdentifier)value, element);
        public void SetGlobalTexture(string name, RenderGraphModule.TextureHandle value, RenderTextureSubElement element) => m_WrappedCommandBuffer?.SetGlobalTexture(name, (RenderTargetIdentifier)value, element);
        public void SetViewProjectionMatrices(Matrix4x4 view, Matrix4x4 proj) => m_WrappedCommandBuffer?.SetViewProjectionMatrices(view, proj);
        public void SetInvertCulling(bool invertCulling) => m_WrappedCommandBuffer?.SetInvertCulling(invertCulling);
    }

    public partial class ComputeCommandBuffer
    {
        public void DispatchCompute(ComputeShader computeShader, int kernelIndex, int threadGroupsX, int threadGroupsY, int threadGroupsZ)
            => m_WrappedCommandBuffer?.DispatchCompute(computeShader, kernelIndex, threadGroupsX, threadGroupsY, threadGroupsZ);
        public void DispatchCompute(ComputeShader computeShader, int kernelIndex, ComputeBuffer indirectBuffer, uint argsOffset)
            => m_WrappedCommandBuffer?.DispatchCompute(computeShader, kernelIndex, indirectBuffer, argsOffset);
        public void DispatchCompute(ComputeShader computeShader, int kernelIndex, GraphicsBuffer indirectBuffer, uint argsOffset)
            => m_WrappedCommandBuffer?.DispatchCompute(computeShader, kernelIndex, indirectBuffer, argsOffset);
        public void BeginSample(string name) => m_WrappedCommandBuffer?.BeginSample(name);
        public void EndSample(string name) => m_WrappedCommandBuffer?.EndSample(name);
        public void BeginSample(CustomSampler sampler) => m_WrappedCommandBuffer?.BeginSample(sampler);
        public void EndSample(CustomSampler sampler) => m_WrappedCommandBuffer?.EndSample(sampler);
        public void EnableShaderKeyword(string keyword) => m_WrappedCommandBuffer?.EnableShaderKeyword(keyword);
        public void DisableShaderKeyword(string keyword) => m_WrappedCommandBuffer?.DisableShaderKeyword(keyword);
        public void SetComputeFloatParam(ComputeShader computeShader, int nameID, float val) => m_WrappedCommandBuffer?.SetComputeFloatParam(computeShader, nameID, val);
        public void SetComputeIntParam(ComputeShader computeShader, int nameID, int val) => m_WrappedCommandBuffer?.SetComputeIntParam(computeShader, nameID, val);
        public void SetComputeVectorParam(ComputeShader computeShader, int nameID, Vector4 val) => m_WrappedCommandBuffer?.SetComputeVectorParam(computeShader, nameID, val);
        public void SetComputeTextureParam(ComputeShader computeShader, int kernelIndex, int nameID, RenderGraphModule.TextureHandle rt)
            => m_WrappedCommandBuffer?.SetComputeTextureParam(computeShader, kernelIndex, nameID, (RenderTargetIdentifier)rt);
        public void SetComputeBufferParam(ComputeShader computeShader, int kernelIndex, int nameID, GraphicsBuffer buffer)
            => m_WrappedCommandBuffer?.SetComputeBufferParam(computeShader, kernelIndex, nameID, buffer);
    }

    public partial class UnsafeCommandBuffer
    {
        public void Clear() => m_WrappedCommandBuffer?.Clear();
        public void ClearRenderTarget(bool clearDepth, bool clearColor, Color backgroundColor)
            => m_WrappedCommandBuffer?.ClearRenderTarget(clearDepth, clearColor, backgroundColor);
        public void ClearRenderTarget(bool clearDepth, bool clearColor, Color backgroundColor, float depth)
            => m_WrappedCommandBuffer?.ClearRenderTarget(clearDepth, clearColor, backgroundColor, depth);
        public void ClearRenderTarget(bool clearDepth, bool clearColor, Color backgroundColor, float depth, uint stencil)
            => m_WrappedCommandBuffer?.ClearRenderTarget(clearDepth, clearColor, backgroundColor, depth, stencil);
        public void SetRenderTarget(RenderTargetIdentifier rt) => m_WrappedCommandBuffer?.SetRenderTarget(rt);
        public void SetRenderTarget(RenderTargetIdentifier color, RenderTargetIdentifier depth) => m_WrappedCommandBuffer?.SetRenderTarget(color, depth);
        public void SetViewport(Rect pixelRect) => m_WrappedCommandBuffer?.SetViewport(pixelRect);
        public void DrawProcedural(Matrix4x4 matrix, Material material, int shaderPass, MeshTopology topology, int vertexCount, int instanceCount, MaterialPropertyBlock properties)
            => m_WrappedCommandBuffer?.DrawProcedural(matrix, material, shaderPass, topology, vertexCount, instanceCount, properties);
        public void BeginSample(string name) => m_WrappedCommandBuffer?.BeginSample(name);
        public void EndSample(string name) => m_WrappedCommandBuffer?.EndSample(name);
        public void BeginSample(CustomSampler sampler) => m_WrappedCommandBuffer?.BeginSample(sampler);
        public void EndSample(CustomSampler sampler) => m_WrappedCommandBuffer?.EndSample(sampler);
        public void EnableShaderKeyword(string keyword) => m_WrappedCommandBuffer?.EnableShaderKeyword(keyword);
        public void DisableShaderKeyword(string keyword) => m_WrappedCommandBuffer?.DisableShaderKeyword(keyword);
        public void SetGlobalTexture(int nameID, RenderGraphModule.TextureHandle value) => m_WrappedCommandBuffer?.SetGlobalTexture(nameID, (RenderTargetIdentifier)value);
    }

    public partial struct CommandBufferHelpers
    {
        private static readonly RasterCommandBuffer s_Raster = new RasterCommandBuffer();
        private static readonly ComputeCommandBuffer s_Compute = new ComputeCommandBuffer();
        private static readonly UnsafeCommandBuffer s_Unsafe = new UnsafeCommandBuffer();

        public static RasterCommandBuffer GetRasterCommandBuffer(CommandBuffer baseBuffer)
        {
            s_Raster.SetWrapped(baseBuffer);
            return s_Raster;
        }

        public static ComputeCommandBuffer GetComputeCommandBuffer(CommandBuffer baseBuffer)
        {
            s_Compute.SetWrapped(baseBuffer);
            return s_Compute;
        }

        public static UnsafeCommandBuffer GetUnsafeCommandBuffer(CommandBuffer baseBuffer)
        {
            s_Unsafe.SetWrapped(baseBuffer);
            return s_Unsafe;
        }

        public static CommandBuffer GetNativeCommandBuffer(UnsafeCommandBuffer baseBuffer)
            => baseBuffer != null ? baseBuffer.m_WrappedCommandBuffer : null;
    }
}

namespace UnityEngine.Rendering.RenderGraphModule
{
    public partial struct BufferDesc
    {
        public BufferDesc(int count, int stride)
        {
            this = default;
            this.count = count;
            this.stride = stride;
            target = GraphicsBuffer.Target.Structured;
            usageFlags = GraphicsBuffer.UsageFlags.None;
        }

        public BufferDesc(int count, int stride, GraphicsBuffer.Target target)
        {
            this = default;
            this.count = count;
            this.stride = stride;
            this.target = target;
            usageFlags = GraphicsBuffer.UsageFlags.None;
        }

        public override int GetHashCode() => HashCode.Combine(count, stride, target, usageFlags);
    }

    public partial struct TextureDesc
    {
        private void InitDefaultValues(bool dynamicResolution, bool xrReady)
        {
            useDynamicScale = dynamicResolution;
            vrUsage = xrReady ? VRTextureUsage.TwoEyes : VRTextureUsage.None;
            slices = 1;
            dimension = TextureDimension.Tex2D;
            filterMode = FilterMode.Point;
            wrapMode = TextureWrapMode.Clamp;
            anisoLevel = 1;
            msaaSamples = MSAASamples.None;
            autoGenerateMips = true;
            format = GraphicsFormat.R8G8B8A8_UNorm;
            clearColor = Color.black;
        }

        public TextureDesc(int width, int height, bool dynamicResolution = false, bool xrReady = false)
        {
            this = default;
            InitDefaultValues(dynamicResolution, xrReady);
            sizeMode = TextureSizeMode.Explicit;
            this.width = width;
            this.height = height;
        }

        public TextureDesc(Vector2 scale, bool dynamicResolution = false, bool xrReady = false)
        {
            this = default;
            InitDefaultValues(dynamicResolution, xrReady);
            sizeMode = TextureSizeMode.Scale;
            this.scale = scale;
        }

        public TextureDesc(ScaleFunc func, bool dynamicResolution = false, bool xrReady = false)
        {
            this = default;
            InitDefaultValues(dynamicResolution, xrReady);
            sizeMode = TextureSizeMode.Functor;
            this.func = func;
        }

        public TextureDesc(TextureDesc input)
        {
            this = input;
        }

        public TextureDesc(RenderTexture input)
        {
            this = default;
            InitDefaultValues(false, false);
            if (input != null)
            {
                sizeMode = TextureSizeMode.Explicit;
                width = input.width;
                height = input.height;
                slices = input.volumeDepth;
                format = input.graphicsFormat != GraphicsFormat.None ? input.graphicsFormat : input.depthStencilFormat;
                dimension = input.dimension;
                enableRandomWrite = input.enableRandomWrite;
                useMipMap = input.useMipMap;
                autoGenerateMips = input.autoGenerateMips;
                msaaSamples = (MSAASamples)input.antiAliasing;
                filterMode = input.filterMode;
                wrapMode = input.wrapMode;
                anisoLevel = input.anisoLevel;
                mipMapBias = input.mipMapBias;
                isShadowMap = input.descriptor.shadowSamplingMode != ShadowSamplingMode.None;
                name = input.name;
            }
        }

        public TextureDesc(RenderTextureDescriptor input)
        {
            this = default;
            InitDefaultValues(input.useDynamicScale, false);
            sizeMode = TextureSizeMode.Explicit;
            width = input.width;
            height = input.height;
            slices = input.volumeDepth;
            format = input.graphicsFormat != GraphicsFormat.None
                ? input.graphicsFormat
                : (input.depthStencilFormat != GraphicsFormat.None
                    ? input.depthStencilFormat
                    : (input.depthBufferBits > 0 ? GraphicsFormatUtility.GetDepthStencilFormat(input.depthBufferBits) : GraphicsFormat.None));
            dimension = input.dimension;
            enableRandomWrite = input.enableRandomWrite;
            useMipMap = input.useMipMap;
            autoGenerateMips = input.autoGenerateMips;
            msaaSamples = (MSAASamples)input.msaaSamples;
            memoryless = input.memoryless;
            vrUsage = input.vrUsage;
            isShadowMap = input.shadowSamplingMode != ShadowSamplingMode.None;
        }

        public GraphicsFormat colorFormat
        {
            get => GraphicsFormatUtility.IsDepthFormat(format) ? GraphicsFormat.None : format;
            set
            {
                if (value != GraphicsFormat.None)
                    format = value;
                else if (!GraphicsFormatUtility.IsDepthFormat(format))
                    format = GraphicsFormat.None;
            }
        }

        public DepthBits depthBufferBits
        {
            get
            {
                if (!GraphicsFormatUtility.IsDepthFormat(format)) return DepthBits.None;
                return (DepthBits)GraphicsFormatUtility.GetDepthBits(format);
            }
            set
            {
                if (value == DepthBits.None) return;
                format = GraphicsFormatUtility.GetDepthStencilFormat((int)value);
            }
        }

        public Vector2Int CalculateFinalDimensions()
        {
            return sizeMode switch
            {
                TextureSizeMode.Explicit => new Vector2Int(Mathf.Max(width, 1), Mathf.Max(height, 1)),
                TextureSizeMode.Scale => RTHandles.CalculateDimensions(scale),
                TextureSizeMode.Functor => func != null ? RTHandles.CalculateDimensions(func) : new Vector2Int(Mathf.Max(width, 1), Mathf.Max(height, 1)),
                _ => new Vector2Int(Mathf.Max(width, 1), Mathf.Max(height, 1)),
            };
        }

        public override int GetHashCode() => HashCode.Combine(width, height, slices, format, dimension, msaaSamples, enableRandomWrite, useMipMap);
    }

    public partial struct TextureHandle
    {
        internal int m_Index; // 1-based index (with k_SharedBit set for persistent shared textures)
        internal RenderGraph m_Graph;

        private static readonly TextureHandle s_NullHandle = default;
        public static TextureHandle nullHandle => s_NullHandle;

        internal TextureHandle(int index, RenderGraph graph)
        {
            m_Index = index;
            m_Graph = graph;
        }

        public bool IsValid() => m_Index != 0 && m_Graph != null;

        public TextureDesc GetDescriptor(RenderGraph renderGraph)
        {
            var g = renderGraph ?? m_Graph;
            return g != null ? g.GetTextureDescInternal(m_Index) : default;
        }

        public static implicit operator RenderTargetIdentifier(TextureHandle texture)
        {
            if (texture.m_Index == 0 || texture.m_Graph == null)
                return default;
            return texture.m_Graph.ResolveTextureIdentifier(texture.m_Index);
        }

        public static implicit operator Texture(TextureHandle texture)
        {
            if (texture.m_Index == 0 || texture.m_Graph == null)
                return null;
            return texture.m_Graph.ResolveTextureObject(texture.m_Index);
        }

        public static implicit operator RenderTexture(TextureHandle texture)
        {
            if (texture.m_Index == 0 || texture.m_Graph == null)
                return null;
            return texture.m_Graph.ResolveRenderTexture(texture.m_Index);
        }

        public static implicit operator RTHandle(TextureHandle texture)
        {
            if (texture.m_Index == 0 || texture.m_Graph == null)
                return null;
            return texture.m_Graph.ResolveRTHandle(texture.m_Index);
        }
    }

    public partial struct BufferHandle
    {
        internal int m_Index; // 1-based
        internal RenderGraph m_Graph;

        private static readonly BufferHandle s_NullHandle = default;
        public static BufferHandle nullHandle => s_NullHandle;

        internal BufferHandle(int index, RenderGraph graph)
        {
            m_Index = index;
            m_Graph = graph;
        }

        public bool IsValid() => m_Index > 0 && m_Graph != null;

        public static implicit operator GraphicsBuffer(BufferHandle buffer)
        {
            if (buffer.m_Index <= 0 || buffer.m_Graph == null)
                return null;
            return buffer.m_Graph.ResolveGraphicsBuffer(buffer.m_Index);
        }
    }

    public partial struct RendererListHandle
    {
        internal int m_Index;
        internal RenderGraph m_Graph;
        public bool IsValid() => m_Index > 0 && m_Graph != null;
    }

    public partial struct RasterGraphContext
    {
        public void FromInternalContext(InternalRenderGraphContext context) { }
    }

    public partial class ComputeGraphContext
    {
        public void FromInternalContext(InternalRenderGraphContext context) { }
    }

    public partial class UnsafeGraphContext
    {
        public void FromInternalContext(InternalRenderGraphContext context) { }
    }

    public partial struct RenderGraphContext
    {
        internal CommandBuffer m_Cmd;
        internal ScriptableRenderContext m_RenderContext;
        public CommandBuffer cmd => m_Cmd;
        public ScriptableRenderContext renderContext => m_RenderContext;
    }

    public partial struct RenderGraphBuilder : IDisposable
    {
        internal RenderGraph m_Graph;
        internal RenderGraph.PassRecord m_Pass;

        internal RenderGraphBuilder(RenderGraph graph, RenderGraph.PassRecord pass)
        {
            m_Graph = graph;
            m_Pass = pass;
        }

        public void Dispose()
        {
            m_Graph = null;
            m_Pass = null;
        }

        public void AllowPassCulling(bool value) { if (m_Pass != null) m_Pass.AllowPassCulling = value; }
        public void AllowRendererListCulling(bool value) { }
        public void EnableAsyncCompute(bool value) { }
        public void EnableFoveatedRasterization(bool value) { }

        public TextureHandle ReadTexture(in TextureHandle input)
        {
            m_Graph?.RecordTextureAccess(m_Pass, input.m_Index, AccessFlags.Read);
            return input;
        }

        public TextureHandle WriteTexture(in TextureHandle input)
        {
            m_Graph?.RecordTextureAccess(m_Pass, input.m_Index, AccessFlags.Write);
            return input;
        }

        public TextureHandle ReadWriteTexture(in TextureHandle input)
        {
            m_Graph?.RecordTextureAccess(m_Pass, input.m_Index, AccessFlags.ReadWrite);
            return input;
        }

        public TextureHandle UseColorBuffer(in TextureHandle input, int index)
        {
            m_Graph?.RecordColorAttachment(m_Pass, input.m_Index, index, AccessFlags.Write, 0, -1);
            return input;
        }

        public TextureHandle UseDepthBuffer(in TextureHandle input, DepthAccess flags)
        {
            AccessFlags af = AccessFlags.None;
            if ((flags & DepthAccess.Read) != 0) af |= AccessFlags.Read;
            if ((flags & DepthAccess.Write) != 0) af |= AccessFlags.Write;
            m_Graph?.RecordDepthAttachment(m_Pass, input.m_Index, af, 0, -1);
            return input;
        }

        public BufferHandle ReadBuffer(in BufferHandle input)
        {
            m_Graph?.RecordBufferAccess(m_Pass, input.m_Index, AccessFlags.Read);
            return input;
        }

        public BufferHandle WriteBuffer(in BufferHandle input)
        {
            m_Graph?.RecordBufferAccess(m_Pass, input.m_Index, AccessFlags.Write);
            return input;
        }

        public TextureHandle CreateTransientTexture(in TextureDesc desc)
        {
            if (m_Graph == null) return TextureHandle.nullHandle;
            var h = m_Graph.CreateTexture(in desc);
            m_Graph.RecordTextureAccess(m_Pass, h.m_Index, AccessFlags.Write);
            return h;
        }

        public TextureHandle CreateTransientTexture(in TextureHandle texture)
        {
            if (m_Graph == null) return TextureHandle.nullHandle;
            var desc = m_Graph.GetTextureDescInternal(texture.m_Index);
            return CreateTransientTexture(in desc);
        }

        public BufferHandle CreateTransientBuffer(in BufferDesc desc)
        {
            if (m_Graph == null) return BufferHandle.nullHandle;
            var h = m_Graph.CreateBuffer(in desc);
            m_Graph.RecordBufferAccess(m_Pass, h.m_Index, AccessFlags.Write);
            return h;
        }

        public BufferHandle CreateTransientBuffer(in BufferHandle graphicsbuffer)
        {
            if (m_Graph == null) return BufferHandle.nullHandle;
            var h = m_Graph.CreateBuffer(in graphicsbuffer);
            m_Graph.RecordBufferAccess(m_Pass, h.m_Index, AccessFlags.Write);
            return h;
        }

        public RendererListHandle UseRendererList(in RendererListHandle input) => input;
        public RendererListHandle DependsOn(in RendererListHandle input) => input;

        public void SetRenderFunc<PassData>(BaseRenderFunc<PassData, RenderGraphContext> renderFunc) where PassData : class, new()
        {
            if (m_Pass?.Runner is RenderGraph.TypedPassRunner<PassData, RenderGraphContext> r)
                r.Func = renderFunc;
        }
    }

    public partial class RenderGraph
    {
        private const int k_SharedTextureBit = 0x40000000;
        private const int k_MaxPooledIdleFrames = 10;
        private const int k_MaxMRT = 8;

        internal enum PassKind : byte
        {
            Raster,
            Compute,
            Unsafe,
            Legacy,
        }

        private struct TexturePoolKey : IEquatable<TexturePoolKey>
        {
            public int Width;
            public int Height;
            public int Slices;
            public GraphicsFormat Format;
            public TextureDimension Dimension;
            public MSAASamples Msaa;
            public bool RandomWrite;
            public bool UseMipMap;
            public bool AutoGenerateMips;
            public bool BindTextureMS;
            public bool IsShadowMap;

            public bool Equals(TexturePoolKey o) =>
                Width == o.Width && Height == o.Height && Slices == o.Slices &&
                Format == o.Format && Dimension == o.Dimension && Msaa == o.Msaa &&
                RandomWrite == o.RandomWrite && UseMipMap == o.UseMipMap &&
                AutoGenerateMips == o.AutoGenerateMips && BindTextureMS == o.BindTextureMS &&
                IsShadowMap == o.IsShadowMap;

            public override bool Equals(object obj) => obj is TexturePoolKey o && Equals(o);
            public override int GetHashCode()
            {
                var h = new HashCode();
                h.Add(Width); h.Add(Height); h.Add(Slices);
                h.Add((int)Format); h.Add((int)Dimension); h.Add((int)Msaa);
                h.Add(RandomWrite); h.Add(UseMipMap);
                h.Add(AutoGenerateMips); h.Add(BindTextureMS); h.Add(IsShadowMap);
                return h.ToHashCode();
            }
        }

        private struct PooledRTEntry
        {
            public RenderTexture RT;
            public int LastUsedFrame;
        }

        private struct BufferPoolKey : IEquatable<BufferPoolKey>
        {
            public int Count;
            public int Stride;
            public GraphicsBuffer.Target Target;
            public GraphicsBuffer.UsageFlags Usage;

            public bool Equals(BufferPoolKey o) => Count == o.Count && Stride == o.Stride && Target == o.Target && Usage == o.Usage;
            public override bool Equals(object obj) => obj is BufferPoolKey o && Equals(o);
            public override int GetHashCode() => HashCode.Combine(Count, Stride, (int)Target, (int)Usage);
        }

        private struct PooledBufferEntry
        {
            public GraphicsBuffer Buffer;
            public int LastUsedFrame;
        }

        private struct TextureResourceEntry
        {
            public TextureDesc Desc;
            public bool Imported;
            public bool Shared;
            public bool Cleared;
            public bool HasCustomInfo;
            public RenderTargetInfo CustomInfo;
            public bool ClearOnFirstUse;
            public Color ClearColor;
            public RTHandle ImportedRT;
            public RenderTargetIdentifier BackbufferId;
            public bool IsBackbuffer;
            public RenderTexture PooledRT;
            public RTHandle TransientRTHandle;
            public TexturePoolKey PoolKey;
            public int LastWriterPass;
        }

        private struct BufferResourceEntry
        {
            public BufferDesc Desc;
            public bool Imported;
            public GraphicsBuffer Buffer;
            public BufferPoolKey PoolKey;
            public int LastWriterPass;
        }

        internal abstract class PassRunnerBase
        {
            public abstract void Execute(RenderGraph graph, CommandBuffer cmd);
            public abstract void ReturnToPool(RenderGraph graph);
        }

        // Instance-scoped runner & pass-data pools (cleared cleanly in RenderGraph.Cleanup() -> zero static retention!)
        internal sealed class InstancePoolBucket<TPassData, TContext> where TPassData : class, new()
        {
            public readonly Stack<TypedPassRunner<TPassData, TContext>> Runners = new Stack<TypedPassRunner<TPassData, TContext>>();
            public readonly Stack<TPassData> Data = new Stack<TPassData>();
        }

        private readonly Dictionary<(Type, Type), object> m_PassPools = new Dictionary<(Type, Type), object>();

        private InstancePoolBucket<TPassData, TContext> GetOrCreateBucket<TPassData, TContext>() where TPassData : class, new()
        {
            var key = (typeof(TPassData), typeof(TContext));
            if (m_PassPools.TryGetValue(key, out var obj))
                return (InstancePoolBucket<TPassData, TContext>)obj;
            var bucket = new InstancePoolBucket<TPassData, TContext>();
            m_PassPools[key] = bucket;
            return bucket;
        }

        internal sealed class TypedPassRunner<TPassData, TContext> : PassRunnerBase where TPassData : class, new()
        {
            public TPassData Data;
            public BaseRenderFunc<TPassData, TContext> Func;
            internal InstancePoolBucket<TPassData, TContext> Bucket;

            public static TypedPassRunner<TPassData, TContext> Rent(RenderGraph graph, out TPassData data)
            {
                var bucket = graph.GetOrCreateBucket<TPassData, TContext>();
                var runner = bucket.Runners.Count > 0 ? bucket.Runners.Pop() : new TypedPassRunner<TPassData, TContext> { Bucket = bucket };
                data = bucket.Data.Count > 0 ? bucket.Data.Pop() : new TPassData();
                runner.Data = data;
                runner.Func = null;
                return runner;
            }

            public override void Execute(RenderGraph graph, CommandBuffer cmd)
            {
                if (Func == null)
                    return;
                if (typeof(TContext) == typeof(RasterGraphContext))
                {
                    graph.m_RasterCmd.SetWrapped(cmd);
                    var ctx = new RasterGraphContext
                    {
                        cmd = graph.m_RasterCmd,
                        m_DefaultResources = graph.defaultResources,
                        m_RenderGraphPool = graph.m_RenderGraphPool,
                    };
                    ((BaseRenderFunc<TPassData, RasterGraphContext>)(object)Func)(Data, ctx);
                }
                else if (typeof(TContext) == typeof(ComputeGraphContext))
                {
                    graph.m_ComputeCmd.SetWrapped(cmd);
                    graph.m_ComputeCtx.cmd = graph.m_ComputeCmd;
                    graph.m_ComputeCtx.m_DefaultResources = graph.defaultResources;
                    graph.m_ComputeCtx.m_RenderGraphPool = graph.m_RenderGraphPool;
                    ((BaseRenderFunc<TPassData, ComputeGraphContext>)(object)Func)(Data, (ComputeGraphContext)(object)graph.m_ComputeCtx);
                }
                else if (typeof(TContext) == typeof(UnsafeGraphContext))
                {
                    graph.m_UnsafeCmd.SetWrapped(cmd);
                    graph.m_UnsafeCtx.cmd = graph.m_UnsafeCmd;
                    graph.m_UnsafeCtx.m_DefaultResources = graph.defaultResources;
                    graph.m_UnsafeCtx.m_RenderGraphPool = graph.m_RenderGraphPool;
                    ((BaseRenderFunc<TPassData, UnsafeGraphContext>)(object)Func)(Data, (UnsafeGraphContext)(object)graph.m_UnsafeCtx);
                }
                else if (typeof(TContext) == typeof(RenderGraphContext))
                {
                    var lctx = new RenderGraphContext
                    {
                        m_Cmd = cmd,
                        m_RenderContext = graph.m_CurrentParams.scriptableRenderContext,
                        m_DefaultResources = graph.defaultResources,
                        m_RenderGraphPool = graph.m_RenderGraphPool,
                    };
                    ((BaseRenderFunc<TPassData, RenderGraphContext>)(object)Func)(Data, lctx);
                }
            }

            public override void ReturnToPool(RenderGraph graph)
            {
                if (Data != null)
                {
                    Bucket.Data.Push(Data);
                    Data = null;
                }
                Func = null;
                Bucket.Runners.Push(this);
            }
        }

        internal sealed class PassRecord
        {
            public int Index;
            public string Name;
            public PassKind Kind;
            public bool AllowPassCulling;
            public bool AllowGlobalState;
            public bool Culled;
            public PassRunnerBase Runner;

            public readonly List<int> ReadTextures = new List<int>(8);
            public readonly List<int> ReadTextureProducers = new List<int>(8);
            public readonly List<int> WriteTextures = new List<int>(4);
            public readonly List<int> ReadBuffers = new List<int>(4);
            public readonly List<int> ReadBufferProducers = new List<int>(4);
            public readonly List<int> WriteBuffers = new List<int>(4);
            public readonly List<(int texIndex, int propId)> GlobalTexturesAfterPass = new List<(int, int)>(2);
            public readonly List<(int texIndex, int slotIndex)> InputAttachments = new List<(int, int)>(4);

            public readonly int[] ColorAttachments = new int[k_MaxMRT];
            public int ColorAttachmentCount;
            public int ColorMipLevel;
            public int ColorDepthSlice;
            public int DepthAttachment;

            public void Reset(int index, string name, PassKind kind)
            {
                Index = index;
                Name = name;
                Kind = kind;
                AllowPassCulling = true;
                AllowGlobalState = false;
                Culled = true;
                Runner = null;
                ReadTextures.Clear();
                ReadTextureProducers.Clear();
                WriteTextures.Clear();
                ReadBuffers.Clear();
                ReadBufferProducers.Clear();
                WriteBuffers.Clear();
                GlobalTexturesAfterPass.Clear();
                InputAttachments.Clear();
                for (int i = 0; i < k_MaxMRT; i++) ColorAttachments[i] = 0;
                ColorAttachmentCount = 0;
                ColorMipLevel = 0;
                ColorDepthSlice = -1;
                DepthAttachment = 0;
            }
        }

        private sealed class UnifiedPassBuilder : IRasterRenderGraphBuilder, IComputeRenderGraphBuilder, IUnsafeRenderGraphBuilder
        {
            private RenderGraph m_Graph;
            private PassRecord m_Pass;

            public void Init(RenderGraph graph, PassRecord pass)
            {
                m_Graph = graph;
                m_Pass = pass;
            }

            public void Dispose()
            {
                m_Graph = null;
                m_Pass = null;
            }

            public void AllowPassCulling(bool value) { if (m_Pass != null) m_Pass.AllowPassCulling = value; }
            public void AllowGlobalStateModification(bool value) { if (m_Pass != null) m_Pass.AllowGlobalState = value; }
            public void EnableAsyncCompute(bool value) { }
            public void EnableFoveatedRasterization(bool value) { }
            public void UseAllGlobalTextures(bool enable)
            {
                if (enable)
                    m_Graph?.RecordUseAllGlobalTextures(m_Pass);
            }
            public void UseGlobalTexture(int propertyId, AccessFlags flags = AccessFlags.Read)
                => m_Graph?.RecordUseGlobalTexture(m_Pass, propertyId, flags);
            public void UseRendererList(in RendererListHandle input) { }

            public void UseTexture(in TextureHandle input, AccessFlags flags = AccessFlags.Read)
                => m_Graph?.RecordTextureAccess(m_Pass, input.m_Index, flags);

            public BufferHandle UseBuffer(in BufferHandle input, AccessFlags flags = AccessFlags.Read)
            {
                m_Graph?.RecordBufferAccess(m_Pass, input.m_Index, flags);
                return input;
            }

            public TextureHandle CreateTransientTexture(in TextureDesc desc)
            {
                var h = m_Graph.CreateTexture(in desc);
                m_Graph.RecordTextureAccess(m_Pass, h.m_Index, AccessFlags.Write);
                return h;
            }

            public TextureHandle CreateTransientTexture(in TextureHandle texture)
            {
                var desc = m_Graph.GetTextureDescInternal(texture.m_Index);
                return CreateTransientTexture(in desc);
            }

            public BufferHandle CreateTransientBuffer(in BufferDesc desc)
            {
                var h = m_Graph.CreateBuffer(in desc);
                m_Graph.RecordBufferAccess(m_Pass, h.m_Index, AccessFlags.Write);
                return h;
            }

            public BufferHandle CreateTransientBuffer(in BufferHandle computebuffer)
            {
                var h = m_Graph.CreateBuffer(in computebuffer);
                m_Graph.RecordBufferAccess(m_Pass, h.m_Index, AccessFlags.Write);
                return h;
            }

            public void SetGlobalTextureAfterPass(in TextureHandle input, int propertyId)
            {
                if (m_Pass != null && input.m_Index != 0)
                {
                    m_Pass.GlobalTexturesAfterPass.Add((input.m_Index, propertyId));
                    m_Graph.RegisterGlobalTexture(propertyId, input.m_Index);
                    // Ensure upstream producer of `input` stays alive and `input` is realized
                    m_Graph.RecordTextureAccess(m_Pass, input.m_Index, AccessFlags.Read);
                }
            }

            public void SetRenderAttachment(TextureHandle tex, int index, AccessFlags flags = AccessFlags.Write)
                => m_Graph?.RecordColorAttachment(m_Pass, tex.m_Index, index, flags, 0, -1);

            public void SetRenderAttachment(TextureHandle tex, int index, AccessFlags flags, int mipLevel, int depthSlice)
                => m_Graph?.RecordColorAttachment(m_Pass, tex.m_Index, index, flags, mipLevel, depthSlice);

            public void SetRenderAttachmentDepth(TextureHandle tex, AccessFlags flags = AccessFlags.Write)
                => m_Graph?.RecordDepthAttachment(m_Pass, tex.m_Index, flags, 0, -1);

            public void SetRenderAttachmentDepth(TextureHandle tex, AccessFlags flags, int mipLevel, int depthSlice)
                => m_Graph?.RecordDepthAttachment(m_Pass, tex.m_Index, flags, mipLevel, depthSlice);

            public void SetInputAttachment(TextureHandle tex, int index, AccessFlags flags = AccessFlags.Read)
            {
                UseTexture(in tex, flags);
                if (m_Pass != null && tex.m_Index != 0 && index >= 0 && index < k_MaxMRT)
                    m_Pass.InputAttachments.Add((tex.m_Index, index));
            }

            public void SetInputAttachment(TextureHandle tex, int index, AccessFlags flags, int mipLevel, int depthSlice)
            {
                UseTexture(in tex, flags);
                if (m_Pass != null && tex.m_Index != 0 && index >= 0 && index < k_MaxMRT)
                    m_Pass.InputAttachments.Add((tex.m_Index, index));
            }

            public TextureHandle SetRandomAccessAttachment(TextureHandle tex, int index, AccessFlags flags = AccessFlags.ReadWrite)
            {
                UseTexture(in tex, flags);
                return tex;
            }

            public BufferHandle UseBufferRandomAccess(BufferHandle tex, int index, AccessFlags flags = AccessFlags.Read)
                => UseBuffer(in tex, flags);

            public BufferHandle UseBufferRandomAccess(BufferHandle tex, int index, bool preserveCounterValue, AccessFlags flags = AccessFlags.Read)
                => UseBuffer(in tex, flags);

            public void SetRenderFunc<PassData>(BaseRenderFunc<PassData, RasterGraphContext> renderFunc) where PassData : class, new()
            {
                if (m_Pass?.Runner is TypedPassRunner<PassData, RasterGraphContext> r)
                    r.Func = renderFunc;
            }

            public void SetRenderFunc<PassData>(BaseRenderFunc<PassData, ComputeGraphContext> renderFunc) where PassData : class, new()
            {
                if (m_Pass?.Runner is TypedPassRunner<PassData, ComputeGraphContext> r)
                    r.Func = renderFunc;
            }

            public void SetRenderFunc<PassData>(BaseRenderFunc<PassData, UnsafeGraphContext> renderFunc) where PassData : class, new()
            {
                if (m_Pass?.Runner is TypedPassRunner<PassData, UnsafeGraphContext> r)
                    r.Func = renderFunc;
            }
        }

        private readonly List<PassRecord> m_PassPool = new List<PassRecord>(16);
        private int m_PassCount;

        private TextureResourceEntry[] m_Textures = new TextureResourceEntry[32];
        private int m_TextureCount;

        // Persistent shared textures survive across multiple recordings until ReleaseSharedTexture / Cleanup
        private readonly List<TextureResourceEntry> m_SharedTextures = new List<TextureResourceEntry>(8);

        private BufferResourceEntry[] m_Buffers = new BufferResourceEntry[16];
        private int m_BufferCount;

        private RendererList[] m_RendererLists = new RendererList[64];
        private int m_RendererListCount;

        internal RendererListHandle AllocRendererList(RendererList rl)
        {
            int idx = ++m_RendererListCount;
            if (idx >= m_RendererLists.Length)
                Array.Resize(ref m_RendererLists, m_RendererLists.Length * 2);
            m_RendererLists[idx] = rl;
            return new RendererListHandle { m_Index = idx, m_Graph = this };
        }

        internal RendererList GetRendererListInternal(int idx)
        {
            return (idx > 0 && idx <= m_RendererListCount) ? m_RendererLists[idx] : default;
        }

        internal BufferDesc GetBufferDescInternal(int idx)
        {
            return (idx > 0 && idx <= m_BufferCount) ? m_Buffers[idx].Desc : default;
        }

        internal RenderTargetInfo GetRenderTargetInfoInternal(int texIndex)
        {
            if (texIndex == 0)
                return default;
            TextureResourceEntry entry;
            if (IsSharedHandle(texIndex))
            {
                int slot = SharedSlotIndex(texIndex);
                if (slot < 0 || slot >= m_SharedTextures.Count) return default;
                entry = m_SharedTextures[slot];
            }
            else if (texIndex > 0 && texIndex <= m_TextureCount)
            {
                entry = m_Textures[texIndex];
            }
            else
            {
                return default;
            }

            if (entry.HasCustomInfo)
                return entry.CustomInfo;

            if (entry.ImportedRT != null && entry.ImportedRT.rt != null)
            {
                var rt = entry.ImportedRT.rt;
                return new RenderTargetInfo
                {
                    width = rt.width,
                    height = rt.height,
                    volumeDepth = Math.Max(1, rt.volumeDepth),
                    msaaSamples = Math.Max(1, rt.antiAliasing),
                    format = rt.graphicsFormat != GraphicsFormat.None ? rt.graphicsFormat : rt.depthStencilFormat,
                    bindMS = rt.bindTextureMS,
                };
            }

            var d = entry.Desc;
            return new RenderTargetInfo
            {
                width = Math.Max(1, d.width),
                height = Math.Max(1, d.height),
                volumeDepth = Math.Max(1, d.slices),
                msaaSamples = Math.Max(1, (int)d.msaaSamples),
                format = d.format != GraphicsFormat.None ? d.format : d.colorFormat,
                bindMS = d.bindTextureMS,
            };
        }

        private readonly Dictionary<TexturePoolKey, List<PooledRTEntry>> m_TexturePool = new Dictionary<TexturePoolKey, List<PooledRTEntry>>();
        private readonly Dictionary<BufferPoolKey, List<PooledBufferEntry>> m_BufferPool = new Dictionary<BufferPoolKey, List<PooledBufferEntry>>();
        private readonly Dictionary<int, int> m_GlobalTextureMap = new Dictionary<int, int>(16);
        private readonly List<int> m_LiveQueue = new List<int>(32);
        private readonly RenderTargetIdentifier[][] m_MrtArrays = BuildMrtArrays();
        private static readonly int[] s_FbInputIds = BuildFbInputIds("_UnityFBInput", "");
        private static readonly int[] s_FbInputTexelSizeIds = BuildFbInputIds("_UnityFBInput", "_TexelSize");

        private static int[] BuildFbInputIds(string prefix, string suffix)
        {
            var ids = new int[k_MaxMRT];
            for (int i = 0; i < k_MaxMRT; i++)
                ids[i] = Shader.PropertyToID(prefix + i + suffix);
            return ids;
        }

        private readonly UnifiedPassBuilder m_Builder = new UnifiedPassBuilder();
        internal readonly RasterCommandBuffer m_RasterCmd = new RasterCommandBuffer();
        internal readonly ComputeCommandBuffer m_ComputeCmd = new ComputeCommandBuffer();
        internal readonly UnsafeCommandBuffer m_UnsafeCmd = new UnsafeCommandBuffer();
        internal readonly ComputeGraphContext m_ComputeCtx = new ComputeGraphContext();
        internal readonly UnsafeGraphContext m_UnsafeCtx = new UnsafeGraphContext();
        internal readonly RenderGraphObjectPool m_RenderGraphPool = new RenderGraphObjectPool();

        internal RenderGraphParameters m_CurrentParams;
        private bool m_IsRecording;
        private bool m_UsedLegacyPass;
        private bool m_UsedNativePass;
        private int m_FrameCounter;

        private static RenderTargetIdentifier[][] BuildMrtArrays()
        {
            var arr = new RenderTargetIdentifier[k_MaxMRT + 1][];
            for (int i = 1; i <= k_MaxMRT; i++)
                arr[i] = new RenderTargetIdentifier[i];
            return arr;
        }

        public string name { get; private set; }
        public bool nativeRenderPassesEnabled { get; set; }

        public RenderGraph(string name = "RenderGraph")
        {
            this.name = name ?? "RenderGraph";
        }

        public void BeginRecording(in RenderGraphParameters parameters)
        {
            if (m_IsRecording)
                throw new InvalidOperationException("RenderGraph.BeginRecording called while already recording.");
            m_CurrentParams = parameters;
            m_IsRecording = true;
            m_PassCount = 0;
            m_TextureCount = 0;
            m_BufferCount = 0;
            m_RendererListCount = 0;
            m_UsedLegacyPass = false;
            m_UsedNativePass = false;
            m_GlobalTextureMap.Clear();
            for (int i = 0; i < m_SharedTextures.Count; i++)
            {
                var st = m_SharedTextures[i];
                st.LastWriterPass = -1;
                m_SharedTextures[i] = st;
            }
            m_DefaultResources.InitializeForExecution(this);
        }

        private static bool IsSharedHandle(int texIndex) => (texIndex & k_SharedTextureBit) != 0;
        private static int SharedSlotIndex(int texIndex) => (texIndex & ~k_SharedTextureBit) - 1;

        private int AllocTextureEntry(in TextureResourceEntry entry)
        {
            int idx = ++m_TextureCount; // 1-based
            if (idx >= m_Textures.Length)
                Array.Resize(ref m_Textures, m_Textures.Length * 2);
            var existingWrapper = m_Textures[idx].TransientRTHandle;
            m_Textures[idx] = entry;
            m_Textures[idx].TransientRTHandle = existingWrapper;
            return idx;
        }

        private int AllocBufferEntry(in BufferResourceEntry entry)
        {
            int idx = ++m_BufferCount; // 1-based
            if (idx >= m_Buffers.Length)
                Array.Resize(ref m_Buffers, m_Buffers.Length * 2);
            m_Buffers[idx] = entry;
            return idx;
        }

        internal void RegisterGlobalTexture(int propertyId, int texIndex)
        {
            if (texIndex != 0)
                m_GlobalTextureMap[propertyId] = texIndex;
        }

        internal void RecordUseGlobalTexture(PassRecord pass, int propertyId, AccessFlags flags)
        {
            if (pass == null) return;
            if (m_GlobalTextureMap.TryGetValue(propertyId, out int texIndex) && texIndex != 0)
                RecordTextureAccess(pass, texIndex, flags);
        }

        internal void RecordUseAllGlobalTextures(PassRecord pass)
        {
            if (pass == null || m_GlobalTextureMap.Count == 0) return;
            foreach (var kv in m_GlobalTextureMap)
            {
                if (kv.Value != 0)
                    RecordTextureAccess(pass, kv.Value, AccessFlags.Read);
            }
        }

        internal void RecordTextureAccess(PassRecord pass, int texIndex, AccessFlags flags)
        {
            if (pass == null || texIndex == 0) return;
            bool reads = (flags & AccessFlags.Read) != 0;
            bool writes = (flags & AccessFlags.Write) != 0;
            bool preservesPrevious = writes && (flags & AccessFlags.Discard) == 0;
            if (reads || preservesPrevious)
            {
                if (reads)
                    pass.ReadTextures.Add(texIndex);
                int prevWriter = GetLastTextureWriter(texIndex);
                if (prevWriter >= 0 && prevWriter != pass.Index)
                    pass.ReadTextureProducers.Add(prevWriter);
            }
            if (writes)
            {
                pass.WriteTextures.Add(texIndex);
                MarkTextureWriter(texIndex, pass.Index);
            }
        }

        internal void RecordColorAttachment(PassRecord pass, int texIndex, int slot, AccessFlags flags, int mipLevel, int depthSlice)
        {
            if (pass == null || texIndex == 0) return;
            if ((uint)slot < k_MaxMRT)
            {
                pass.ColorAttachments[slot] = texIndex;
                if (slot + 1 > pass.ColorAttachmentCount)
                    pass.ColorAttachmentCount = slot + 1;
                if (slot == 0)
                {
                    pass.ColorMipLevel = mipLevel;
                    pass.ColorDepthSlice = depthSlice;
                }
            }
            RecordTextureAccess(pass, texIndex, flags);
        }

        internal void RecordDepthAttachment(PassRecord pass, int texIndex, AccessFlags flags, int mipLevel, int depthSlice)
        {
            if (pass == null || texIndex == 0) return;
            pass.DepthAttachment = texIndex;
            RecordTextureAccess(pass, texIndex, flags);
        }

        internal void RecordBufferAccess(PassRecord pass, int bufIndex, AccessFlags flags)
        {
            if (pass == null || bufIndex <= 0) return;
            bool reads = (flags & AccessFlags.Read) != 0;
            bool writes = (flags & AccessFlags.Write) != 0;
            bool preservesPrevious = writes && (flags & AccessFlags.Discard) == 0;
            if (reads || preservesPrevious)
            {
                if (reads)
                    pass.ReadBuffers.Add(bufIndex);
                int prevWriter = GetLastBufferWriter(bufIndex);
                if (prevWriter >= 0 && prevWriter != pass.Index)
                    pass.ReadBufferProducers.Add(prevWriter);
            }
            if (writes)
            {
                pass.WriteBuffers.Add(bufIndex);
                MarkBufferWriter(bufIndex, pass.Index);
            }
        }

        internal int GetLastTextureWriter(int texIndex)
        {
            if (IsSharedHandle(texIndex))
            {
                int si = SharedSlotIndex(texIndex);
                return (uint)si < (uint)m_SharedTextures.Count ? m_SharedTextures[si].LastWriterPass : -1;
            }
            return (texIndex > 0 && texIndex <= m_TextureCount) ? m_Textures[texIndex].LastWriterPass : -1;
        }

        internal int GetLastBufferWriter(int bufIndex) =>
            (bufIndex > 0 && bufIndex <= m_BufferCount) ? m_Buffers[bufIndex].LastWriterPass : -1;

        internal void MarkTextureWriter(int texIndex, int passIndex)
        {
            if (IsSharedHandle(texIndex))
            {
                int si = SharedSlotIndex(texIndex);
                if ((uint)si < (uint)m_SharedTextures.Count)
                {
                    var st = m_SharedTextures[si];
                    st.LastWriterPass = passIndex;
                    m_SharedTextures[si] = st;
                }
                return;
            }
            if (texIndex > 0 && texIndex <= m_TextureCount)
                m_Textures[texIndex].LastWriterPass = passIndex;
        }

        internal void MarkBufferWriter(int bufIndex, int passIndex)
        {
            if (bufIndex > 0 && bufIndex <= m_BufferCount)
                m_Buffers[bufIndex].LastWriterPass = passIndex;
        }

        internal TextureDesc GetTextureDescInternal(int texIndex)
        {
            if (IsSharedHandle(texIndex))
            {
                int si = SharedSlotIndex(texIndex);
                return (uint)si < (uint)m_SharedTextures.Count ? m_SharedTextures[si].Desc : default;
            }
            return (texIndex > 0 && texIndex <= m_TextureCount) ? m_Textures[texIndex].Desc : default;
        }

        private bool IsTextureRootOutput(int texIndex)
        {
            if (IsSharedHandle(texIndex))
                return true;
            return texIndex > 0 && texIndex <= m_TextureCount && (m_Textures[texIndex].Imported || m_Textures[texIndex].Shared);
        }

        internal RenderTargetIdentifier ResolveTextureIdentifier(int texIndex)
        {
            if (IsSharedHandle(texIndex))
            {
                int si = SharedSlotIndex(texIndex);
                if ((uint)si >= (uint)m_SharedTextures.Count) return default;
                var st = m_SharedTextures[si];
                return st.PooledRT != null ? new RenderTargetIdentifier(st.PooledRT) : default;
            }
            if (texIndex <= 0 || texIndex > m_TextureCount) return default;
            ref var entry = ref m_Textures[texIndex];
            if (entry.IsBackbuffer) return entry.BackbufferId;
            if (entry.Imported && entry.ImportedRT != null) return entry.ImportedRT.nameID;
            if (entry.PooledRT != null) return new RenderTargetIdentifier(entry.PooledRT);
            return default;
        }

        internal Texture ResolveTextureObject(int texIndex)
        {
            if (IsSharedHandle(texIndex))
            {
                int si = SharedSlotIndex(texIndex);
                return (uint)si < (uint)m_SharedTextures.Count ? m_SharedTextures[si].PooledRT : null;
            }
            if (texIndex <= 0 || texIndex > m_TextureCount) return null;
            ref var entry = ref m_Textures[texIndex];
            if (entry.Imported && entry.ImportedRT != null) return (Texture)entry.ImportedRT;
            return entry.PooledRT;
        }

        internal RenderTexture ResolveRenderTexture(int texIndex)
        {
            if (IsSharedHandle(texIndex))
            {
                int si = SharedSlotIndex(texIndex);
                return (uint)si < (uint)m_SharedTextures.Count ? m_SharedTextures[si].PooledRT : null;
            }
            if (texIndex <= 0 || texIndex > m_TextureCount) return null;
            ref var entry = ref m_Textures[texIndex];
            if (entry.Imported && entry.ImportedRT != null) return entry.ImportedRT.rt;
            return entry.PooledRT;
        }

        internal RTHandle ResolveRTHandle(int texIndex)
        {
            if (IsSharedHandle(texIndex))
            {
                int si = SharedSlotIndex(texIndex);
                if ((uint)si >= (uint)m_SharedTextures.Count) return null;
                var st = m_SharedTextures[si];
                if (st.PooledRT != null)
                {
                    if (st.TransientRTHandle == null)
                    {
                        st.TransientRTHandle = new RTHandle(null);
                        m_SharedTextures[si] = st;
                    }
                    st.TransientRTHandle.SetRenderTexture(st.PooledRT, transferOwnership: false);
                    st.TransientRTHandle.m_ReferenceSize = new Vector2Int(st.PooledRT.width, st.PooledRT.height);
                    return st.TransientRTHandle;
                }
                return null;
            }
            if (texIndex <= 0 || texIndex > m_TextureCount) return null;
            ref var entry = ref m_Textures[texIndex];
            if (entry.Imported) return entry.ImportedRT;
            if (entry.PooledRT != null)
            {
                if (entry.TransientRTHandle == null)
                    entry.TransientRTHandle = new RTHandle(null);
                entry.TransientRTHandle.SetRenderTexture(entry.PooledRT, transferOwnership: false);
                entry.TransientRTHandle.m_ReferenceSize = new Vector2Int(entry.PooledRT.width, entry.PooledRT.height);
                return entry.TransientRTHandle;
            }
            return null;
        }

        internal GraphicsBuffer ResolveGraphicsBuffer(int bufIndex)
        {
            if (bufIndex <= 0 || bufIndex > m_BufferCount) return null;
            return m_Buffers[bufIndex].Buffer;
        }

        public TextureHandle CreateTexture(in TextureDesc desc)
        {
            int idx = AllocTextureEntry(new TextureResourceEntry
            {
                Desc = desc,
                Imported = false,
                LastWriterPass = -1,
            });
            return new TextureHandle(idx, this);
        }

        public TextureHandle CreateTexture(TextureHandle texture)
        {
            var desc = GetTextureDescInternal(texture.m_Index);
            return CreateTexture(in desc);
        }

        public TextureHandle CreateTexture(TextureHandle texture, string name, bool clear = false)
        {
            var desc = GetTextureDescInternal(texture.m_Index);
            desc.name = name;
            desc.clearBuffer = clear;
            return CreateTexture(in desc);
        }

        public void CreateTextureIfInvalid(in TextureDesc desc, ref TextureHandle texture)
        {
            if (!texture.IsValid())
                texture = CreateTexture(in desc);
        }

        public TextureHandle CreateSharedTexture(in TextureDesc desc, bool explicitRelease = false)
        {
            var entry = new TextureResourceEntry
            {
                Desc = desc,
                Imported = false,
                Shared = true,
                LastWriterPass = -1,
            };
            AcquirePooledTexture(ref entry);
            m_SharedTextures.Add(entry);
            int handleIndex = k_SharedTextureBit | m_SharedTextures.Count;
            return new TextureHandle(handleIndex, this);
        }

        public void ReleaseSharedTexture(TextureHandle texture)
        {
            if (!IsSharedHandle(texture.m_Index)) return;
            int si = SharedSlotIndex(texture.m_Index);
            if ((uint)si >= (uint)m_SharedTextures.Count) return;
            var entry = m_SharedTextures[si];
            if (entry.PooledRT != null)
            {
                ReturnTextureToPool(entry.PoolKey, entry.PooledRT);
                entry.PooledRT = null;
                m_SharedTextures[si] = entry;
            }
        }

        public TextureHandle ImportTexture(RTHandle rt)
        {
            var desc = rt != null && rt.rt != null ? new TextureDesc(rt.rt) : default;
            int idx = AllocTextureEntry(new TextureResourceEntry
            {
                Desc = desc,
                Imported = true,
                ImportedRT = rt,
                LastWriterPass = -1,
            });
            return new TextureHandle(idx, this);
        }

        public TextureHandle ImportTexture(RTHandle rt, bool isBuiltin) => ImportTexture(rt);
        public TextureHandle ImportTexture(RTHandle rt, ImportResourceParams importParams)
        {
            var desc = rt != null && rt.rt != null ? new TextureDesc(rt.rt) : default;
            int idx = AllocTextureEntry(new TextureResourceEntry
            {
                Desc = desc,
                Imported = true,
                ImportedRT = rt,
                ClearOnFirstUse = importParams.clearOnFirstUse,
                ClearColor = importParams.clearColor,
                LastWriterPass = -1,
            });
            return new TextureHandle(idx, this);
        }
        public TextureHandle ImportTexture(RTHandle rt, RenderTargetInfo info, ImportResourceParams importParams = default)
        {
            var desc = rt != null && rt.rt != null ? new TextureDesc(rt.rt) : new TextureDesc(info.width, info.height) { format = info.format, slices = info.volumeDepth, msaaSamples = (MSAASamples)Math.Max(1, info.msaaSamples) };
            int idx = AllocTextureEntry(new TextureResourceEntry
            {
                Desc = desc,
                Imported = true,
                ImportedRT = rt,
                HasCustomInfo = info.width > 0 && info.height > 0,
                CustomInfo = info,
                ClearOnFirstUse = importParams.clearOnFirstUse,
                ClearColor = importParams.clearColor,
                LastWriterPass = -1,
            });
            return new TextureHandle(idx, this);
        }

        public TextureHandle ImportBackbuffer(RenderTargetIdentifier rt)
        {
            int idx = AllocTextureEntry(new TextureResourceEntry
            {
                Imported = true,
                IsBackbuffer = true,
                BackbufferId = rt,
                LastWriterPass = -1,
            });
            return new TextureHandle(idx, this);
        }

        public TextureHandle ImportBackbuffer(RenderTargetIdentifier rt, RenderTargetInfo info, ImportResourceParams importParams = default)
        {
            int idx = AllocTextureEntry(new TextureResourceEntry
            {
                Desc = new TextureDesc(info.width, info.height) { format = info.format, slices = Math.Max(1, info.volumeDepth), msaaSamples = (MSAASamples)Math.Max(1, info.msaaSamples) },
                Imported = true,
                IsBackbuffer = true,
                BackbufferId = rt,
                HasCustomInfo = info.width > 0 && info.height > 0,
                CustomInfo = info,
                ClearOnFirstUse = importParams.clearOnFirstUse,
                ClearColor = importParams.clearColor,
                LastWriterPass = -1,
            });
            return new TextureHandle(idx, this);
        }

        public BufferHandle CreateBuffer(in BufferDesc desc)
        {
            int idx = AllocBufferEntry(new BufferResourceEntry
            {
                Desc = desc,
                Imported = false,
                LastWriterPass = -1,
            });
            return new BufferHandle(idx, this);
        }

        public BufferHandle CreateBuffer(in BufferHandle graphicsBuffer)
        {
            var desc = (graphicsBuffer.m_Index > 0 && graphicsBuffer.m_Index <= m_BufferCount)
                ? m_Buffers[graphicsBuffer.m_Index].Desc
                : default;
            return CreateBuffer(in desc);
        }

        public BufferHandle ImportBuffer(GraphicsBuffer graphicsBuffer, bool forceRelease = false)
        {
            int idx = AllocBufferEntry(new BufferResourceEntry
            {
                Imported = true,
                Buffer = graphicsBuffer,
                LastWriterPass = -1,
            });
            return new BufferHandle(idx, this);
        }

        private PassRecord RentPass(string passName, PassKind kind)
        {
            int idx = m_PassCount++;
            PassRecord rec;
            if (idx < m_PassPool.Count)
                rec = m_PassPool[idx];
            else
            {
                rec = new PassRecord();
                m_PassPool.Add(rec);
            }
            rec.Reset(idx, passName, kind);
            return rec;
        }

        public IRasterRenderGraphBuilder AddRasterRenderPass<PassData>(string passName, out PassData passData, string file = "", int line = 0) where PassData : class, new()
            => AddRasterRenderPass(passName, out passData, null, file, line);

        public IRasterRenderGraphBuilder AddRasterRenderPass<PassData>(string passName, out PassData passData, ProfilingSampler sampler, string file = "", int line = 0) where PassData : class, new()
        {
            if (m_UsedLegacyPass)
                throw new InvalidOperationException("Cannot mix legacy AddRenderPass with AddRasterRenderPass in the same RenderGraph execution.");
            m_UsedNativePass = true;
            var rec = RentPass(passName, PassKind.Raster);
            rec.Runner = TypedPassRunner<PassData, RasterGraphContext>.Rent(this, out passData);
            m_Builder.Init(this, rec);
            return m_Builder;
        }

        public IComputeRenderGraphBuilder AddComputePass<PassData>(string passName, out PassData passData, string file = "", int line = 0) where PassData : class, new()
            => AddComputePass(passName, out passData, null, file, line);

        public IComputeRenderGraphBuilder AddComputePass<PassData>(string passName, out PassData passData, ProfilingSampler sampler, string file = "", int line = 0) where PassData : class, new()
        {
            if (m_UsedLegacyPass)
                throw new InvalidOperationException("Cannot mix legacy AddRenderPass with AddComputePass in the same RenderGraph execution.");
            m_UsedNativePass = true;
            var rec = RentPass(passName, PassKind.Compute);
            rec.Runner = TypedPassRunner<PassData, ComputeGraphContext>.Rent(this, out passData);
            m_Builder.Init(this, rec);
            return m_Builder;
        }

        public IUnsafeRenderGraphBuilder AddUnsafePass<PassData>(string passName, out PassData passData, string file = "", int line = 0) where PassData : class, new()
            => AddUnsafePass(passName, out passData, null, file, line);

        public IUnsafeRenderGraphBuilder AddUnsafePass<PassData>(string passName, out PassData passData, ProfilingSampler sampler, string file = "", int line = 0) where PassData : class, new()
        {
            if (m_UsedLegacyPass)
                throw new InvalidOperationException("Cannot mix legacy AddRenderPass with AddUnsafePass in the same RenderGraph execution.");
            m_UsedNativePass = true;
            var rec = RentPass(passName, PassKind.Unsafe);
            rec.Runner = TypedPassRunner<PassData, UnsafeGraphContext>.Rent(this, out passData);
            m_Builder.Init(this, rec);
            return m_Builder;
        }

        public RenderGraphBuilder AddRenderPass<PassData>(string passName, out PassData passData, string file = "", int line = 0) where PassData : class, new()
            => AddRenderPass(passName, out passData, null, file, line);

        public RenderGraphBuilder AddRenderPass<PassData>(string passName, out PassData passData, ProfilingSampler sampler, string file = "", int line = 0) where PassData : class, new()
        {
            if (m_UsedNativePass)
                throw new InvalidOperationException("Cannot mix legacy AddRenderPass with Native Render Pass API in the same RenderGraph execution.");
            m_UsedLegacyPass = true;
            var rec = RentPass(passName, PassKind.Legacy);
            rec.Runner = TypedPassRunner<PassData, RenderGraphContext>.Rent(this, out passData);
            return new RenderGraphBuilder(this, rec);
        }

        private RenderTexture AcquirePooledTexture(ref TextureResourceEntry entry)
        {
            if (entry.PooledRT != null)
                return entry.PooledRT;
            var dims = entry.Desc.CalculateFinalDimensions();
            var fmt = entry.Desc.format == GraphicsFormat.None ? GraphicsFormat.R8G8B8A8_UNorm : entry.Desc.format;
            var key = new TexturePoolKey
            {
                Width = Mathf.Max(dims.x, 1),
                Height = Mathf.Max(dims.y, 1),
                Slices = Mathf.Max(entry.Desc.slices, 1),
                Format = fmt,
                Dimension = entry.Desc.dimension == TextureDimension.Unknown ? TextureDimension.Tex2D : entry.Desc.dimension,
                Msaa = entry.Desc.msaaSamples == 0 ? MSAASamples.None : entry.Desc.msaaSamples,
                RandomWrite = entry.Desc.enableRandomWrite,
                UseMipMap = entry.Desc.useMipMap,
                AutoGenerateMips = entry.Desc.autoGenerateMips,
                BindTextureMS = entry.Desc.bindTextureMS,
                IsShadowMap = entry.Desc.isShadowMap,
            };
            entry.PoolKey = key;

            if (m_TexturePool.TryGetValue(key, out var list) && list.Count > 0)
            {
                int last = list.Count - 1;
                var rtReuse = list[last].RT;
                list.RemoveAt(last);
                // Reset mutable sampler state on reused pooled RTs
                rtReuse.filterMode = entry.Desc.filterMode;
                rtReuse.wrapMode = entry.Desc.wrapMode;
                rtReuse.anisoLevel = entry.Desc.anisoLevel;
                rtReuse.mipMapBias = entry.Desc.mipMapBias;
                entry.PooledRT = rtReuse;
                return rtReuse;
            }

            bool isDepth = GraphicsFormatUtility.IsDepthStencilFormat(key.Format);
            var rtd = new RenderTextureDescriptor(key.Width, key.Height)
            {
                msaaSamples = (int)key.Msaa,
                volumeDepth = key.Slices,
                dimension = key.Dimension,
                enableRandomWrite = key.RandomWrite,
                useMipMap = key.UseMipMap,
                autoGenerateMips = key.AutoGenerateMips,
                bindMS = key.BindTextureMS,
                shadowSamplingMode = key.IsShadowMap ? ShadowSamplingMode.CompareDepths : ShadowSamplingMode.None,
            };
            if (isDepth)
            {
                rtd.graphicsFormat = GraphicsFormat.None;
                rtd.depthStencilFormat = key.Format;
            }
            else
            {
                rtd.graphicsFormat = key.Format;
                rtd.depthBufferBits = 0;
            }
            var rt = new RenderTexture(rtd)
            {
                name = string.IsNullOrEmpty(entry.Desc.name) ? "RG_Transient" : entry.Desc.name,
                filterMode = entry.Desc.filterMode,
                wrapMode = entry.Desc.wrapMode,
                anisoLevel = entry.Desc.anisoLevel,
                mipMapBias = entry.Desc.mipMapBias,
                hideFlags = HideFlags.HideAndDontSave,
            };
            rt.Create();
            entry.PooledRT = rt;
            return rt;
        }

        private void ReturnTextureToPool(TexturePoolKey key, RenderTexture rt)
        {
            if (rt == null) return;
            if (!m_TexturePool.TryGetValue(key, out var list))
            {
                list = new List<PooledRTEntry>(4);
                m_TexturePool[key] = list;
            }
            list.Add(new PooledRTEntry { RT = rt, LastUsedFrame = m_FrameCounter });
        }

        private GraphicsBuffer AcquirePooledBuffer(ref BufferResourceEntry entry)
        {
            if (entry.Buffer != null)
                return entry.Buffer;
            int count = Mathf.Max(entry.Desc.count, 1);
            int stride = Mathf.Max(entry.Desc.stride, 4);
            var target = entry.Desc.target == 0 ? GraphicsBuffer.Target.Structured : entry.Desc.target;
            var key = new BufferPoolKey { Count = count, Stride = stride, Target = target, Usage = entry.Desc.usageFlags };
            entry.PoolKey = key;

            if (m_BufferPool.TryGetValue(key, out var list) && list.Count > 0)
            {
                int last = list.Count - 1;
                var bufReuse = list[last].Buffer;
                list.RemoveAt(last);
                entry.Buffer = bufReuse;
                return bufReuse;
            }

            var buf = new GraphicsBuffer(target, entry.Desc.usageFlags, count, stride)
            {
                name = string.IsNullOrEmpty(entry.Desc.name) ? "RG_TransientBuffer" : entry.Desc.name,
            };
            entry.Buffer = buf;
            return buf;
        }

        private void ReturnBufferToPool(BufferPoolKey key, GraphicsBuffer buf)
        {
            if (buf == null) return;
            if (!m_BufferPool.TryGetValue(key, out var list))
            {
                list = new List<PooledBufferEntry>(4);
                m_BufferPool[key] = list;
            }
            list.Add(new PooledBufferEntry { Buffer = buf, LastUsedFrame = m_FrameCounter });
        }

        private void EnsureTextureRealized(int texIndex)
        {
            if (IsSharedHandle(texIndex))
            {
                int si = SharedSlotIndex(texIndex);
                if ((uint)si < (uint)m_SharedTextures.Count && m_SharedTextures[si].PooledRT == null)
                {
                    var st = m_SharedTextures[si];
                    AcquirePooledTexture(ref st);
                    m_SharedTextures[si] = st;
                }
                return;
            }
            if (texIndex <= 0 || texIndex > m_TextureCount) return;
            ref var entry = ref m_Textures[texIndex];
            if (!entry.Imported && entry.PooledRT == null)
                AcquirePooledTexture(ref entry);
        }

        private void EnsureBufferRealized(int bufIndex)
        {
            if (bufIndex <= 0 || bufIndex > m_BufferCount) return;
            ref var entry = ref m_Buffers[bufIndex];
            if (!entry.Imported && entry.Buffer == null)
                AcquirePooledBuffer(ref entry);
        }

        public void EndRecordingAndExecute()
        {
            if (!m_IsRecording)
                throw new InvalidOperationException("RenderGraph.EndRecordingAndExecute called without BeginRecording.");

            try
            {
                // 1. Strict O(V + E) backward reachability dead-pass culling (0 B alloc)
                m_LiveQueue.Clear();
                for (int i = 0; i < m_PassCount; i++)
                {
                    var p = m_PassPool[i];
                    bool isRoot = !p.AllowPassCulling || p.AllowGlobalState || p.GlobalTexturesAfterPass.Count > 0;
                    if (!isRoot)
                    {
                        for (int w = 0; w < p.WriteTextures.Count; w++)
                        {
                            if (IsTextureRootOutput(p.WriteTextures[w]))
                            {
                                isRoot = true;
                                break;
                            }
                        }
                    }
                    if (!isRoot)
                    {
                        for (int w = 0; w < p.WriteBuffers.Count; w++)
                        {
                            int bi = p.WriteBuffers[w];
                            if (bi > 0 && bi <= m_BufferCount && m_Buffers[bi].Imported)
                            {
                                isRoot = true;
                                break;
                            }
                        }
                    }
                    if (isRoot)
                    {
                        p.Culled = false;
                        m_LiveQueue.Add(i);
                    }
                }

                int head = 0;
                while (head < m_LiveQueue.Count)
                {
                    int pi = m_LiveQueue[head++];
                    var p = m_PassPool[pi];
                    for (int r = 0; r < p.ReadTextureProducers.Count; r++)
                    {
                        int writer = p.ReadTextureProducers[r];
                        if (writer >= 0 && writer < pi && m_PassPool[writer].Culled)
                        {
                            m_PassPool[writer].Culled = false;
                            m_LiveQueue.Add(writer);
                        }
                    }
                    for (int r = 0; r < p.ReadBufferProducers.Count; r++)
                    {
                        int writer = p.ReadBufferProducers[r];
                        if (writer >= 0 && writer < pi && m_PassPool[writer].Culled)
                        {
                            m_PassPool[writer].Culled = false;
                            m_LiveQueue.Add(writer);
                        }
                    }
                }

                // 2. Realize transient resources ONLY for live passes & execute in order
                var cmd = m_CurrentParams.commandBuffer;
                for (int i = 0; i < m_PassCount; i++)
                {
                    var p = m_PassPool[i];
                    if (p.Culled)
                        continue;
                    for (int r = 0; r < p.ReadTextures.Count; r++)
                        EnsureTextureRealized(p.ReadTextures[r]);
                    for (int w = 0; w < p.WriteTextures.Count; w++)
                        EnsureTextureRealized(p.WriteTextures[w]);
                    for (int r = 0; r < p.ReadBuffers.Count; r++)
                        EnsureBufferRealized(p.ReadBuffers[r]);
                    for (int w = 0; w < p.WriteBuffers.Count; w++)
                        EnsureBufferRealized(p.WriteBuffers[w]);

                    if ((p.Kind == PassKind.Raster || p.Kind == PassKind.Legacy) && cmd != null)
                    {
                        bool hasDepth = p.DepthAttachment != 0;
                        bool clearDepth = false;
                        if (hasDepth && !IsSharedHandle(p.DepthAttachment))
                        {
                            int d0 = p.DepthAttachment;
                            if (d0 > 0 && d0 <= m_TextureCount)
                            {
                                ref var depthEntry = ref m_Textures[d0];
                                if (!depthEntry.Cleared && ((depthEntry.Imported && depthEntry.ClearOnFirstUse) || (!depthEntry.Imported && depthEntry.Desc.clearBuffer)))
                                {
                                    clearDepth = true;
                                    depthEntry.Cleared = true;
                                }
                            }
                        }

                        if (p.ColorAttachmentCount > 1)
                        {
                            int n = p.ColorAttachmentCount;
                            var mrt = m_MrtArrays[n];
                            for (int c = 0; c < n; c++)
                            {
                                int ci = p.ColorAttachments[c];
                                mrt[c] = ResolveTextureIdentifier(ci);
                                if (ci > 0 && ci <= m_TextureCount && !IsSharedHandle(ci))
                                {
                                    ref var colEntry = ref m_Textures[ci];
                                    if (!colEntry.Cleared && ((colEntry.Imported && colEntry.ClearOnFirstUse) || (!colEntry.Imported && colEntry.Desc.clearBuffer)))
                                    {
                                        Color colVal = colEntry.Imported ? colEntry.ClearColor : colEntry.Desc.clearColor;
                                        colEntry.Cleared = true;
                                        if (p.ColorMipLevel != 0 || p.ColorDepthSlice >= 0)
                                            cmd.SetRenderTarget(mrt[c], p.ColorMipLevel, CubemapFace.Unknown, p.ColorDepthSlice);
                                        else
                                            cmd.SetRenderTarget(mrt[c]);
                                        cmd.ClearRenderTarget(false, true, colVal);
                                    }
                                }
                            }
                            var depthId = hasDepth ? ResolveTextureIdentifier(p.DepthAttachment) : mrt[0];
                            if (p.ColorMipLevel != 0 || p.ColorDepthSlice >= 0)
                                cmd.SetRenderTarget(mrt, depthId, p.ColorMipLevel, CubemapFace.Unknown, p.ColorDepthSlice);
                            else
                                cmd.SetRenderTarget(mrt, depthId);
                            if (clearDepth)
                                cmd.ClearRenderTarget(true, false, Color.clear);
                        }
                        else if (p.ColorAttachmentCount == 1)
                        {
                            int c0 = p.ColorAttachments[0];
                            var colId = ResolveTextureIdentifier(c0);
                            if (hasDepth)
                            {
                                var depthId = ResolveTextureIdentifier(p.DepthAttachment);
                                if (p.ColorMipLevel != 0 || p.ColorDepthSlice >= 0)
                                    cmd.SetRenderTarget(colId, depthId, p.ColorMipLevel, CubemapFace.Unknown, p.ColorDepthSlice);
                                else
                                    cmd.SetRenderTarget(colId, depthId);
                            }
                            else
                            {
                                if (p.ColorMipLevel != 0 || p.ColorDepthSlice >= 0)
                                    cmd.SetRenderTarget(colId, p.ColorMipLevel, CubemapFace.Unknown, p.ColorDepthSlice);
                                else
                                    cmd.SetRenderTarget(colId);
                            }

                            bool clearColor = false;
                            Color clearColorVal = Color.clear;
                            if (c0 > 0 && c0 <= m_TextureCount && !IsSharedHandle(c0))
                            {
                                ref var colEntry = ref m_Textures[c0];
                                if (!colEntry.Cleared && ((colEntry.Imported && colEntry.ClearOnFirstUse) || (!colEntry.Imported && colEntry.Desc.clearBuffer)))
                                {
                                    clearColor = true;
                                    clearColorVal = colEntry.Imported ? colEntry.ClearColor : colEntry.Desc.clearColor;
                                    colEntry.Cleared = true;
                                }
                            }
                            if (clearColor || clearDepth)
                                cmd.ClearRenderTarget(clearDepth, clearColor, clearColorVal);
                        }
                        else if (hasDepth)
                        {
                            cmd.SetRenderTarget(ResolveTextureIdentifier(p.DepthAttachment));
                            if (clearDepth)
                                cmd.ClearRenderTarget(true, false, Color.clear);
                        }

                        if (p.InputAttachments.Count > 0)
                        {
                            for (int ia = 0; ia < p.InputAttachments.Count; ia++)
                            {
                                var pair = p.InputAttachments[ia];
                                EnsureTextureRealized(pair.texIndex);
                                cmd.SetGlobalTexture(s_FbInputIds[pair.slotIndex], ResolveTextureIdentifier(pair.texIndex));
                                var info = GetRenderTargetInfoInternal(pair.texIndex);
                                float w = Math.Max(1, info.width);
                                float h = Math.Max(1, info.height);
                                cmd.SetGlobalVector(s_FbInputTexelSizeIds[pair.slotIndex], new Vector4(1f / w, 1f / h, w, h));
                            }
                        }
                    }

                    p.Runner?.Execute(this, cmd);

                    if (cmd != null && p.GlobalTexturesAfterPass.Count > 0)
                    {
                        for (int g = 0; g < p.GlobalTexturesAfterPass.Count; g++)
                        {
                            var pair = p.GlobalTexturesAfterPass[g];
                            EnsureTextureRealized(pair.texIndex);
                            cmd.SetGlobalTexture(pair.propId, ResolveTextureIdentifier(pair.texIndex));
                        }
                    }
                }

                // After graph submission a published texture must not be
                // sampled by the next camera or frame. Append the reset to
                // the same command stream, after all in-graph consumers and
                // before a pooled allocation can be reused. A property may
                // have been rebound several times during recording.
                if (cmd != null && m_GlobalTextureMap.Count != 0)
                {
                    var black = Texture2D.blackTexture;
                    foreach (var binding in m_GlobalTextureMap)
                        cmd.SetGlobalTexture(binding.Key, black);
                }
            }
            finally
            {
                for (int i = 1; i <= m_TextureCount; i++)
                {
                    ref var entry = ref m_Textures[i];
                    if (!entry.Imported && entry.PooledRT != null)
                    {
                        ReturnTextureToPool(entry.PoolKey, entry.PooledRT);
                        entry.PooledRT = null;
                    }
                    entry.ImportedRT = null;
                }

                for (int i = 1; i <= m_BufferCount; i++)
                {
                    ref var bentry = ref m_Buffers[i];
                    if (!bentry.Imported && bentry.Buffer != null)
                        ReturnBufferToPool(bentry.PoolKey, bentry.Buffer);
                    bentry.Buffer = null;
                }

                for (int i = 0; i < m_PassCount; i++)
                {
                    var p = m_PassPool[i];
                    p.Runner?.ReturnToPool(this);
                    p.Runner = null;
                }

                m_PassCount = 0;
                m_TextureCount = 0;
                m_BufferCount = 0;
                m_IsRecording = false;
            }
        }

        public void EndFrame()
        {
            m_RenderGraphPool.ReleaseAllTempAlloc();
            m_FrameCounter++;
            // Age and evict idle pooled RenderTextures & GraphicsBuffers to bound VRAM (0 B alloc)
            foreach (var kv in m_TexturePool)
            {
                var list = kv.Value;
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    if (m_FrameCounter - list[i].LastUsedFrame > k_MaxPooledIdleFrames)
                    {
                        var rt = list[i].RT;
                        list.RemoveAt(i);
                        if (rt != null)
                        {
                            rt.Release();
                            CoreUtils.Destroy(rt);
                        }
                    }
                }
            }

            foreach (var kv in m_BufferPool)
            {
                var list = kv.Value;
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    if (m_FrameCounter - list[i].LastUsedFrame > k_MaxPooledIdleFrames)
                    {
                        var buf = list[i].Buffer;
                        list.RemoveAt(i);
                        CoreUtils.SafeRelease(buf);
                    }
                }
            }
        }

        public void Cleanup()
        {
            foreach (var kv in m_TexturePool)
            {
                var list = kv.Value;
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    var rt = list[i].RT;
                    if (rt != null)
                    {
                        rt.Release();
                        CoreUtils.Destroy(rt);
                    }
                }
                list.Clear();
            }
            m_TexturePool.Clear();

            for (int i = 0; i < m_SharedTextures.Count; i++)
            {
                var rt = m_SharedTextures[i].PooledRT;
                if (rt != null)
                {
                    rt.Release();
                    CoreUtils.Destroy(rt);
                }
            }
            m_SharedTextures.Clear();

            foreach (var kv in m_BufferPool)
            {
                var list = kv.Value;
                for (int i = list.Count - 1; i >= 0; i--)
                    CoreUtils.SafeRelease(list[i].Buffer);
                list.Clear();
            }
            m_BufferPool.Clear();

            m_PassPools.Clear();
            m_PassPool.Clear();
            Array.Clear(m_Textures, 0, m_Textures.Length);
            Array.Clear(m_Buffers, 0, m_Buffers.Length);
            m_TextureCount = 0;
            m_BufferCount = 0;
            m_RenderGraphPool.ReleaseAllTempAlloc();
            m_DefaultResources.Cleanup();
            m_PassCount = 0;
            m_TextureCount = 0;
            m_BufferCount = 0;
            m_RendererListCount = 0;
            m_IsRecording = false;
        }
    }
}

namespace UnityEngine.Rendering.RenderGraphModule.Util
{
    public static partial class RenderGraphUtils
    {
        private static readonly int s_BlitTextureId = Shader.PropertyToID("_BlitTexture");
        private static readonly int s_BlitScaleBiasId = Shader.PropertyToID("_BlitScaleBias");
        private static readonly int s_BlitMipLevelId = Shader.PropertyToID("_BlitMipLevel");
        private static readonly int s_BlitSliceId = Shader.PropertyToID("_BlitTexArraySlice");
        private static MaterialPropertyBlock s_DefaultBlitMpb;

        private sealed class BlitPassData
        {
            public TextureHandle Source;
            public TextureHandle Destination;
            public Vector4 ScaleBias;
            public Material Material;
            public int ShaderPass;
            public MaterialPropertyBlock PropertyBlock;
            public float SourceMip;
            public int SourceSlice;
            public int SourceTexturePropertyID;
            public int ScaleBiasPropertyID;
            public int SourceMipPropertyID;
            public int SourceSlicePropertyID;
            public bool Bilinear;
        }

        private static readonly BaseRenderFunc<BlitPassData, RasterGraphContext> s_BlitFunc =
            static (BlitPassData data, RasterGraphContext ctx) =>
            {
                if (data.Material != null)
                {
                    int texId = data.SourceTexturePropertyID != 0 ? data.SourceTexturePropertyID : s_BlitTextureId;
                    int sbId = data.ScaleBiasPropertyID != 0 ? data.ScaleBiasPropertyID : s_BlitScaleBiasId;
                    int mipId = data.SourceMipPropertyID != 0 ? data.SourceMipPropertyID : s_BlitMipLevelId;
                    int sliceId = data.SourceSlicePropertyID != 0 ? data.SourceSlicePropertyID : s_BlitSliceId;
                    bool customProps = texId != s_BlitTextureId || sbId != s_BlitScaleBiasId || mipId != s_BlitMipLevelId || sliceId != s_BlitSliceId;

                    if (data.PropertyBlock != null || customProps)
                    {
                        var mpb = data.PropertyBlock;
                        if (mpb == null)
                        {
                            if (s_DefaultBlitMpb == null)
                                s_DefaultBlitMpb = new MaterialPropertyBlock();
                            s_DefaultBlitMpb.Clear();
                            mpb = s_DefaultBlitMpb;
                        }
                        Texture srcTex = data.Source;
                        if (srcTex != null) mpb.SetTexture(texId, srcTex);
                        mpb.SetVector(sbId, data.ScaleBias);
                        mpb.SetFloat(mipId, data.SourceMip);
                        if (data.SourceSlice >= 0) mpb.SetInt(sliceId, data.SourceSlice);
                        ctx.cmd.DrawProcedural(Matrix4x4.identity, data.Material, data.ShaderPass, MeshTopology.Triangles, 3, 1, mpb);
                    }
                    else
                    {
                        if (data.SourceSlice >= 0)
                            Blitter.BlitTexture(ctx.cmd.m_WrappedCommandBuffer, (RTHandle)data.Source, data.ScaleBias, data.Material, data.ShaderPass, data.SourceMip, data.SourceSlice);
                        else
                            Blitter.BlitTexture(ctx.cmd, (RTHandle)data.Source, data.ScaleBias, data.Material, data.ShaderPass);
                    }
                }
                else
                {
                    if (data.SourceSlice >= 0)
                        Blitter.BlitTexture(ctx.cmd.m_WrappedCommandBuffer, (RTHandle)data.Source, data.ScaleBias, data.SourceMip, data.SourceSlice, data.Bilinear);
                    else
                        Blitter.BlitTexture(ctx.cmd, (RTHandle)data.Source, data.ScaleBias, data.SourceMip, data.Bilinear);
                }
            };

        public partial struct BlitMaterialParameters
        {
            private void InitBase(TextureHandle src, TextureHandle dst, Vector2 sc, Vector2 off, Material mat, int pass, MaterialPropertyBlock mpb, int dstSlice, int dstMip, int nSlices, int nMips, int srcSlice, int srcMip, FullScreenGeometryType geom, int srcTexId, int srcSliceId, int srcMipId, int scaleBiasId)
            {
                source = src;
                destination = dst;
                scale = sc;
                offset = off;
                material = mat;
                shaderPass = pass;
                propertyBlock = mpb;
                destinationSlice = dstSlice;
                destinationMip = dstMip;
                numSlices = nSlices;
                numMips = nMips;
                sourceSlice = srcSlice;
                sourceMip = srcMip;
                geometry = geom;
                sourceTexturePropertyID = srcTexId >= 0 ? srcTexId : s_BlitTextureId;
                sourceSlicePropertyID = srcSliceId >= 0 ? srcSliceId : s_BlitSliceId;
                sourceMipPropertyID = srcMipId >= 0 ? srcMipId : s_BlitMipLevelId;
                scaleBiasPropertyID = scaleBiasId >= 0 ? scaleBiasId : s_BlitScaleBiasId;
            }

            public BlitMaterialParameters(TextureHandle source, TextureHandle destination, Material material, int shaderPass)
            {
                this = default;
                InitBase(source, destination, Vector2.one, Vector2.zero, material, shaderPass, null, -1, -1, -1, 1, -1, -1, FullScreenGeometryType.Mesh, -1, -1, -1, -1);
            }

            public BlitMaterialParameters(TextureHandle source, TextureHandle destination, Material material, int shaderPass, MaterialPropertyBlock mpb, int destinationSlice, int destinationMip, int numSlices = -1, int numMips = 1, int sourceSlice = -1, int sourceMip = -1, FullScreenGeometryType geometry = FullScreenGeometryType.Mesh, int sourceTexturePropertyID = -1, int sourceSlicePropertyID = -1, int sourceMipPropertyID = -1)
            {
                this = default;
                InitBase(source, destination, Vector2.one, Vector2.zero, material, shaderPass, mpb, destinationSlice, destinationMip, numSlices, numMips, sourceSlice, sourceMip, geometry, sourceTexturePropertyID, sourceSlicePropertyID, sourceMipPropertyID, -1);
            }

            public BlitMaterialParameters(TextureHandle source, TextureHandle destination, Material material, int shaderPass, MaterialPropertyBlock mpb, FullScreenGeometryType geometry = FullScreenGeometryType.Mesh, int sourceTexturePropertyID = -1, int sourceSlicePropertyID = -1, int sourceMipPropertyID = -1)
            {
                this = default;
                InitBase(source, destination, Vector2.one, Vector2.zero, material, shaderPass, mpb, -1, -1, -1, 1, -1, -1, geometry, sourceTexturePropertyID, sourceSlicePropertyID, sourceMipPropertyID, -1);
            }

            public BlitMaterialParameters(TextureHandle source, TextureHandle destination, Vector2 scale, Vector2 offset, Material material, int shaderPass)
            {
                this = default;
                InitBase(source, destination, scale, offset, material, shaderPass, null, -1, -1, -1, 1, -1, -1, FullScreenGeometryType.Mesh, -1, -1, -1, -1);
            }

            public BlitMaterialParameters(TextureHandle source, TextureHandle destination, Vector2 scale, Vector2 offset, Material material, int shaderPass, MaterialPropertyBlock mpb, int destinationSlice, int destinationMip, int numSlices = -1, int numMips = 1, int sourceSlice = -1, int sourceMip = -1, FullScreenGeometryType geometry = FullScreenGeometryType.Mesh, int sourceTexturePropertyID = -1, int sourceSlicePropertyID = -1, int sourceMipPropertyID = -1, int scaleBiasPropertyID = -1)
            {
                this = default;
                InitBase(source, destination, scale, offset, material, shaderPass, mpb, destinationSlice, destinationMip, numSlices, numMips, sourceSlice, sourceMip, geometry, sourceTexturePropertyID, sourceSlicePropertyID, sourceMipPropertyID, scaleBiasPropertyID);
            }

            public BlitMaterialParameters(TextureHandle source, TextureHandle destination, Vector2 scale, Vector2 offset, Material material, int shaderPass, MaterialPropertyBlock mpb, FullScreenGeometryType geometry = FullScreenGeometryType.Mesh, int sourceTexturePropertyID = -1, int sourceSlicePropertyID = -1, int sourceMipPropertyID = -1, int scaleBiasPropertyID = -1)
            {
                this = default;
                InitBase(source, destination, scale, offset, material, shaderPass, mpb, -1, -1, -1, 1, -1, -1, geometry, sourceTexturePropertyID, sourceSlicePropertyID, sourceMipPropertyID, scaleBiasPropertyID);
            }
        }

        public static void AddBlitPass(this RenderGraph graph, TextureHandle source, TextureHandle destination, Vector2 scale, Vector2 offset, int sourceSlice = 0, int destinationSlice = 0, int numSlices = -1, int sourceMip = 0, int destinationMip = 0, int numMips = 1, BlitFilterMode filterMode = BlitFilterMode.ClampBilinear, string passName = "Blit Pass Utility", string file = "", int line = 0)
        {
            if (graph == null) return;
            using (var builder = graph.AddRasterRenderPass<BlitPassData>(passName, out var data, file, line))
            {
                data.Source = source;
                data.Destination = destination;
                data.ScaleBias = new Vector4(scale.x, scale.y, offset.x, offset.y);
                data.Material = null;
                data.ShaderPass = 0;
                data.PropertyBlock = null;
                data.SourceMip = sourceMip;
                data.SourceSlice = sourceSlice;
                data.SourceTexturePropertyID = s_BlitTextureId;
                data.ScaleBiasPropertyID = s_BlitScaleBiasId;
                data.SourceMipPropertyID = s_BlitMipLevelId;
                data.SourceSlicePropertyID = s_BlitSliceId;
                data.Bilinear = filterMode == BlitFilterMode.ClampBilinear;
                if (source.IsValid()) builder.UseTexture(in source, AccessFlags.Read);
                builder.SetRenderAttachment(destination, 0, AccessFlags.Write, destinationMip, destinationSlice);
                builder.SetRenderFunc(s_BlitFunc);
            }
        }

        public static void AddBlitPass(this RenderGraph graph, BlitMaterialParameters blitParameters, string passName = "Blit Pass Utility w. Material", string file = "", int line = 0)
        {
            if (graph == null) return;
            using (var builder = graph.AddRasterRenderPass<BlitPassData>(passName, out var data, file, line))
            {
                data.Source = blitParameters.source;
                data.Destination = blitParameters.destination;
                data.ScaleBias = new Vector4(blitParameters.scale.x, blitParameters.scale.y, blitParameters.offset.x, blitParameters.offset.y);
                data.Material = blitParameters.material;
                data.ShaderPass = blitParameters.shaderPass;
                data.PropertyBlock = blitParameters.propertyBlock;
                data.SourceMip = blitParameters.sourceMip >= 0 ? blitParameters.sourceMip : 0f;
                data.SourceSlice = blitParameters.sourceSlice;
                data.SourceTexturePropertyID = blitParameters.sourceTexturePropertyID;
                data.ScaleBiasPropertyID = blitParameters.scaleBiasPropertyID;
                data.SourceMipPropertyID = blitParameters.sourceMipPropertyID;
                data.SourceSlicePropertyID = blitParameters.sourceSlicePropertyID;
                data.Bilinear = true;
                if (blitParameters.source.IsValid()) builder.UseTexture(in blitParameters.source, AccessFlags.Read);
                int dstMip = blitParameters.destinationMip >= 0 ? blitParameters.destinationMip : 0;
                builder.SetRenderAttachment(blitParameters.destination, 0, AccessFlags.Write, dstMip, blitParameters.destinationSlice);
                builder.SetRenderFunc(s_BlitFunc);
            }
        }

        public static void AddCopyPass(this RenderGraph graph, TextureHandle source, TextureHandle destination, int sourceSlice, int destinationSlice = 0, int sourceMip = 0, int destinationMip = 0, string passName = "Copy Pass Utility", string file = "", int line = 0)
            => AddBlitPass(graph, source, destination, Vector2.one, Vector2.zero, sourceSlice, destinationSlice, 1, sourceMip, destinationMip, 1, BlitFilterMode.ClampNearest, passName, file, line);

        public static void AddCopyPass(this RenderGraph graph, TextureHandle source, TextureHandle destination, string passName = "Copy Pass Utility", string file = "", int line = 0)
            => AddBlitPass(graph, source, destination, Vector2.one, Vector2.zero, 0, 0, -1, 0, 0, 1, BlitFilterMode.ClampNearest, passName, file, line);

        public static bool CanAddCopyPassMSAA() => false;
        public static bool CanAddCopyPassMSAA(in TextureDesc sourceDesc) => false;
        public static bool IsFramebufferFetchSupportedOnCurrentPlatform(this RenderGraph graph, in TextureHandle tex) => false;
    }
}
