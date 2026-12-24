// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    [global::System.AttributeUsage((global::System.AttributeTargets)4)]
    public partial class SupportedOnRendererAttribute : global::System.Attribute
    {
        public global::System.Type[] rendererTypes { get => default; }
        public SupportedOnRendererAttribute(global::System.Type renderer) {  }
        public SupportedOnRendererAttribute(params global::System.Type[] renderers) {  }
    }

}
