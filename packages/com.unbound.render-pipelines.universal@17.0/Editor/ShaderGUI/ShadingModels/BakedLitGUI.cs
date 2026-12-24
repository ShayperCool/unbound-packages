// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEditor.Rendering.Universal.ShaderGUI
{
    public static partial class BakedLitGUI
    {
        public static void Inputs(global::UnityEditor.Rendering.Universal.ShaderGUI.BakedLitGUI.BakedLitProperties properties, global::UnityEditor.MaterialEditor materialEditor) {  }

        public partial struct BakedLitProperties
        {
            public global::UnityEditor.MaterialProperty bumpMapProp;
            public BakedLitProperties(global::UnityEditor.MaterialProperty[] properties) { this = default;  }
        }
    }

}
