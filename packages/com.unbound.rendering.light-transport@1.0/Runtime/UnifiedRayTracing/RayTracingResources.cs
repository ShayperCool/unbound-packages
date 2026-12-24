namespace UnityEngine.Rendering.UnifiedRayTracing
{
    public class RayTracingResources
    {
        private const string RuntimeRoot =
            "Packages/com.unity.rendering.light-transport/Runtime/UnifiedRayTracing/";

        public ComputeShader geometryPoolKernels;
        public ComputeShader copyBuffer;
        public Shader hardwareRayTracingMaterial;
        public ComputeShader copyPositions;
        public ComputeShader bitHistogram;
        public ComputeShader blockReducePart;
        public ComputeShader blockScan;
        public ComputeShader buildHlbvh;
        public ComputeShader restructureBvh;
        public ComputeShader scatter;

        public RayTracingResources()
        {
        }

        public void Load()
        {
#if UNITY_EDITOR
            geometryPoolKernels = UnityEditor.AssetDatabase.LoadAssetAtPath<ComputeShader>(
                RuntimeRoot + "Common/GeometryPool/GeometryPoolKernels.compute");
            copyBuffer = UnityEditor.AssetDatabase.LoadAssetAtPath<ComputeShader>(
                RuntimeRoot + "Common/Utilities/CopyBuffer.compute");
            hardwareRayTracingMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Shader>(
                RuntimeRoot + "Hardware/HWRayTracingMaterial.shader");
            copyPositions = UnityEditor.AssetDatabase.LoadAssetAtPath<ComputeShader>(
                RuntimeRoot + "Compute/RadeonRays/kernels/CopyPositions.compute");
            bitHistogram = UnityEditor.AssetDatabase.LoadAssetAtPath<ComputeShader>(
                RuntimeRoot + "Compute/RadeonRays/kernels/bit_histogram.compute");
            blockReducePart = UnityEditor.AssetDatabase.LoadAssetAtPath<ComputeShader>(
                RuntimeRoot + "Compute/RadeonRays/kernels/block_reduce_part.compute");
            blockScan = UnityEditor.AssetDatabase.LoadAssetAtPath<ComputeShader>(
                RuntimeRoot + "Compute/RadeonRays/kernels/block_scan.compute");
            buildHlbvh = UnityEditor.AssetDatabase.LoadAssetAtPath<ComputeShader>(
                RuntimeRoot + "Compute/RadeonRays/kernels/build_hlbvh.compute");
            restructureBvh = UnityEditor.AssetDatabase.LoadAssetAtPath<ComputeShader>(
                RuntimeRoot + "Compute/RadeonRays/kernels/restructure_bvh.compute");
            scatter = UnityEditor.AssetDatabase.LoadAssetAtPath<ComputeShader>(
                RuntimeRoot + "Compute/RadeonRays/kernels/scatter.compute");
#endif
        }
    }
}
