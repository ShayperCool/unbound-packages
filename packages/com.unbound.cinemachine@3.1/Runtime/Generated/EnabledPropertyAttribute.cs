// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    public sealed partial class EnabledPropertyAttribute : Unity.Cinemachine.FoldoutWithEnabledButtonAttribute
    {
        public string ToggleDisabledText;
        public EnabledPropertyAttribute(string enabledProperty = "Enabled", string toggleText = "") { }
    }
}
