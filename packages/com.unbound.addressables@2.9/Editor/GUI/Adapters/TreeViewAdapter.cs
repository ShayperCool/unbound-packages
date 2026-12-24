#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace UnityEditor.AddressableAssets.GUI.Adapters
{
    public abstract partial class TreeViewAdapter : UnityEditor.IMGUI.Controls.TreeView
    {
        public TreeViewAdapter(UnityEditor.AddressableAssets.GUI.Adapters.TreeViewStateAdapter state) : base(new UnityEditor.IMGUI.Controls.TreeViewState()) {  }
        public TreeViewAdapter(UnityEditor.AddressableAssets.GUI.Adapters.TreeViewStateAdapter state, UnityEditor.IMGUI.Controls.MultiColumnHeader multiColumnHeader) : base(new UnityEditor.IMGUI.Controls.TreeViewState()) {  }
        protected abstract UnityEditor.AddressableAssets.GUI.Adapters.TreeViewItemAdapter BuildRootAdapter();
        protected override UnityEditor.IMGUI.Controls.TreeViewItem BuildRoot() { return default; }
        protected virtual System.Collections.Generic.IList<UnityEditor.AddressableAssets.GUI.Adapters.TreeViewItemAdapter> BuildRowsAdapter(UnityEditor.AddressableAssets.GUI.Adapters.TreeViewItemAdapter root) { return default; }
        protected override System.Collections.Generic.IList<UnityEditor.IMGUI.Controls.TreeViewItem> BuildRows(UnityEditor.IMGUI.Controls.TreeViewItem root) { return default; }
        protected virtual System.Boolean CanBeParentAdapter(UnityEditor.AddressableAssets.GUI.Adapters.TreeViewItemAdapter item) { return default; }
        protected override System.Boolean CanBeParent(UnityEditor.IMGUI.Controls.TreeViewItem item) { return default; }
        protected virtual System.Boolean CanMultiSelect(UnityEditor.AddressableAssets.GUI.Adapters.TreeViewItemAdapter item) { return default; }
        protected override System.Boolean CanMultiSelect(UnityEditor.IMGUI.Controls.TreeViewItem item) { return default; }
        protected virtual System.Boolean CanRenameAdapter(UnityEditor.AddressableAssets.GUI.Adapters.TreeViewItemAdapter item) { return default; }
        protected override System.Boolean CanRename(UnityEditor.IMGUI.Controls.TreeViewItem item) { return default; }
        protected virtual System.Boolean DoesItemMatchSearch(UnityEditor.AddressableAssets.GUI.Adapters.TreeViewItemAdapter item, System.String search) { return default; }
        protected override System.Boolean DoesItemMatchSearch(UnityEditor.IMGUI.Controls.TreeViewItem item, System.String search) { return default; }
        protected override void RenameEnded(UnityEditor.IMGUI.Controls.TreeView.RenameEndedArgs args) {  }
    }
}
