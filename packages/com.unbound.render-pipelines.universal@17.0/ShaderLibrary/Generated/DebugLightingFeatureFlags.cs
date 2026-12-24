// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    [global::System.Flags]
    public enum DebugLightingFeatureFlags
    {
        None = 0,
        GlobalIllumination = 1,
        MainLight = 2,
        AdditionalLights = 4,
        VertexLighting = 8,
        Emission = 16,
        AmbientOcclusion = 32,
    }

}
