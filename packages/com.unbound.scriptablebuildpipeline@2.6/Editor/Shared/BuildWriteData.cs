using System;
using System.Collections.Generic;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline.Interfaces;

namespace UnityEditor.Build.Pipeline
{
    [Serializable]
    public class BuildWriteData : IWriteData
    {
        public Dictionary<GUID, List<string>> AssetToFiles { get; }
        public Dictionary<string, List<ObjectIdentifier>> FileToObjects { get; }
        public List<IWriteOperation> WriteOperations { get; }

        public BuildWriteData()
        {
            AssetToFiles = new Dictionary<GUID, List<string>>();
            FileToObjects = new Dictionary<string, List<ObjectIdentifier>>();
            WriteOperations = new List<IWriteOperation>();
        }
    }

    [Serializable]
    public class BundleWriteData : IBundleWriteData
    {
        public Dictionary<GUID, List<string>> AssetToFiles { get; }
        public Dictionary<string, List<ObjectIdentifier>> FileToObjects { get; }
        public Dictionary<string, string> FileToBundle { get; }
        public Dictionary<string, BuildReferenceMap> FileToReferenceMap { get; }
        public Dictionary<string, BuildUsageTagSet> FileToUsageSet { get; }
        public List<IWriteOperation> WriteOperations { get; }

        public BundleWriteData()
        {
            AssetToFiles = new Dictionary<GUID, List<string>>();
            FileToObjects = new Dictionary<string, List<ObjectIdentifier>>();
            FileToBundle = new Dictionary<string, string>();
            FileToReferenceMap = new Dictionary<string, BuildReferenceMap>();
            FileToUsageSet = new Dictionary<string, BuildUsageTagSet>();
            WriteOperations = new List<IWriteOperation>();
        }
    }
}
