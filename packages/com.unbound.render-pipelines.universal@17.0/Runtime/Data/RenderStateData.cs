// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    [global::System.Serializable]
    public partial class StencilStateData
    {
        public global::UnityEngine.Rendering.StencilOp failOperation;
        public bool overrideStencilState;
        public global::UnityEngine.Rendering.StencilOp passOperation;
        public global::UnityEngine.Rendering.CompareFunction stencilCompareFunction;
        public int stencilReference;
        public global::UnityEngine.Rendering.StencilOp zFailOperation;
        public StencilStateData() {  }
    }

}
