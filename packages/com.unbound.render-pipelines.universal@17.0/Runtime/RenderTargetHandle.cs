// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    public partial struct RenderTargetHandle
    {
        public static readonly global::UnityEngine.Rendering.Universal.RenderTargetHandle CameraTarget;
        public int id { get => default; set { } }
        public RenderTargetHandle(global::UnityEngine.Rendering.RTHandle rtHandle) { this = default;  }
        public RenderTargetHandle(global::UnityEngine.Rendering.RenderTargetIdentifier renderTargetIdentifier) { this = default;  }
        public override bool Equals(object obj) { return default; }
        public bool Equals(global::UnityEngine.Rendering.Universal.RenderTargetHandle other) { return default; }
        public override int GetHashCode() { return default; }
        public bool HasInternalRenderTargetId() { return default; }
        public global::UnityEngine.Rendering.RenderTargetIdentifier Identifier() { return default; }
        public void Init(string shaderProperty) {  }
        public void Init(global::UnityEngine.Rendering.RenderTargetIdentifier renderTargetIdentifier) {  }
        public static bool operator ==(global::UnityEngine.Rendering.Universal.RenderTargetHandle c1, global::UnityEngine.Rendering.Universal.RenderTargetHandle c2) { return default; }
        public static bool operator !=(global::UnityEngine.Rendering.Universal.RenderTargetHandle c1, global::UnityEngine.Rendering.Universal.RenderTargetHandle c2) { return default; }
    }

}
