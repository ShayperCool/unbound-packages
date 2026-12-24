#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace UnityEditor.AddressableAssets.GUI
{
    [System.Serializable]
    public partial class LabelWindow : UnityEditor.EditorWindow
    {
        [UnityEngine.SerializeField]
        internal UnityEditor.AddressableAssets.Settings.AddressableAssetSettings m_Settings;
        public LabelWindow() {  }
        public void Intialize(UnityEditor.AddressableAssets.Settings.AddressableAssetSettings settings) {  }
    }
}
