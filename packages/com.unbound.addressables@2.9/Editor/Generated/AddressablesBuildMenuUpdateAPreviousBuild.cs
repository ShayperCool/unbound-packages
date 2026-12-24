#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace UnityEditor.AddressableAssets.Build
{
    public partial class AddressablesBuildMenuUpdateAPreviousBuild : UnityEditor.AddressableAssets.GUI.AddressableAssetsSettingsGroupEditor.IAddressablesBuildMenu
    {
        public virtual System.String BuildMenuPath { get; }
        public virtual System.Int32 Order { get; }
        public virtual System.Boolean SelectableBuildScript { get; }
        public AddressablesBuildMenuUpdateAPreviousBuild() {  }
        public virtual System.Boolean OnPostbuild(UnityEditor.AddressableAssets.Build.AddressablesDataBuilderInput input, UnityEditor.AddressableAssets.Build.AddressablesPlayerBuildResult result) { return default; }
        public virtual System.Boolean OnPrebuild(UnityEditor.AddressableAssets.Build.AddressablesDataBuilderInput input) { return default; }
    }
}
