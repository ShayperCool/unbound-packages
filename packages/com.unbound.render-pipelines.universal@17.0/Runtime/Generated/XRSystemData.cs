// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    [global::System.Serializable]
    public partial class XRSystemData : global::UnityEngine.ScriptableObject
    {
        public global::UnityEngine.Rendering.Universal.XRSystemData.ShaderResources shaders;
        public XRSystemData() {  }

        [global::System.Serializable]
        public sealed partial class ShaderResources
        {
            public global::UnityEngine.Shader xrMirrorViewPS;
            public global::UnityEngine.Shader xrOcclusionMeshPS;
            public ShaderResources() {  }
        }
    }

}
