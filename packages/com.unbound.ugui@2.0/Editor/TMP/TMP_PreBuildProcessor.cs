// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace TMPro
{
    public partial class TMP_PreBuildProcessor : global::UnityEditor.Build.IPreprocessBuildWithReport
    {
        public int callbackOrder { get { return default(int); } }
        public TMP_PreBuildProcessor() { }
        public void OnPreprocessBuild(global::UnityEditor.Build.Reporting.BuildReport report) {  }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
