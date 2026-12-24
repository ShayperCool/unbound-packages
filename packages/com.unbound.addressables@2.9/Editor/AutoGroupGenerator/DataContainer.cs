#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace AutoGroupGenerator
{
    public partial class DataContainer
    {
        public System.Boolean AssetEditingInProgress;
        public AutoGroupGenerator.DependencyGraph DependencyGraph;
        public System.Collections.Generic.HashSet<AutoGroupGenerator.AssetNode> ExcludedAssets;
        public System.Collections.Generic.Dictionary<System.String, AutoGroupGenerator.GroupLayout> GroupLayout;
        public System.Collections.Generic.HashSet<System.String> InputAssets;
        public AutoGroupGenerator.Logger Logger;
        public AutoGroupGenerator.AutoGroupGeneratorSettings Settings;
        public System.String SettingsFilePath;
        public System.Collections.Generic.Dictionary<System.Int32, AutoGroupGenerator.Subgraph> Subgraphs;
        public DataContainer() {  }
    }
}
