// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    public abstract partial class SignalSourceAsset : UnityEngine.ScriptableObject, Unity.Cinemachine.ISignalSource6D
    {
        public abstract float SignalDuration { get; }
    public abstract void GetSignal(float timeSinceSignalStart, out UnityEngine.Vector3 pos, out UnityEngine.Quaternion rot);
    }
}
