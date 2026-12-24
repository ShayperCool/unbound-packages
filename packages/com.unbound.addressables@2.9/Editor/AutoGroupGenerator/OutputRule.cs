#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace AutoGroupGenerator
{
    [System.Serializable]
    public abstract partial class OutputRule : UnityEngine.ScriptableObject
    {
        protected AutoGroupGenerator.DataContainer m_DataContainer;
        protected System.Collections.Generic.List<AutoGroupGenerator.GroupLayout> m_Selection;
        [UnityEngine.SerializeField]
        protected UnityEditor.AddressableAssets.Settings.AddressableAssetGroupTemplate m_Template;
        protected void ApplyTemplate(System.Collections.Generic.List<AutoGroupGenerator.GroupLayout> groupLayouts) {  }
        protected abstract System.Boolean DoesMatchSelectionCriteria(AutoGroupGenerator.GroupLayout groupLayout);
        public virtual void Initialize(AutoGroupGenerator.DataContainer dataContainer) {  }
        protected void Merge(System.Collections.Generic.List<AutoGroupGenerator.GroupLayout> groupLayouts, System.String mergedGroupName = null) {  }
        public virtual void Refine() {  }
        protected void Rename(AutoGroupGenerator.GroupLayout groupLayout, System.String newName) {  }
        public virtual void Select() {  }
        public virtual void UnInit() {  }
    }
}
