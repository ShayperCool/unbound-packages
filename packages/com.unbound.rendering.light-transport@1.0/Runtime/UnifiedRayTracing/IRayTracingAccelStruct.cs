using System;

namespace UnityEngine.Rendering.UnifiedRayTracing
{
    [Flags]
    public enum BuildFlags : int
    {
        None = 0,
        PreferFastTrace = 1,
        PreferFastBuild = 2,
        MinimizeMemory = 4
    }

    public class AccelerationStructureOptions
    {
        public BuildFlags buildFlags = BuildFlags.None;
        public bool enableCompaction = false;
        public bool useCPUBuild = false;

        public AccelerationStructureOptions()
        {
        }
    }

    public struct MeshInstanceDesc
    {
        public Mesh mesh;
        public int subMeshIndex;
        public Matrix4x4 localToWorldMatrix;
        public uint mask;
        public uint instanceID;
        public bool enableTriangleCulling;
        public bool frontTriangleCounterClockwise;

        public MeshInstanceDesc(Mesh mesh, int subMeshIndex = 0)
        {
            this.mesh = mesh;
            this.subMeshIndex = subMeshIndex;
            this.localToWorldMatrix = Matrix4x4.identity;
            this.mask = 0xFFFFFFFFu;
            this.instanceID = 0xFFFFFFFFu;
            this.enableTriangleCulling = true;
            this.frontTriangleCounterClockwise = false;
        }
    }

    public interface IRayTracingAccelStruct : IDisposable
    {
        int AddInstance(MeshInstanceDesc meshInstance);
        void RemoveInstance(int instanceHandle);
        void ClearInstances();
        void UpdateInstanceTransform(int instanceHandle, Matrix4x4 localToWorldMatrix);
        void UpdateInstanceID(int instanceHandle, uint instanceID);
        void UpdateInstanceMask(int instanceHandle, uint mask);
        ulong GetBuildScratchBufferRequiredSizeInBytes();
        void Build(CommandBuffer cmd, GraphicsBuffer scratchBuffer);
    }
}
