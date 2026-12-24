using UnityEngine;

namespace Unity.Cinemachine
{
    public partial class CinemachineCameraEvents : MonoBehaviour
    {
        public CinemachineVirtualCameraBase EventTarget;
        public CinemachineCore.CameraEvent CameraActivatedEvent = new CinemachineCore.CameraEvent();
        public CinemachineCore.CameraEvent CameraDeactivatedEvent = new CinemachineCore.CameraEvent();
        public CinemachineCore.BlendEvent BlendCreatedEvent = new CinemachineCore.BlendEvent();
        public CinemachineCore.CameraEvent BlendFinishedEvent = new CinemachineCore.CameraEvent();

        public CinemachineCameraEvents() { }

        private CinemachineVirtualCameraBase Target => EventTarget != null ? EventTarget : GetComponent<CinemachineVirtualCameraBase>();

        private void OnEnable()
        {
            CinemachineCore.CameraActivatedEvent.AddListener(OnCameraActivated);
            CinemachineCore.CameraDeactivatedEvent.AddListener(OnCameraDeactivated);
            CinemachineCore.BlendCreatedEvent.AddListener(OnBlendCreated);
            CinemachineCore.BlendFinishedEvent.AddListener(OnBlendFinished);
        }

        private void OnDisable()
        {
            CinemachineCore.CameraActivatedEvent.RemoveListener(OnCameraActivated);
            CinemachineCore.CameraDeactivatedEvent.RemoveListener(OnCameraDeactivated);
            CinemachineCore.BlendCreatedEvent.RemoveListener(OnBlendCreated);
            CinemachineCore.BlendFinishedEvent.RemoveListener(OnBlendFinished);
        }

        private void OnCameraActivated(ICinemachineCamera.ActivationEventParams evt)
        {
            var t = Target;
            if (t != null && ReferenceEquals(evt.IncomingCamera, t))
                CameraActivatedEvent?.Invoke(evt.Origin, evt.IncomingCamera);
        }

        private void OnCameraDeactivated(ICinemachineMixer mixer, ICinemachineCamera cam)
        {
            var t = Target;
            if (t != null && ReferenceEquals(cam, t))
                CameraDeactivatedEvent?.Invoke(mixer, cam);
        }

        private void OnBlendCreated(CinemachineCore.BlendEventParams evt)
        {
            var t = Target;
            if (t != null && evt.Blend != null && (ReferenceEquals(evt.Blend.CamA, t) || ReferenceEquals(evt.Blend.CamB, t)))
                BlendCreatedEvent?.Invoke(evt);
        }

        private void OnBlendFinished(ICinemachineMixer mixer, ICinemachineCamera cam)
        {
            var t = Target;
            if (t != null && ReferenceEquals(cam, t))
                BlendFinishedEvent?.Invoke(mixer, cam);
        }
    }
}
