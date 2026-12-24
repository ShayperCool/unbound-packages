// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    [global::System.Serializable]
    [global::UnityEngine.Rendering.SupportedOnRenderPipeline(typeof(global::UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset))]
    public partial class URPDefaultVolumeProfileSettings : global::UnityEngine.Rendering.IDefaultVolumeProfileSettings
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.URPDefaultVolumeProfileSettings.Version m_Version;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.VolumeProfile m_VolumeProfile;
        public int version { get => (int)m_Version; }
        public global::UnityEngine.Rendering.VolumeProfile volumeProfile { get => m_VolumeProfile; set => m_VolumeProfile = value; }
        public URPDefaultVolumeProfileSettings() {  }

        internal enum Version
        {
            Initial = 0,
        }
    }

}
