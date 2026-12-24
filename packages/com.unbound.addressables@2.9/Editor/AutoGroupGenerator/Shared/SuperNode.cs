#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace AutoGroupGenerator
{
    [System.SerializableAttribute]
    public partial class SuperNode : System.IEquatable<AutoGroupGenerator.SuperNode>
    {
        public System.Collections.Generic.IReadOnlyCollection<AutoGroupGenerator.AssetNode> Nodes { get; }
        public SuperNode(System.Collections.Generic.IEnumerable<AutoGroupGenerator.AssetNode> nodes) {  }
        public System.Boolean Contains(AutoGroupGenerator.AssetNode node) { return default; }
        public System.Boolean Equals(AutoGroupGenerator.SuperNode other) { return default; }
        public override System.Boolean Equals(System.Object obj) { return default; }
        public static AutoGroupGenerator.SuperNode FromSingle(AutoGroupGenerator.AssetNode node) { return default; }
        public override System.Int32 GetHashCode() { return default; }
        public override System.String ToString() { return default; }
    }
}
