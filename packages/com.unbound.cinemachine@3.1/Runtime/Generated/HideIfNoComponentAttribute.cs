// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    public sealed partial class HideIfNoComponentAttribute : UnityEngine.PropertyAttribute
    {
        public System.Type ComponentType;
        public HideIfNoComponentAttribute(System.Type type) { }
    }
}
