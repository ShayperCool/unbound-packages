// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    [global::System.Serializable]
    internal partial class UniversalRenderPipelineEditorMaterials : global::UnityEngine.Rendering.IRenderPipelineResources
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Material m_DefaultMaterial;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Material m_DefaultParticleMaterial;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Material m_DefaultLineMaterial;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Material m_DefaultTerrainMaterial;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Material m_DefaultDecalMaterial;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Material m_DefaultSpriteMaterial;
        public int version => 0;

        internal global::UnityEngine.Material defaultMaterial => m_DefaultMaterial;
        internal global::UnityEngine.Material defaultParticleMaterial => m_DefaultParticleMaterial;
        internal global::UnityEngine.Material defaultLineMaterial => m_DefaultLineMaterial;
        internal global::UnityEngine.Material defaultTerrainMaterial => m_DefaultTerrainMaterial;
        internal global::UnityEngine.Material defaultDecalMaterial => m_DefaultDecalMaterial;
        internal global::UnityEngine.Material defaultSpriteMaterial => m_DefaultSpriteMaterial;
    }

}
