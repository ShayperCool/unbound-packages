#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace AutoGroupGenerator
{
    [System.Serializable]
    public abstract partial class ExclusionRule : UnityEngine.ScriptableObject
    {
        protected AutoGroupGenerator.DataContainer m_DataContainer;
        public virtual void Initialize(AutoGroupGenerator.DataContainer dataContainer) {  }
        public abstract System.Boolean ShouldIgnoreNode(AutoGroupGenerator.AssetNode node);
        public virtual void UnInitialize() {  }
    }
}
