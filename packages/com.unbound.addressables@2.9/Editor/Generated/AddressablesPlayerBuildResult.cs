#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
using System;
using System.Collections.Generic;
using UnityEditor.AddressableAssets.Settings;

namespace UnityEditor.AddressableAssets.Build
{
    public partial class AddressablesPlayerBuildResult : AddressableAssetBuildResult
    {
        [Serializable]
        public partial class BundleBuildResult
        {
            public uint Crc;
            public string FilePath;
            public string Hash;
            public string InternalBundleName;
            public AddressableAssetGroup SourceAssetGroup;

            public BundleBuildResult()
            {
            }
        }

        public List<BundleBuildResult> AssetBundleBuildResults { get; internal set; } = new List<BundleBuildResult>();
        public string ContentStateFilePath { get; internal set; }
        public bool IsUpdateContentBuild { get; set; }
        public string RemoteCatalogHashFilePath { get; internal set; }
        public string RemoteCatalogJsonFilePath { get; internal set; }

        public AddressablesPlayerBuildResult()
        {
            AssetBundleBuildResults = new List<BundleBuildResult>();
        }
    }
}
