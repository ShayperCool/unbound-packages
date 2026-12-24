// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    public abstract partial class ShadowShape2DProvider
    {
        public virtual void Disabled(global::UnityEngine.Component sourceComponent, global::UnityEngine.Rendering.Universal.ShadowShape2D persistantShadowShape) {  }
        public virtual void Enabled(global::UnityEngine.Component sourceComponent, global::UnityEngine.Rendering.Universal.ShadowShape2D persistantShadowShape) {  }
        public abstract bool IsShapeSource(global::UnityEngine.Component sourceComponent);
        public virtual void OnBeforeRender(global::UnityEngine.Component sourceComponent, global::UnityEngine.Bounds worldCullingBounds, global::UnityEngine.Rendering.Universal.ShadowShape2D persistantShadowShape) {  }
        public virtual void OnPersistantDataCreated(global::UnityEngine.Component sourceComponent, global::UnityEngine.Rendering.Universal.ShadowShape2D persistantShadowShape) {  }
        public virtual int Priority() { return default; }
        public virtual string ProviderName(string componentName) { return default; }
    }

}
