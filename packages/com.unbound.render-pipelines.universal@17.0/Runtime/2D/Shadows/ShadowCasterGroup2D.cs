// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    public abstract partial class ShadowCasterGroup2D : global::UnityEngine.MonoBehaviour
    {
        [global::UnityEngine.SerializeField]
        internal int m_ShadowGroup;
        [global::UnityEngine.SerializeField]
        internal int m_Priority;
        public global::System.Collections.Generic.List<global::UnityEngine.Rendering.Universal.ShadowCaster2D> GetShadowCasters() { return default; }
        public int GetShadowGroup() { return default; }
        public void RegisterShadowCaster2D(global::UnityEngine.Rendering.Universal.ShadowCaster2D shadowCaster2D) {  }
        public void UnregisterShadowCaster2D(global::UnityEngine.Rendering.Universal.ShadowCaster2D shadowCaster2D) {  }
    }

}
