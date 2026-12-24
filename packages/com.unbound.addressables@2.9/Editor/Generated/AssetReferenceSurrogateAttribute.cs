#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace UnityEditor.AddressableAssets.GUI
{
    [System.AttributeUsageAttribute((System.AttributeTargets)4)]
    public partial class AssetReferenceSurrogateAttribute : System.Attribute
    {
        public System.Type TargetType;
        public AssetReferenceSurrogateAttribute(System.Type type) {  }
    }
}
