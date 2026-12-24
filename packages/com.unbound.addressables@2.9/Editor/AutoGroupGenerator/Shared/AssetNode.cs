#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace AutoGroupGenerator
{
    [System.SerializableAttribute]
    public partial class AssetNode : System.IEquatable<AutoGroupGenerator.AssetNode>
    {
        [System.NonSerialized]
        public readonly UnityEditor.GUID Guid;
        public System.String AssetPath { get; }
        public System.String FileName { get; }
        public AssetNode(UnityEditor.GUID guid) {  }
        public System.Boolean Equals(AutoGroupGenerator.AssetNode other) { return default; }
        public override System.Boolean Equals(System.Object obj) { return default; }
        public static AutoGroupGenerator.AssetNode FromAssetPath(System.String assetPath) { return default; }
        public static AutoGroupGenerator.AssetNode FromGuidString(System.String guidString) { return default; }
        public static AutoGroupGenerator.AssetNode FromString(System.String value) { return default; }
        public override System.Int32 GetHashCode() { return default; }
        public override System.String ToString() { return default; }
    }
}
