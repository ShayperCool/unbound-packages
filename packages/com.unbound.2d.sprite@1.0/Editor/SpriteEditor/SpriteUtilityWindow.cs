#if UNITY_EDITOR
using UnityEngine;

namespace UnityEditor.U2D.Sprites
{
    internal class SpriteUtilityWindow : EditorWindow
    {
        [SerializeField]
        protected bool m_ShowAlpha = false;

        [SerializeField]
        protected float m_MipLevel = 0f;

        [SerializeField]
        protected float m_Zoom = -1f;

        [SerializeField]
        protected Vector2 m_ScrollPosition = Vector2.zero;

        protected Texture2D m_Texture;
        protected Rect m_TextureViewRect;
        protected Rect m_TextureRect;

        protected virtual void DoTextureGUI()
        {
            if (m_Texture != null && Event.current != null && Event.current.type == EventType.Repaint)
            {
                if (m_ShowAlpha)
                    EditorGUI.DrawTextureAlpha(m_TextureRect, m_Texture);
                else
                    EditorGUI.DrawTextureTransparent(m_TextureRect, m_Texture);
            }
        }

        protected void ResetZoomAndScrollInternal()
        {
            m_Zoom = -1f;
            m_ScrollPosition = Vector2.zero;
        }
    }
}
#endif
