// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    public partial class AdaptiveProbeVolumes
    {
        public AdaptiveProbeVolumes() {  }
        public static bool isRunning { get => default; }
        public static void BakeAdditionalRequest(int probeInstanceID) {  }
        public static void BakeAdditionalRequests(int[] probeInstanceIDs) {  }
        public static bool BakeAsync() { return default; }
        public static bool Cancel() { return default; }
        public static global::UnityEngine.Rendering.AdaptiveProbeVolumes.LightingBaker GetLightingBakerOverride() { return default; }
        public static global::UnityEngine.Rendering.AdaptiveProbeVolumes.SkyOcclusionBaker GetSkyOcclusionBakerOverride() { return default; }
        public static global::UnityEngine.Rendering.AdaptiveProbeVolumes.VirtualOffsetBaker GetVirtualOffsetBakerOverride() { return default; }
        public static void SetLightingBakerOverride(global::UnityEngine.Rendering.AdaptiveProbeVolumes.LightingBaker baker) {  }
        public static void SetSkyOcclusionBakerOverride(global::UnityEngine.Rendering.AdaptiveProbeVolumes.SkyOcclusionBaker baker) {  }
        public static void SetVirtualOffsetBakerOverride(global::UnityEngine.Rendering.AdaptiveProbeVolumes.VirtualOffsetBaker baker) {  }
        public abstract partial class LightingBaker : global::System.IDisposable
        {
            public static bool cancel { get => default; }
            public abstract ulong currentStep { get; }
            public abstract global::Unity.Collections.NativeArray<global::UnityEngine.Rendering.SphericalHarmonicsL2> irradiance { get; }
            public virtual bool isThreadSafe { get => default; }
            public abstract global::Unity.Collections.NativeArray<global::UnityEngine.Vector4> occlusion { get; }
            public abstract ulong stepCount { get; }
            public abstract global::Unity.Collections.NativeArray<float> validity { get; }
            public abstract void Dispose();
            public abstract void Initialize(bool bakeProbeOcclusion, global::Unity.Collections.NativeArray<global::UnityEngine.Vector3> probePositions);
            public abstract void Initialize(bool bakeProbeOcclusion, global::Unity.Collections.NativeArray<global::UnityEngine.Vector3> probePositions, global::Unity.Collections.NativeArray<uint> bakedRenderingLayerMasks);
            public abstract bool Step();
        }
        public abstract partial class SkyOcclusionBaker : global::System.IDisposable
        {
            public abstract ulong currentStep { get; }
            public abstract global::Unity.Collections.NativeArray<global::UnityEngine.Vector4> occlusion { get; }
            public abstract global::Unity.Collections.NativeArray<global::UnityEngine.Vector3> shadingDirections { get; }
            public abstract ulong stepCount { get; }
            public abstract void Dispose();
            public abstract void Initialize(global::UnityEngine.Rendering.ProbeVolumeBakingSet bakingSet, global::Unity.Collections.NativeArray<global::UnityEngine.Vector3> probePositions);
            public abstract bool Step();
        }
        public abstract partial class VirtualOffsetBaker : global::System.IDisposable
        {
            public abstract ulong currentStep { get; }
            public abstract global::Unity.Collections.NativeArray<global::UnityEngine.Vector3> offsets { get; }
            public abstract ulong stepCount { get; }
            public abstract void Dispose();
            public abstract void Initialize(global::UnityEngine.Rendering.ProbeVolumeBakingSet bakingSet, global::Unity.Collections.NativeArray<global::UnityEngine.Vector3> probePositions);
            public abstract bool Step();
        }
    }
}
