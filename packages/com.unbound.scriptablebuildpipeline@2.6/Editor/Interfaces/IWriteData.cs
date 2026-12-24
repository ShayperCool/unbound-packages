using System.Collections.Generic;
using UnityEditor.Build.Content;

namespace UnityEditor.Build.Pipeline.Interfaces
{
    public interface IWriteData : IContextObject
    {
        Dictionary<GUID, List<string>> AssetToFiles { get; }
        Dictionary<string, List<ObjectIdentifier>> FileToObjects { get; }
        List<IWriteOperation> WriteOperations { get; }
    }

    public interface IBundleWriteData : IWriteData
    {
        Dictionary<string, string> FileToBundle { get; }
        Dictionary<string, BuildReferenceMap> FileToReferenceMap { get; }
        Dictionary<string, BuildUsageTagSet> FileToUsageSet { get; }
    }
}
