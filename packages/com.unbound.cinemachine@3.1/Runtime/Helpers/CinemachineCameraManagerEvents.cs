using UnityEngine;

namespace Unity.Cinemachine
{
    public partial class CinemachineCameraManagerEvents : CinemachineMixerEventsBase
    {
        public CinemachineCameraManagerBase CameraManager;

        public CinemachineCameraManagerEvents() { }

        protected override ICinemachineMixer GetMixer()
        {
            if (CameraManager == null)
                CameraManager = GetComponent<CinemachineCameraManagerBase>();
            return CameraManager;
        }
    }
}
