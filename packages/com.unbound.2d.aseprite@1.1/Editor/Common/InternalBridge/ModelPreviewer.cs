#if UNITY_EDITOR
using System;
using UnityEngine;

namespace UnityEditor.U2D.Aseprite.Common
{
    internal class ModelPreviewer : IDisposable
    {
        private PreviewRenderUtility m_PreviewUtility;
        private GameObject m_PreviewInstance;

        public ModelPreviewer(GameObject prefab)
        {
            if (prefab != null)
            {
                m_PreviewUtility = new PreviewRenderUtility();
                m_PreviewInstance = UnityEngine.Object.Instantiate(prefab);
                m_PreviewInstance.hideFlags = HideFlags.HideAndDontSave;
                m_PreviewUtility.AddSingleGO(m_PreviewInstance);
            }
        }

        public void DrawPreview(Rect r, GUIStyle background)
        {
            if (m_PreviewUtility == null || Event.current == null || Event.current.type != EventType.Repaint)
                return;

            m_PreviewUtility.BeginPreview(r, background);
            m_PreviewUtility.Render();
            Texture result = m_PreviewUtility.EndPreview();
            if (result != null)
                GUI.DrawTexture(r, result, ScaleMode.StretchToFill, false);
        }

        public void Dispose()
        {
            if (m_PreviewInstance != null)
            {
                UnityEngine.Object.DestroyImmediate(m_PreviewInstance);
                m_PreviewInstance = null;
            }
            if (m_PreviewUtility != null)
            {
                m_PreviewUtility.Cleanup();
                m_PreviewUtility = null;
            }
        }
    }
}
#endif
