using System.Collections.Generic;
using UnityEditor.Build.Content;
using UnityEngine;

namespace UnityEditor.Build.Pipeline.Interfaces
{
    public interface IDependencyData : IContextObject
    {
        Dictionary<GUID, AssetLoadInfo> AssetInfo { get; }
        Dictionary<GUID, BuildUsageTagSet> AssetUsage { get; }
        Dictionary<GUID, Hash128> DependencyHash { get; }
        BuildUsageCache DependencyUsageCache { get; }
        BuildUsageTagGlobal GlobalUsage { get; set; }
        Dictionary<GUID, SceneDependencyInfo> SceneInfo { get; }
        Dictionary<GUID, BuildUsageTagSet> SceneUsage { get; }
    }
}
