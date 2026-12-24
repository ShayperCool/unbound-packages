#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace UnityEditor.AddressableAssets.Build
{
    public interface IDataBuilder
    {
        System.String Name { get; }
        TResult BuildData<TResult>(UnityEditor.AddressableAssets.Build.AddressablesDataBuilderInput builderInput) where TResult : UnityEditor.AddressableAssets.Build.IDataBuilderResult;
        System.Boolean CanBuildData<T>() where T : UnityEditor.AddressableAssets.Build.IDataBuilderResult;
        void ClearCachedData();
    }
}
