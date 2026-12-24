#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace AutoGroupGenerator
{
    [System.SerializableAttribute]
    public partial class Graph<T> where T : System.IEquatable<T>
    {
        [System.SerializableAttribute]
        public partial class SerializableData
        {
            public System.Collections.Generic.List<AutoGroupGenerator.Graph<T>.SerializableNode> Nodes;
            public SerializableData() {  }
        }

        [System.SerializableAttribute]
        public partial class SerializableNode
        {
            [System.NonSerialized]
            public System.Collections.Generic.List<T> Neighbors;
            [System.NonSerialized]
            public T Node;
            public SerializableNode() {  }
        }

        protected System.Collections.Generic.Dictionary<T, System.Collections.Generic.List<T>> _adjacencyList;
        public System.Int32 NodeCount { get; }
        public Graph() {  }
        public virtual void AddEdge(T fromNode, T toNode) {  }
        public virtual void AddNode(T node) {  }
        public void BreadthFirstSearch(T startNode, System.Action<T> onVisit) {  }
        public AutoGroupGenerator.Graph<AutoGroupGenerator.SuperNode> CollapseToSCCs() { return default; }
        public AutoGroupGenerator.Graph<TResult> ConvertNodeType<TResult>(System.Func<T, TResult> converter) where TResult : System.IEquatable<TResult> { return default; }
        public System.Collections.Generic.List<System.Collections.Generic.List<T>> DepthFirstSearchForAllPaths(T startNode, System.Predicate<T> endNodeCondition) { return default; }
        public System.Collections.Generic.List<System.Collections.Generic.List<T>> DepthFirstSearchForAllPaths(T startNode, T endNode) { return default; }
        public void DepthFirstSearchIterative(T startNode, System.Collections.Generic.HashSet<T> visited, System.Action<T> onVisit) {  }
        public void DepthFirstSearch(T startNode, System.Action<T> onVisit) {  }
        public System.Collections.Generic.List<System.Collections.Generic.List<T>> FindAllPathsToLeafNodes(T startNode) { return default; }
        public System.Collections.Generic.HashSet<T> FindLeafNodes(T node) { return default; }
        public void FindPathAndLeaves(T node, out System.Collections.Generic.HashSet<T> path, out System.Collections.Generic.HashSet<T> leaves) { path = default; leaves = default; }
        public System.Collections.Generic.HashSet<T> FindPathConeToLeaves(T node) { return default; }
        public static AutoGroupGenerator.Graph<T> FromSerializableData(AutoGroupGenerator.Graph<T>.SerializableData data) { return default; }
        public System.Collections.Generic.List<T> GetAllNodes() { return default; }
        public static System.Collections.Generic.List<System.Collections.Generic.List<T>> GetConnectedComponentsOfUndirectedGraph(AutoGroupGenerator.Graph<T> undirectedGraph) { return default; }
        public System.Collections.Generic.List<T> GetNeighbors(T node) { return default; }
        public AutoGroupGenerator.Graph<T> GetSubgraph(System.Collections.Generic.List<T> subgraphNodes) { return default; }
        public AutoGroupGenerator.Graph<T> GetTransposedGraph() { return default; }
        public static void RemoveNodeFromUndirectedGraph(AutoGroupGenerator.Graph<T> undirectedGraph, T targetNode) {  }
        public AutoGroupGenerator.Graph<T>.SerializableData ToSerializableData() { return default; }
        public static AutoGroupGenerator.Graph<T> ToUndirected(AutoGroupGenerator.Graph<T> directedGraph) { return default; }
    }
}
