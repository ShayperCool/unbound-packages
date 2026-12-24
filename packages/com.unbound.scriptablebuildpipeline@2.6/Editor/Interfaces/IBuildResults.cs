using System;
using System.Collections.Generic;
using UnityEditor.Build.Content;
using UnityEditor.Build.Player;
using UnityEngine;
using UnityEngine.Build.Pipeline;

namespace UnityEditor.Build.Pipeline.Interfaces
{
    public struct AssetResultData
    {
        public GUID Guid;
        public Hash128 Hash;
        public List<ObjectIdentifier> IncludedObjects;
        public List<ObjectIdentifier> ReferencedObjects;
        public Dictionary<ObjectIdentifier, Type[]> ObjectTypes;
    }

    public interface IBuildResults : IContextObject
    {
        Dictionary<GUID, AssetResultData> AssetResults { get; }
        ScriptCompilationResult ScriptResults { get; set; }
        Dictionary<string, WriteResult> WriteResults { get; }
        Dictionary<string, SerializedFileMetaData> WriteResultsMetaData { get; }
    }

    public interface IBundleBuildResults : IBuildResults
    {
        Dictionary<string, BundleDetails> BundleInfos { get; }
    }
}
