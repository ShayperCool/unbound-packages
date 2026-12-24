// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    [global::System.AttributeUsage((global::System.AttributeTargets)4)]
    public partial class DisallowMultipleRendererFeature : global::System.Attribute
    {
        public string customTitle { get => default; }
        public DisallowMultipleRendererFeature(string customTitle = null) {  }
    }

}
