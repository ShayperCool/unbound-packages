// Clean-room Unbound Universal RP (17.0) ShaderGraph metadata.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

using UnityEngine;

namespace UnityEditor.Rendering.Universal.ShaderGraph
{
    [global::System.Serializable]
    internal sealed partial class UniversalMetadata : ScriptableObject
    {
        [global::UnityEngine.SerializeField]
        private global::Unity.Rendering.Universal.ShaderUtils.ShaderID m_ShaderID;
        [global::UnityEngine.SerializeField]
        private bool m_AllowMaterialOverride;
        [global::UnityEngine.SerializeField]
        private global::UnityEditor.Rendering.Universal.ShaderGraph.SurfaceType m_SurfaceType;
        [global::UnityEngine.SerializeField]
        private global::UnityEditor.Rendering.Universal.ShaderGraph.AlphaMode m_AlphaMode;
        [global::UnityEngine.SerializeField]
        private bool m_CastShadows;
        [global::UnityEngine.SerializeField]
        private bool m_HasVertexModificationInMotionVector;
        [global::UnityEngine.SerializeField]
        private bool m_IsVFXCompatible;

        public global::Unity.Rendering.Universal.ShaderUtils.ShaderID shaderID
        {
            get => m_ShaderID;
            set => m_ShaderID = value;
        }

        public bool allowMaterialOverride
        {
            get => m_AllowMaterialOverride;
            set => m_AllowMaterialOverride = value;
        }

        public global::UnityEditor.Rendering.Universal.ShaderGraph.SurfaceType surfaceType
        {
            get => m_SurfaceType;
            set => m_SurfaceType = value;
        }

        public global::UnityEditor.Rendering.Universal.ShaderGraph.AlphaMode alphaMode
        {
            get => m_AlphaMode;
            set => m_AlphaMode = value;
        }

        public bool castShadows
        {
            get => m_CastShadows;
            set => m_CastShadows = value;
        }

        public bool hasVertexModificationInMotionVector
        {
            get => m_HasVertexModificationInMotionVector;
            set => m_HasVertexModificationInMotionVector = value;
        }

        public bool isVFXCompatible
        {
            get => m_IsVFXCompatible;
            set => m_IsVFXCompatible = value;
        }
    }
}
