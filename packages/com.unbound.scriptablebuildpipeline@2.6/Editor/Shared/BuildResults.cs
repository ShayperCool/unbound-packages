using System;
using System.Collections.Generic;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEditor.Build.Player;
using UnityEngine;
using UnityEngine.Build.Pipeline;

namespace UnityEditor.Build.Pipeline
{
    [Serializable]
    public class SerializedFileMetaData
    {
        public Hash128 RawFileHash;
        public Hash128 ContentHash;
    }

    [Serializable]
    public class BuildResults : IBuildResults
    {
        public ScriptCompilationResult ScriptResults { get; set; }
        public Dictionary<string, WriteResult> WriteResults { get; }
        public Dictionary<GUID, AssetResultData> AssetResults { get; }
        public Dictionary<string, SerializedFileMetaData> WriteResultsMetaData { get; }

        public BuildResults()
        {
            WriteResults = new Dictionary<string, WriteResult>();
            AssetResults = new Dictionary<GUID, AssetResultData>();
            WriteResultsMetaData = new Dictionary<string, SerializedFileMetaData>();
        }
    }

    [Serializable]
    public class BundleBuildResults : IBundleBuildResults
    {
        public ScriptCompilationResult ScriptResults { get; set; }
        public Dictionary<string, WriteResult> WriteResults { get; }
        public Dictionary<GUID, AssetResultData> AssetResults { get; }
        public Dictionary<string, SerializedFileMetaData> WriteResultsMetaData { get; }
        public Dictionary<string, BundleDetails> BundleInfos { get; }

        public BundleBuildResults()
        {
            WriteResults = new Dictionary<string, WriteResult>();
            AssetResults = new Dictionary<GUID, AssetResultData>();
            WriteResultsMetaData = new Dictionary<string, SerializedFileMetaData>();
            BundleInfos = new Dictionary<string, BundleDetails>();
        }
    }
}
