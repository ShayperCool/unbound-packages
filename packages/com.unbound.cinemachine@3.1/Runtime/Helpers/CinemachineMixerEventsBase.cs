using UnityEngine;

namespace Unity.Cinemachine
{
    public abstract partial class CinemachineMixerEventsBase : MonoBehaviour
    {
        public CinemachineCore.CameraEvent CameraActivatedEvent = new CinemachineCore.CameraEvent();
        public CinemachineCore.CameraEvent CameraDeactivatedEvent = new CinemachineCore.CameraEvent();
        public CinemachineCore.CameraEvent CameraCutEvent = new CinemachineCore.CameraEvent();
        public CinemachineCore.BlendEvent BlendCreatedEvent = new CinemachineCore.BlendEvent();
        public CinemachineCore.CameraEvent BlendFinishedEvent = new CinemachineCore.CameraEvent();

        private bool m_Installed;
        private ICinemachineMixer m_InstalledMixer;

        protected abstract ICinemachineMixer GetMixer();

        protected virtual void OnEnable()
        {
            InstallHandlers(GetMixer());
        }

        protected virtual void OnDisable()
        {
            UninstallHandlers();
        }

        protected void InstallHandlers(ICinemachineMixer mixer)
        {
            m_InstalledMixer = mixer;
            if (m_Installed)
                return;
            m_Installed = true;
            CinemachineCore.CameraActivatedEvent.AddListener(OnCameraActivated);
            CinemachineCore.CameraDeactivatedEvent.AddListener(OnCameraDeactivated);
            CinemachineCore.BlendCreatedEvent.AddListener(OnBlendCreated);
            CinemachineCore.BlendFinishedEvent.AddListener(OnBlendFinished);
        }

        protected void UninstallHandlers()
        {
            if (!m_Installed)
                return;
            m_Installed = false;
            m_InstalledMixer = null;
            CinemachineCore.CameraActivatedEvent.RemoveListener(OnCameraActivated);
            CinemachineCore.CameraDeactivatedEvent.RemoveListener(OnCameraDeactivated);
            CinemachineCore.BlendCreatedEvent.RemoveListener(OnBlendCreated);
            CinemachineCore.BlendFinishedEvent.RemoveListener(OnBlendFinished);
        }

        private ICinemachineMixer ActiveMixer => GetMixer() ?? m_InstalledMixer;

        private void OnCameraActivated(ICinemachineCamera.ActivationEventParams evt)
        {
            var mixer = ActiveMixer;
            if (mixer == null || !ReferenceEquals(evt.Origin, mixer))
                return;
            CameraActivatedEvent?.Invoke(mixer, evt.IncomingCamera);
            if (evt.IsCut)
                CameraCutEvent?.Invoke(mixer, evt.IncomingCamera);
        }

        private void OnCameraDeactivated(ICinemachineMixer mixer, ICinemachineCamera cam)
        {
            var target = ActiveMixer;
            if (target != null && ReferenceEquals(mixer, target))
                CameraDeactivatedEvent?.Invoke(mixer, cam);
        }

        private void OnBlendCreated(CinemachineCore.BlendEventParams evt)
        {
            var target = ActiveMixer;
            if (target != null && ReferenceEquals(evt.Origin, target))
                BlendCreatedEvent?.Invoke(evt);
        }

        private void OnBlendFinished(ICinemachineMixer mixer, ICinemachineCamera cam)
        {
            var target = ActiveMixer;
            if (target != null && ReferenceEquals(mixer, target))
                BlendFinishedEvent?.Invoke(mixer, cam);
        }
    }
}
