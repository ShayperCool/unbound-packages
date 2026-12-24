// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    [global::System.Serializable]
    internal partial class ShadowShape2DProvider_SpriteRenderer : global::UnityEngine.Rendering.Universal.ShadowShape2DProvider
    {
        public override bool IsShapeSource(global::UnityEngine.Component sourceComponent) => sourceComponent is global::UnityEngine.SpriteRenderer;
    }

}
