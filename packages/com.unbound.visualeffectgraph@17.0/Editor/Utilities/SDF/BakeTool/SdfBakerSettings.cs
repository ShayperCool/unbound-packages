namespace UnityEditor.VFX.SDF
{
    [global::System.Serializable]
    internal partial class SdfBakerSettings
    {
        [global::UnityEngine.SerializeField] internal int m_MaxResolution = 64;
        [global::UnityEngine.SerializeField] internal global::UnityEngine.Vector3 m_BoxCenter;
        [global::UnityEngine.SerializeField] internal global::UnityEngine.Vector3 m_BoxSizeReference;
        [global::UnityEngine.SerializeField] internal global::UnityEngine.Vector3Int m_FitPaddingVoxel;
        [global::UnityEngine.SerializeField] internal int m_SignPassesCount = 1;
        [global::UnityEngine.SerializeField] internal float m_InOutThreshold = 0.5f;
        [global::UnityEngine.SerializeField] internal float m_SurfaceOffset = 0.0f;
        [global::UnityEngine.SerializeField] internal global::UnityEditor.VFX.SDF.ModelSource m_ModelSource = (global::UnityEditor.VFX.SDF.ModelSource)0;
        [global::UnityEngine.SerializeField] internal global::UnityEngine.Mesh m_SelectedMesh;
        [global::UnityEngine.SerializeField] internal global::UnityEngine.GameObject m_MeshPrefab;
        [global::UnityEngine.SerializeField] internal global::UnityEngine.Mesh m_Mesh;
        [global::UnityEngine.SerializeField] internal bool m_LiftSizeLimit;
        [global::UnityEngine.SerializeField] internal global::UnityEditor.VFX.SDF.PreviewChoice m_PreviewObject = (global::UnityEditor.VFX.SDF.PreviewChoice)3;
    }
}
