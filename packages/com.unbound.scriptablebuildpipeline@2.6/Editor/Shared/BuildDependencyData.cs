using System;
using System.Collections.Generic;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEngine;

namespace UnityEditor.Build.Pipeline
{
    [Serializable]
    public class BuildDependencyData : IDependencyData
    {
        public Dictionary<GUID, AssetLoadInfo> AssetInfo { get; }
        public Dictionary<GUID, BuildUsageTagSet> AssetUsage { get; }
        public Dictionary<GUID, SceneDependencyInfo> SceneInfo { get; }
        public Dictionary<GUID, BuildUsageTagSet> SceneUsage { get; }
        public Dictionary<GUID, Hash128> DependencyHash { get; }
        public BuildUsageCache DependencyUsageCache { get; }
        public BuildUsageTagGlobal GlobalUsage { get; set; }

        public BuildDependencyData()
        {
            AssetInfo = new Dictionary<GUID, AssetLoadInfo>();
            AssetUsage = new Dictionary<GUID, BuildUsageTagSet>();
            SceneInfo = new Dictionary<GUID, SceneDependencyInfo>();
            SceneUsage = new Dictionary<GUID, BuildUsageTagSet>();
            DependencyHash = new Dictionary<GUID, Hash128>();
            DependencyUsageCache = new BuildUsageCache();
        }
    }

    [Serializable]
    internal class ObjectDependencyData : IObjectDependencyData
    {
        public Dictionary<ObjectIdentifier, List<ObjectIdentifier>> ObjectDependencyMap { get; }

        public ObjectDependencyData()
        {
            ObjectDependencyMap = new Dictionary<ObjectIdentifier, List<ObjectIdentifier>>();
        }
    }
}
