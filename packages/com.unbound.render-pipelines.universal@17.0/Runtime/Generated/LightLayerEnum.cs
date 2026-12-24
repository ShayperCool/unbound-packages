// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    [global::System.Flags]
    public enum LightLayerEnum
    {
        Nothing = 0,
        LightLayerDefault = 1,
        LightLayer1 = 2,
        LightLayer2 = 4,
        LightLayer3 = 8,
        LightLayer4 = 16,
        LightLayer5 = 32,
        LightLayer6 = 64,
        LightLayer7 = 128,
        Everything = 255,
    }

}
