namespace UnityEngine.VFX
{
    internal class VFXRuntimeResources : ScriptableObject
    {
        [SerializeField] private ComputeShader m_SDFRayMapCS;
        [SerializeField] private ComputeShader m_SDFNormalsCS;
        [SerializeField] private Shader m_SDFRayMapShader;

        internal ComputeShader sdfRayMapCS { get => m_SDFRayMapCS; set => m_SDFRayMapCS = value; }
        internal ComputeShader sdfNormalsCS { get => m_SDFNormalsCS; set => m_SDFNormalsCS = value; }
        internal Shader sdfRayMapShader { get => m_SDFRayMapShader; set => m_SDFRayMapShader = value; }

        private static VFXRuntimeResources s_RuntimeResources;

        public static VFXRuntimeResources runtimeResources
        {
            get
            {
                if (s_RuntimeResources == null)
                {
#if UNITY_EDITOR
                    s_RuntimeResources = UnityEditor.AssetDatabase.LoadAssetAtPath<VFXRuntimeResources>(
                        "Packages/com.unity.visualeffectgraph/Runtime/Utilities/RuntimeResources.asset");
#endif
                    if (s_RuntimeResources == null)
                    {
                        var loaded = Resources.FindObjectsOfTypeAll<VFXRuntimeResources>();
                        if (loaded != null && loaded.Length > 0)
                            s_RuntimeResources = loaded[0];
                    }
                    if (s_RuntimeResources == null)
                    {
                        s_RuntimeResources = Resources.Load<VFXRuntimeResources>("VFXRuntimeResources");
                    }
                }
                return s_RuntimeResources;
            }
        }
    }
}
