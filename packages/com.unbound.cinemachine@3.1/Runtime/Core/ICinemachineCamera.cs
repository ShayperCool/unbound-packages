// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    public partial interface ICinemachineCamera
    {
        string Description { get; }
        bool IsValid { get; }
        string Name { get; }
        Unity.Cinemachine.ICinemachineMixer ParentCamera { get; }
        Unity.Cinemachine.CameraState State { get; }
     void OnCameraActivated(Unity.Cinemachine.ICinemachineCamera.ActivationEventParams evt);
     void UpdateCameraState(UnityEngine.Vector3 worldUp, float deltaTime);

        [System.Serializable]
        public partial class ActivationEvent : UnityEngine.Events.UnityEvent<Unity.Cinemachine.ICinemachineCamera.ActivationEventParams>
        {
            public ActivationEvent() { }
        }

        public partial struct ActivationEventParams
        {
            public float DeltaTime;
            public Unity.Cinemachine.ICinemachineCamera IncomingCamera;
            public bool IsCut;
            public Unity.Cinemachine.ICinemachineMixer Origin;
            public Unity.Cinemachine.ICinemachineCamera OutgoingCamera;
            public UnityEngine.Vector3 WorldUp;
        }
    }
}
