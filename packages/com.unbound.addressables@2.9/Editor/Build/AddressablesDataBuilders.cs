#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
using System;

namespace UnityEditor.AddressableAssets.Build
{
    public partial class AddressableAssetBuildResult : IDataBuilderResult
    {
        public double Duration { get; set; }
        public string Error { get; set; }
        public FileRegistry FileRegistry { get; set; }
        public int LocationCount { get; set; }
        public string OutputPath { get; set; }

        public AddressableAssetBuildResult()
        {
            FileRegistry = new FileRegistry();
        }

        public static TResult CreateResult<TResult>() where TResult : IDataBuilderResult
        {
            return CreateResult<TResult>(string.Empty, 0, string.Empty);
        }

        public static TResult CreateResult<TResult>(string settingsPath, int locCount, string err = "") where TResult : IDataBuilderResult
        {
            var result = Activator.CreateInstance<TResult>();
            result.OutputPath = settingsPath ?? string.Empty;
            result.LocationCount = locCount;
            result.Error = err ?? string.Empty;
            if (result.FileRegistry == null)
                result.FileRegistry = new FileRegistry();
            return result;
        }
    }
}
