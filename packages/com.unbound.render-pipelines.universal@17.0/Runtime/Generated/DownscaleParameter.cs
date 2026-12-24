// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    [global::System.Serializable]
    public sealed partial class DownscaleParameter : global::UnityEngine.Rendering.VolumeParameter<global::UnityEngine.Rendering.Universal.BloomDownscaleMode>
    {
        public DownscaleParameter(global::UnityEngine.Rendering.Universal.BloomDownscaleMode value, bool overrideState = false) : base(value, overrideState) {  }
    }

}
