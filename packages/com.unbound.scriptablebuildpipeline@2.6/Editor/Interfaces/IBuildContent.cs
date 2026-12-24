using System;
using System.Collections.Generic;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline.Tasks;

namespace UnityEditor.Build.Pipeline.Interfaces
{
    [Serializable]
    public struct CustomContent : IEquatable<CustomContent>
    {
        public GUID Asset { get; set; }
        public Action<GUID, CalculateCustomDependencyData> Processor;

        public bool Equals(CustomContent other)
        {
            return Asset == other.Asset && Processor == other.Processor;
        }
    }

    public interface IBuildContent : IContextObject
    {
        List<GUID> Assets { get; }
        List<CustomContent> CustomAssets { get; }
        List<GUID> Scenes { get; }
    }

    public interface IBundleBuildContent : IBuildContent
    {
        Dictionary<string, List<ResourceFile>> AdditionalFiles { get; }
        Dictionary<GUID, string> Addresses { get; }
        Dictionary<string, List<GUID>> BundleLayout { get; }
    }

    public interface ICustomAssets : IContextObject
    {
        List<GUID> Assets { get; }
    }
}
