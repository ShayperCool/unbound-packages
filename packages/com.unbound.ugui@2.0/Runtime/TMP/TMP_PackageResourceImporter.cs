// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
#if UNITY_EDITOR
namespace TMPro
{
    public partial class TMP_PackageResourceImporterWindow : global::UnityEditor.EditorWindow
    {
        [global::UnityEngine.SerializeField]
        private global::TMPro.TMP_PackageResourceImporter m_ResourceImporter;
        public TMP_PackageResourceImporterWindow() { }
        public static void ShowPackageImporterWindow() {  }
    }
}
#endif
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
