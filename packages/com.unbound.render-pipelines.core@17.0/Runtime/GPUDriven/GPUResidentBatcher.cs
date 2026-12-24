using System;

namespace UnityEngine.Rendering
{
    public partial struct RenderRequestBatcherContext
    {
        // Optional direct submission supplied by the pipeline after native
        // culling. Command buffers are pooled, so never key state by their ID.
        internal GPUResidentBatcher batch;
    }

    // Resident structure-of-arrays data for one mesh/material/submesh.
    // The native producer owns visibility and order. No managed per-instance
    // walk, per-camera buffer construction or mutation of a shared material.
    internal sealed class GPUResidentBatcher : IDisposable
    {
        static readonly int Data = Shader.PropertyToID("unity_DOTSInstanceData");
        static readonly int VisibleOffset = Shader.PropertyToID("_DotsVisibleOffset");
        static readonly int RenderingLayer = Shader.PropertyToID("_DotsRenderingLayer");
        static readonly int Motion = Shader.PropertyToID("_DotsMotionParams");
        static readonly int Light = Shader.PropertyToID("_DotsLightData");
        static readonly int Fade = Shader.PropertyToID("_DotsFade");
        static readonly int Builtins = Shader.PropertyToID("BuiltinPropertyMetadata");
        static readonly int User = Shader.PropertyToID("UserPropertyMetadata");

        readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
        readonly Mesh mesh;
        readonly Material material;
        readonly int submesh, pass, capacity, firstIndex;
        GraphicsBuffer stream, transforms, metadata;
        int count;

        internal GPUResidentBatcher(Mesh mesh, int submesh, Material material, int pass,
            int capacity, uint[] data, uint[] builtinMetadata, uint[] userMetadata)
        {
            if (!mesh || !material || !material.enableInstancing)
                throw new ArgumentException("A resident batch needs a mesh and an instancing-enabled material.");
            if ((uint)submesh >= (uint)mesh.subMeshCount || (uint)pass >= (uint)material.passCount)
                throw new ArgumentOutOfRangeException(nameof(submesh), "Invalid submesh or pass.");
            if (capacity <= 0 || data == null || data.Length < 16)
                throw new ArgumentException("Instance data needs a 64-byte zero page and a positive capacity.");
            this.mesh = mesh;
            this.material = material;
            this.submesh = submesh;
            this.pass = pass;
            this.capacity = capacity;
            firstIndex = data.Length;
            try
            {
                stream = new GraphicsBuffer(GraphicsBuffer.Target.Raw, checked(firstIndex + capacity), sizeof(uint));
                stream.SetData(data, 0, 0, data.Length);
                properties.SetBuffer(Data, stream);
                transforms = BindMetadata(Builtins, builtinMetadata);
                metadata = BindMetadata(User, userMetadata);
                properties.SetInteger(VisibleOffset, firstIndex);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        internal void SetDrawState(uint layerMask, Vector4 motion, Vector4 light, Vector4 fade)
        {
            if (stream == null) throw new ObjectDisposedException(nameof(GPUResidentBatcher));
            properties.SetInteger(RenderingLayer, unchecked((int)layerMask));
            properties.SetVector(Motion, motion);
            properties.SetVector(Light, light);
            properties.SetVector(Fade, fade);
        }

        GraphicsBuffer BindMetadata(int id, uint[] words)
        {
            if (words == null || words.Length == 0 || (words.Length & 3) != 0)
                throw new ArgumentException("Metadata must contain whole 16-byte registers.");
            var storage = new GraphicsBuffer(GraphicsBuffer.Target.Constant, words.Length / 4, 16);
            try
            {
                storage.SetData(words);
                properties.SetConstantBuffer(id, storage, 0, words.Length * sizeof(uint));
                return storage;
            }
            catch
            {
                storage.Dispose();
                throw;
            }
        }

        // Both updates use command order. Earlier views may still be waiting
        // for execution when a later view records its transform or visibility.
        internal void UpdateData(CommandBuffer cmd, int destinationWord, uint[] words, int start, int length)
        {
            if (stream == null) throw new ObjectDisposedException(nameof(GPUResidentBatcher));
            if (cmd == null) throw new ArgumentNullException(nameof(cmd));
            if (words == null || start < 0 || length < 0 || start > words.Length - length)
                throw new ArgumentOutOfRangeException(nameof(start));
            if (destinationWord < 16 || destinationWord > firstIndex - length)
                throw new ArgumentOutOfRangeException(nameof(destinationWord));
            if (length != 0) cmd.SetBufferData(stream, words, start, destinationWord, length);
        }

        // The visibility stream stores source instance IDs in draw order.
        // Its allocation is shared with the raw payload, after the last word.
        // A zero count cancels submission without discarding resident data.
        internal void SetVisible(CommandBuffer cmd, uint[] indices, int length)
        {
            if (stream == null) throw new ObjectDisposedException(nameof(GPUResidentBatcher));
            if (cmd == null) throw new ArgumentNullException(nameof(cmd));
            if (indices == null || (uint)length > (uint)indices.Length || length > capacity)
                throw new ArgumentOutOfRangeException(nameof(length));
            if (length != 0) cmd.SetBufferData(stream, indices, 0, firstIndex, length);
            count = length;
        }

        internal void Submit(CommandBuffer cmd)
        {
            if (count != 0 && mesh && material)
                cmd.DrawMeshInstancedProcedural(mesh, submesh, material, pass, count, properties);
        }

        public void Dispose()
        {
            count = 0;
            stream?.Dispose();
            transforms?.Dispose();
            metadata?.Dispose();
            stream = transforms = metadata = null;
        }
    }
}
