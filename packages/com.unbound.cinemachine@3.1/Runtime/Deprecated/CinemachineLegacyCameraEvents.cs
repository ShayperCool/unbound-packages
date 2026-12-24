// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    public partial class CinemachineLegacyCameraEvents : UnityEngine.MonoBehaviour
    {
        public Unity.Cinemachine.CinemachineLegacyCameraEvents.OnCameraLiveEvent OnCameraLive;
        public CinemachineLegacyCameraEvents() { }

        [System.Serializable]
        public partial class OnCameraLiveEvent : UnityEngine.Events.UnityEvent<Unity.Cinemachine.ICinemachineCamera, Unity.Cinemachine.ICinemachineCamera>
        {
            public OnCameraLiveEvent() { }
        }
    }
}
