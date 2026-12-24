#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.U2D.Sprites
{
    [RequireSpriteDataProvider(typeof(ITextureDataProvider), typeof(ISpriteOutlineDataProvider))]
    internal partial class SpritePolygonModeModule : SpriteFrameModuleBase
    {
        private List<Vector2[]> m_PendingOutline;
        private GUID m_PendingOutlineSpriteId;

        public SpritePolygonModeModule(ISpriteEditor sw, IEventSystem es, IUndoSystem us, IAssetDatabase ad)
            : base("Sprite Editor", sw, es, us, ad)
        {
        }

        public override bool CanBeActivated()
        {
            return spriteImportMode == SpriteImportMode.Polygon;
        }

        public override void OnModuleActivate()
        {
            m_PendingOutline = null;
            m_PendingOutlineSpriteId = default(GUID);
            PopulateSpriteRectsCache();
        }

        public override void OnModuleDeactivate()
        {
            m_PendingOutline = null;
            m_PendingOutlineSpriteId = default(GUID);
            DestroySpriteRectsCache();
        }

        public override bool ApplyRevert(bool apply)
        {
            if (apply)
            {
                if (m_RectsCache != null)
                {
                    var dp = spriteEditor?.GetDataProvider<ISpriteEditorDataProvider>();
                    dp?.SetSpriteRects(m_RectsCache.spriteRects.ToArray());
                }
                if (m_PendingOutline != null && !m_PendingOutlineSpriteId.Empty())
                {
                    var outlineDp = spriteEditor?.GetDataProvider<ISpriteOutlineDataProvider>();
                    outlineDp?.SetOutlines(m_PendingOutlineSpriteId, m_PendingOutline);
                }
                m_PendingOutline = null;
                m_PendingOutlineSpriteId = default(GUID);
            }
            else
            {
                m_PendingOutline = null;
                m_PendingOutlineSpriteId = default(GUID);
                PopulateSpriteRectsCache();
            }
            return true;
        }

        public void GeneratePolygonOutline(int sides)
        {
            if (spriteEditor == null || spriteEditor.selectedSpriteRect == null)
                return;

            Rect r = spriteEditor.selectedSpriteRect.rect;
            int clampedSides = Mathf.Clamp(sides, 3, 128);
            Vector2[] verts = UnityEditor.Sprites.SpriteUtility.GeneratePolygonOutlineVerticesOfSize(
                clampedSides, Mathf.RoundToInt(r.width), Mathf.RoundToInt(r.height));
            m_PendingOutlineSpriteId = spriteEditor.selectedSpriteRect.spriteID;
            m_PendingOutline = new List<Vector2[]> { verts };
            spriteEditor.SetDataModified();
        }
    }
}
#endif
