#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace UnityEditor.AddressableAssets.Build.Layout
{
    [System.SerializableAttribute]
    public partial class BuildLayout
    {
        [System.SerializableAttribute]
        public partial class AddressablesEditorData
        {
            public UnityEditor.AddressableAssets.Build.Layout.BuildLayout.Profile ActiveProfile;
            public System.Boolean BuildRemoteCatalog;
            public System.Boolean BundleLocalCatalog;
            public System.Int32 CatalogRequestsTimeout;
            public System.Boolean ContiguousBundles;
            public System.Boolean DisableCatalogUpdateOnStartup;
            public System.Boolean DisableSubAssetRepresentations;
            public System.Boolean EnableJsonCatalog;
            public System.Int32 MaxConcurrentWebRequests;
            public System.String MonoScriptBundleNaming;
            public System.Boolean NonRecursiveBuilding;
            public System.Boolean OptimizeCatalogSize;
            public System.String RemoteCatalogLoadPath;
            public System.String SettingsHash;
            public System.String ShaderBundleNaming;
            public System.Boolean StripUnityVersionFromBundleBuild;
            public System.Boolean UniqueBundleIds;
            public AddressablesEditorData() {  }
        }

        [System.SerializableAttribute]
        public partial class AddressablesRuntimeData
        {
            public System.String CatalogHash;
            public System.Collections.Generic.List<System.String> CatalogLoadPaths;
            public System.Boolean LogResourceManagerExceptions;
            public AddressablesRuntimeData() {  }
        }

        [System.SerializableAttribute]
        public partial class AssetBundleObjectInfo
        {
            public System.UInt64 Size;
            public AssetBundleObjectInfo() {  }
        }

        [System.SerializableAttribute]
        public partial class AssetDuplicationData
        {
            public System.String AssetGuid;
            public System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.Layout.BuildLayout.ObjectDuplicationData> DuplicatedObjects;
            public AssetDuplicationData() {  }
        }

        [System.SerializableAttribute]
        internal partial class BuildLayoutHeader
        {
            [UnityEngine.SerializeField]
            internal UnityEditor.BuildTarget BuildTarget;
            [UnityEngine.SerializeField]
            internal System.String BuildResultHash;
            [UnityEngine.SerializeField]
            internal UnityEditor.AddressableAssets.Build.Layout.BuildType BuildType;
            [UnityEngine.SerializeField]
            internal System.String BuildStartTime;
            [UnityEngine.SerializeField]
            internal System.Double Duration;
            [UnityEngine.SerializeField]
            internal System.String BuildError;
        }

        [System.SerializableAttribute]
        public partial class Bundle
        {
            [System.SerializableAttribute]
            public partial class BundleDependency
            {
                [System.SerializableAttribute]
                public partial struct AssetDependency
                {
                    [UnityEngine.SerializeReference]
                    public UnityEditor.AddressableAssets.Build.Layout.BuildLayout.ExplicitAsset dependencyAsset;
                    [UnityEngine.SerializeReference]
                    public UnityEditor.AddressableAssets.Build.Layout.BuildLayout.ExplicitAsset rootAsset;
                }

                public System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.Layout.BuildLayout.Bundle.BundleDependency.AssetDependency> AssetDependencies;
                [UnityEngine.SerializeReference]
                public UnityEditor.AddressableAssets.Build.Layout.BuildLayout.Bundle DependencyBundle;
                public System.Single Efficiency;
                public System.Single ExpandedEfficiency;
            }

            public System.Int32 AssetCount;
            public UnityEditor.AddressableAssets.Build.Layout.BundleBuildStatus BuildStatus;
            public UnityEditor.AddressableAssets.Build.Layout.BuildLayout.Bundle.BundleDependency[] BundleDependencies;
            public System.UInt32 CRC;
            public System.String Compression;
            [UnityEngine.SerializeReference]
            public System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.Layout.BuildLayout.Bundle> Dependencies;
            public System.UInt64 DependencyFileSize;
            [UnityEngine.SerializeReference]
            public System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.Layout.BuildLayout.Bundle> DependentBundles;
            [UnityEngine.SerializeReference]
            public System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.Layout.BuildLayout.Bundle> ExpandedDependencies;
            public System.UInt64 ExpandedDependencyFileSize;
            public System.UInt64 FileSize;
            [UnityEngine.SerializeReference]
            public System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.Layout.BuildLayout.File> Files;
            [UnityEngine.SerializeReference]
            public UnityEditor.AddressableAssets.Build.Layout.BuildLayout.Group Group;
            public UnityEngine.Hash128 Hash;
            public System.String InternalName;
            public System.String LoadPath;
            public System.String Name;
            public System.String Provider;
            public System.String ResultType;
            public System.UInt64 UncompressedFileSize { get; }
            public Bundle() {  }
        }

        [System.SerializableAttribute]
        public partial class DataFromOtherAsset
        {
            public System.String AssetGuid;
            public System.String AssetPath;
            [UnityEngine.SerializeReference]
            public UnityEditor.AddressableAssets.Build.Layout.BuildLayout.File File;
            public UnityEditor.AddressableAssets.Build.Layout.AssetType MainAssetType;
            public System.Int32 ObjectCount;
            public System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.Layout.BuildLayout.ObjectData> Objects;
            [UnityEngine.SerializeReference]
            public System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.Layout.BuildLayout.ExplicitAsset> ReferencingAssets;
            public System.UInt64 SerializedSize;
            public System.UInt64 StreamedSize;
            public System.Boolean IsScene { get; }
            public DataFromOtherAsset() {  }
        }

        [System.SerializableAttribute]
        public partial class ExplicitAsset
        {
            public System.String AddressableName;
            public UnityEngine.Hash128 AssetHash;
            public System.String AssetPath;
            [UnityEngine.SerializeReference]
            public UnityEditor.AddressableAssets.Build.Layout.BuildLayout.Bundle Bundle;
            [UnityEngine.SerializeReference]
            public System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.Layout.BuildLayout.ExplicitAsset> ExternallyReferencedAssets;
            [UnityEngine.SerializeReference]
            public UnityEditor.AddressableAssets.Build.Layout.BuildLayout.File File;
            public System.String GroupGuid;
            public System.String Guid;
            public System.String InternalId;
            [UnityEngine.SerializeReference]
            public System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.Layout.BuildLayout.ExplicitAsset> InternalReferencedExplicitAssets;
            [UnityEngine.SerializeReference]
            public System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.Layout.BuildLayout.DataFromOtherAsset> InternalReferencedOtherAssets;
            public System.String[] Labels;
            public UnityEditor.AddressableAssets.Build.Layout.AssetType MainAssetType;
            public System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.Layout.BuildLayout.ObjectData> Objects;
            [UnityEngine.SerializeReference]
            public System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.Layout.BuildLayout.ExplicitAsset> ReferencingAssets;
            public System.UInt64 SerializedSize;
            public System.UInt64 StreamedSize;
            public System.Boolean IsScene { get; }
            public ExplicitAsset() {  }
        }

        [System.SerializableAttribute]
        public partial class File
        {
            [UnityEngine.SerializeReference]
            public System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.Layout.BuildLayout.ExplicitAsset> Assets;
            [UnityEngine.SerializeReference]
            public UnityEditor.AddressableAssets.Build.Layout.BuildLayout.Bundle Bundle;
            public UnityEditor.AddressableAssets.Build.Layout.BuildLayout.AssetBundleObjectInfo BundleObjectInfo;
            [UnityEngine.SerializeReference]
            public System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.Layout.BuildLayout.ExplicitAsset> ExternalReferences;
            public System.Int32 MonoScriptCount;
            public System.UInt64 MonoScriptSize;
            public System.String Name;
            [UnityEngine.SerializeReference]
            public System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.Layout.BuildLayout.DataFromOtherAsset> OtherAssets;
            public System.Int32 PreloadInfoSize;
            [UnityEngine.SerializeReference]
            public System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.Layout.BuildLayout.SubFile> SubFiles;
            public System.String WriteResultFilename;
            public System.UInt64 UncompressedSize { get; }
            public File() {  }
        }

        [System.SerializableAttribute]
        public partial class Group
        {
            [UnityEngine.SerializeReference]
            public System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.Layout.BuildLayout.Bundle> Bundles;
            public System.String Guid;
            public System.String Name;
            public System.String PackingMode;
            [UnityEngine.SerializeReference]
            public System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.Layout.BuildLayout.SchemaData> Schemas;
            public Group() {  }
        }

        public partial class LayoutHeader
        {
            public System.String BuildError { get; }
            public System.String BuildResultHash { get; }
            public System.DateTime BuildStart { get; }
            public UnityEditor.BuildTarget BuildTarget { get; }
            public UnityEditor.AddressableAssets.Build.Layout.BuildType BuildType { get; }
            public System.Double Duration { get; }
            public LayoutHeader() {  }
        }

        [System.SerializableAttribute]
        public partial class ObjectData
        {
            public UnityEditor.AddressableAssets.Build.Layout.AssetType AssetType;
            public System.String ComponentName;
            public System.Int64 LocalIdentifierInFile;
            public System.String ObjectName;
            public System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.Layout.BuildLayout.ObjectReference> References;
            public System.UInt64 SerializedSize;
            public System.UInt64 StreamedSize;
            public ObjectData() {  }
        }

        [System.SerializableAttribute]
        public partial class ObjectDuplicationData
        {
            [UnityEngine.SerializeReference]
            public System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.Layout.BuildLayout.File> IncludedInBundleFiles;
            public System.Int64 LocalIdentifierInFile;
            public ObjectDuplicationData() {  }
        }

        [System.SerializableAttribute]
        public partial class ObjectReference
        {
            public System.Int32 AssetId;
            public System.Collections.Generic.List<System.Int32> ObjectIds;
            public ObjectReference() {  }
        }

        [System.SerializableAttribute]
        public partial class Profile
        {
            public System.String Id;
            public System.String Name;
            public UnityEditor.AddressableAssets.Build.Layout.BuildLayout.StringPair[] Values;
            public Profile() {  }
        }

        [System.SerializableAttribute]
        public partial class SchemaData : UnityEngine.ISerializationCallbackReceiver
        {
            public System.String Guid;
            [System.NonSerialized]
            public System.Collections.Generic.List<System.Tuple<System.String, System.String>> KvpDetails;
            public System.String Type;
            [UnityEngine.SerializeField]
            internal UnityEditor.AddressableAssets.Build.Layout.BuildLayout.StringPair[] SchemaDataPairs;
            public SchemaData() {  }
            public void OnAfterDeserialize() {  }
            public void OnBeforeSerialize() {  }
        }

        [System.SerializableAttribute]
        public partial struct StringPair
        {
            public System.String Key;
            public System.String Value;
        }

        [System.SerializableAttribute]
        public partial class SubFile
        {
            public System.Boolean IsSerializedFile;
            public System.String Name;
            public System.UInt64 Size;
            public SubFile() {  }
        }

        public UnityEditor.AddressableAssets.Build.Layout.BuildLayout.AddressablesEditorData AddressablesEditorSettings;
        public UnityEditor.AddressableAssets.Build.Layout.BuildLayout.AddressablesRuntimeData AddressablesRuntimeSettings;
        public System.String BuildError;
        public System.String BuildResultHash;
        public System.String BuildScript;
        public UnityEditor.BuildTarget BuildTarget;
        public UnityEditor.AddressableAssets.Build.Layout.BuildType BuildType;
        [UnityEngine.SerializeReference]
        public System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.Layout.BuildLayout.Bundle> BuiltInBundles;
        [UnityEngine.SerializeReference]
        public UnityEditor.AddressableAssets.Build.Layout.BuildLayout.Group DefaultGroup;
        public System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.Layout.BuildLayout.AssetDuplicationData> DuplicatedAssets;
        public System.Double Duration;
        [UnityEngine.SerializeReference]
        public System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.Layout.BuildLayout.Group> Groups;
        public System.String LocalCatalogBuildPath;
        public System.String PackageVersion;
        public System.String PlayerBuildVersion;
        public System.String RemoteCatalogBuildPath;
        public System.String UnityVersion;
        [UnityEngine.SerializeField]
        internal System.String BuildStartTime;
        public System.DateTime BuildStart { get; set; }
        public UnityEditor.AddressableAssets.Build.Layout.BuildLayout.LayoutHeader Header { get; }
        public BuildLayout() {  }
        public void Close() {  }
        public static UnityEditor.AddressableAssets.Build.Layout.BuildLayout Open(System.String path, System.Boolean readHeader = true, System.Boolean readFullFile = false) { return default; }
        public System.Boolean ReadFull() { return default; }
        public System.Boolean ReadHeader(System.Boolean keepFileStreamsActive = false) { return default; }
        public void WriteToFile(System.String destinationPath, System.Boolean prettyPrint) {  }
    }
}
