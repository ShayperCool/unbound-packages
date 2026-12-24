#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace AutoGroupGenerator
{
    public partial class DependencyGraph : AutoGroupGenerator.Graph<AutoGroupGenerator.AssetNode>
    {
        [System.SerializableAttribute]
        public partial class SerializableKeyValue
        {
            public System.String Key;
            public System.Int32 Value;
            public SerializableKeyValue() {  }
        }

        [System.SerializableAttribute]
        public partial class SerializedData
        {
            public AutoGroupGenerator.Graph<System.Int32>.SerializableData Graph;
            public System.Collections.Generic.List<AutoGroupGenerator.DependencyGraph.SerializableKeyValue> IndexEntries;
            public SerializedData() {  }
        }

        public DependencyGraph() {  }
        public DependencyGraph(AutoGroupGenerator.Graph<AutoGroupGenerator.AssetNode> graph) {  }
        public void AddEdge(System.String pathA, System.String pathB) {  }
        public void AddNode(System.String path) {  }
        public System.Int32 CountOutgoingEdges(AutoGroupGenerator.AssetNode node) { return default; }
        public static AutoGroupGenerator.DependencyGraph Deserialize(AutoGroupGenerator.DependencyGraph.SerializedData serializedData) { return default; }
        public AutoGroupGenerator.DependencyGraph.SerializedData Serialize() { return default; }
    }
}
