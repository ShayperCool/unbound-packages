// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    public partial class FoldoutWithEnabledButtonAttribute : UnityEngine.PropertyAttribute
    {
        public string EnabledPropertyName;
        public FoldoutWithEnabledButtonAttribute(string enabledProperty = "Enabled") { }
    }
}
