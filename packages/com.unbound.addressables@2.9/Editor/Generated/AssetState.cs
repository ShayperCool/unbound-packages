#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace UnityEditor.AddressableAssets.Build
{
    [System.SerializableAttribute]
    public partial struct AssetState : System.IEquatable<UnityEditor.AddressableAssets.Build.AssetState>
    {
        [System.NonSerialized]
        public UnityEditor.GUID guid;
        public UnityEngine.Hash128 hash;
        public System.Boolean Equals(UnityEditor.AddressableAssets.Build.AssetState other) { return default; }
    }
}
