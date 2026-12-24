// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    public sealed partial class CinemachineEmbeddedAssetPropertyAttribute : UnityEngine.PropertyAttribute
    {
        public bool WarnIfNull;
        public CinemachineEmbeddedAssetPropertyAttribute(bool warnIfNull = false) { }
    }
}
