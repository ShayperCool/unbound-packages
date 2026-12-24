#if UNITY_EDITOR
using UnityEngine;

namespace UnityEditor.U2D.Aseprite
{
    internal class ExportAssetsPopup : EditorWindow
    {
        private string m_SourceAssetPath;

        public static void Open(string assetPath)
        {
            var win = GetWindow<ExportAssetsPopup>(utility: true, title: "Export Animation Assets");
            win.m_SourceAssetPath = assetPath;
            win.minSize = new Vector2(320f, 180f);
            win.Show();
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Source Asset", m_SourceAssetPath ?? string.Empty);
            if (GUILayout.Button("Close"))
                Close();
        }
    }
}
#endif
