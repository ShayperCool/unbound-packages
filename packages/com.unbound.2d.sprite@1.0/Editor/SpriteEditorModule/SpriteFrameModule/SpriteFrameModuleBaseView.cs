#if UNITY_EDITOR
using UnityEngine;

namespace UnityEditor.U2D.Sprites
{
    internal abstract partial class SpriteFrameModuleBase
    {
        public override void DoMainGUI()
        {
            DrawSpriteRectGizmos();
        }

        public override void DoPostGUI()
        {
        }

        public override void DoToolbarGUI(Rect drawArea)
        {
        }

        protected void DrawSpriteRectGizmos()
        {
            if (m_RectsCache == null || Event.current == null || Event.current.type != EventType.Repaint)
                return;

            SpriteRect selected = spriteEditor?.selectedSpriteRect;
            var rects = m_RectsCache.spriteRects;
            for (int i = 0; i < rects.Count; i++)
            {
                SpriteRect sr = rects[i];
                if (sr == null)
                    continue;
                Color c = ReferenceEquals(sr, selected) ? new Color(0.25f, 0.7f, 1f, 1f) : new Color(1f, 1f, 1f, 0.7f);
                SpriteEditorHandles.DrawRect(sr.rect, c);
            }
        }
    }
}
#endif
