using UnityEngine;

namespace Unity.Cinemachine
{
    public partial class NestedBlendSource : ICinemachineCamera
    {
        private CinemachineBlend m_Blend;

        public NestedBlendSource(CinemachineBlend blend)
        {
            m_Blend = blend;
        }

        internal void SetBlend(CinemachineBlend blend)
        {
            m_Blend = blend;
        }

        public CinemachineBlend Blend => m_Blend;
        public string Name => "Mid-blend";
        public string Description => m_Blend != null ? m_Blend.Description : "(none)";
        public CameraState State => m_Blend != null ? m_Blend.State : CameraState.Default;
        public bool IsValid => m_Blend != null && m_Blend.IsValid;
        public ICinemachineMixer ParentCamera => null;

        public void UpdateCameraState(Vector3 worldUp, float deltaTime)
        {
            if (m_Blend != null)
                m_Blend.UpdateCameraState(worldUp, deltaTime);
        }

        public void OnCameraActivated(ICinemachineCamera.ActivationEventParams evt) { }
    }
}
