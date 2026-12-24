// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    public partial interface ICameraOverrideStack
    {
        UnityEngine.Vector3 DefaultWorldUp { get; }
     void ReleaseCameraOverride(int overrideId);
     int SetCameraOverride(int overrideId, int priority, Unity.Cinemachine.ICinemachineCamera camA, Unity.Cinemachine.ICinemachineCamera camB, float weightB, float deltaTime);
    }
}
