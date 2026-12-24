// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine.Editor
{
    internal static partial class SampleDependencyImporter
    {

        internal static partial class DomainReloadProcessor
        {

            [System.Serializable]
            internal partial class StringArrayWrapper
            {
                public string[] Data;
            }
        }

        [System.Serializable]
        internal partial class SampleConfiguration
        {
            public string[] SharedAssetDependencies;
            public string[] SharedPackageDependencies;
            public Unity.Cinemachine.Editor.SampleDependencyImporter.SampleConfiguration.SampleEntry[] SampleEntries;

            [System.Serializable]
            internal partial class SampleEntry
            {
                public string Path;
                public string[] AssetDependencies;
                public string[] PackageDependencies;
            }
        }
    }
}
