#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace AutoGroupGenerator
{
    [UnityEngine.CreateAssetMenuAttribute(menuName = "Addressables/Auto Group Generator/Rules/Input Rules/AssetSelectionInputRule")]
    [System.Serializable]
    public partial class AssetSelectionInputRule : AutoGroupGenerator.InputRule
    {
        [System.SerializableAttribute]
        internal partial class StringArrayWrapper
        {
            [UnityEngine.SerializeField]
            internal System.Collections.Generic.List<System.String> items;
        }

        public System.Boolean m_IncludeCurrentAddressables;
        public System.Collections.Generic.List<UnityEngine.TextAsset> m_JsonAssetLists;
        public System.Collections.Generic.List<UnityEngine.Object> m_SelectedAssets;
        public AssetSelectionInputRule() {  }
        public override System.Collections.Generic.HashSet<System.String> GetIncludedAssets() { return default; }
    }
}
