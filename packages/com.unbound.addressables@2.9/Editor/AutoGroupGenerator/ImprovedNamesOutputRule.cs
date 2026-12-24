#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace AutoGroupGenerator
{
    [UnityEngine.CreateAssetMenuAttribute(menuName = "Addressables/Auto Group Generator/Rules/Output Rules/ImprovedNamesOutputRule")]
    [System.Serializable]
    public partial class ImprovedNamesOutputRule : AutoGroupGenerator.OutputRule
    {
        public ImprovedNamesOutputRule() {  }
        protected override System.Boolean DoesMatchSelectionCriteria(AutoGroupGenerator.GroupLayout groupLayout) { return default; }
        public override void Refine() {  }
    }
}
