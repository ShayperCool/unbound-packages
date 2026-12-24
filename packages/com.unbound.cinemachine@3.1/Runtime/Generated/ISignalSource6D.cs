// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    public partial interface ISignalSource6D
    {
        float SignalDuration { get; }
     void GetSignal(float timeSinceSignalStart, out UnityEngine.Vector3 pos, out UnityEngine.Quaternion rot);
    }
}
