// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    public partial class UniversalRenderPipelineEditorResources : global::UnityEngine.ScriptableObject
    {
        public global::UnityEngine.Rendering.Universal.UniversalRenderPipelineEditorResources.MaterialResources materials;
        public global::UnityEngine.Rendering.Universal.UniversalRenderPipelineEditorResources.ShaderResources shaders;
        public UniversalRenderPipelineEditorResources() {  }

        [global::System.Serializable]
        public sealed partial class MaterialResources
        {
            public global::UnityEngine.Material decal;
            public global::UnityEngine.Material lit;
            public global::UnityEngine.Material particleLit;
            public global::UnityEngine.Material terrainLit;
            public MaterialResources() {  }
        }

        [global::System.Serializable]
        public sealed partial class ShaderResources
        {
            public global::UnityEngine.Shader autodeskInteractiveMaskedPS;
            public global::UnityEngine.Shader autodeskInteractivePS;
            public global::UnityEngine.Shader autodeskInteractiveTransparentPS;
            public global::UnityEngine.Shader defaultSpeedTree7PS;
            public global::UnityEngine.Shader defaultSpeedTree8PS;
            public global::UnityEngine.Shader terrainDetailGrassBillboardPS;
            public global::UnityEngine.Shader terrainDetailGrassPS;
            public global::UnityEngine.Shader terrainDetailLitPS;
            public ShaderResources() {  }
        }
    }

}
