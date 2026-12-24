#if SHADERGRAPH_INSTALLED
using UnityEditor.ShaderGraph;

namespace UnityEditor.Rendering.Universal.ShaderGraph
{
    internal static class UniversalFields
    {
        public static readonly FieldDescriptor NormalDropOffOS = new FieldDescriptor("NormalDropOff", "NormalDropOffOS", "");
        public static readonly FieldDescriptor NormalDropOffTS = new FieldDescriptor("NormalDropOff", "NormalDropOffTS", "");
        public static readonly FieldDescriptor NormalDropOffWS = new FieldDescriptor("NormalDropOff", "NormalDropOffWS", "");
    }
}
#endif
