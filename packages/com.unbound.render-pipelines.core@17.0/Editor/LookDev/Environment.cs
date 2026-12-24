// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering.LookDev
{
    [global::System.Serializable]
    public partial class Environment : global::UnityEngine.ScriptableObject
    {
        public float exposure;
        public float rotation;
        public global::UnityEngine.Color shadowColor;
        [global::UnityEngine.SerializeField]
        private string m_CubemapGUID;
        [global::UnityEngine.SerializeField]
        private float m_Latitude;
        [global::UnityEngine.SerializeField]
        private float m_Longitude;
        public Environment() {  }
        public global::UnityEngine.Cubemap cubemap { get; set; }
        public global::UnityEngine.Rendering.LookDev.Sky sky { get => default; }
        public float sunLatitude { get; set; }
        public float sunLongitude { get; set; }
        public void ResetToBrightestSpot() {  }
    }
}
