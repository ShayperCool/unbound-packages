#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace AutoGroupGenerator
{
    [System.SerializableAttribute]
    public partial class GroupLayout : AutoGroupGenerator.Subgraph
    {
        public System.String Name;
        public System.String TemplateName;
        public System.Boolean IsShared { get; }
        public GroupLayout() {  }
    }
}
