using UnityEditor.Build.Content;
using UnityEngine;

namespace UnityEditor.Build.Pipeline.Interfaces
{
    public interface IWriteOperation
    {
        WriteCommand Command { get; set; }
        Hash128 DependencyHash { get; set; }
        BuildReferenceMap ReferenceMap { get; set; }
        BuildUsageTagSet UsageSet { get; set; }

        Hash128 GetHash128();
        Hash128 GetHash128(IBuildLogger log);
        WriteResult Write(string outputFolder, BuildSettings settings, BuildUsageTagGlobal globalUsage);
    }
}
