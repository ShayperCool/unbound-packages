using UnityEngine.Rendering.UnifiedRayTracing;

namespace UnityEngine.Rendering.RadeonRays
{
    internal sealed class RadeonRaysAPI
    {
        public readonly HlbvhBuilder BottomLevelBuilder;
        public readonly HlbvhTopLevelBuilder TopLevelBuilder;
        public readonly RadixSort RadixSort;
        public readonly RestructureBvh Restructure;

        public RadeonRaysAPI(RayTracingResources resources)
        {
            BottomLevelBuilder = new HlbvhBuilder(resources?.buildHlbvh);
            TopLevelBuilder = new HlbvhTopLevelBuilder(resources?.buildHlbvh);
            RadixSort = new RadixSort(resources?.bitHistogram, resources?.blockReducePart, resources?.blockScan, resources?.scatter);
            Restructure = new RestructureBvh(resources?.restructureBvh);
        }
    }
}
