// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    public sealed partial class RequiredTargetAttribute : System.Attribute
    {
        public Unity.Cinemachine.RequiredTargetAttribute.RequiredTargets RequiredTarget { get => default; }
        public RequiredTargetAttribute(Unity.Cinemachine.RequiredTargetAttribute.RequiredTargets requiredTarget) { }

        public enum RequiredTargets
        {
            None = 0,
            Tracking = 1,
            LookAt = 2,
            GroupLookAt = 3,
        }
    }
}
