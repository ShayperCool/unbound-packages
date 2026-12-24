#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace UnityEditor.AddressableAssets.Settings
{
    public interface IReferenceEntryData
    {
    }
}

namespace UnityEditor.AddressableAssets.GUI
{
    internal partial class AddressableAssetsSettingsGroupEditor
    {
        public interface IAddressablesBuildMenu
        {
            string BuildMenuPath { get; }
            int Order { get; }
            bool SelectableBuildScript { get; }
            bool OnPrebuild(UnityEditor.AddressableAssets.Build.AddressablesDataBuilderInput input);
            bool OnPostbuild(UnityEditor.AddressableAssets.Build.AddressablesDataBuilderInput input, UnityEditor.AddressableAssets.Build.AddressablesPlayerBuildResult result);
        }
    }
}
