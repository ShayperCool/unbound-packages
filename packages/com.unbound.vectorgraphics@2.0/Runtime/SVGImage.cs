// Clean-room Unbound VectorGraphics UGUI SVGImage Component (MIT License)
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.U2D;
using UnityEngine.UI;

namespace Unity.VectorGraphics
{
    [AddComponentMenu("UI/SVG Image", 11)]
    [RequireComponent(typeof(CanvasRenderer))]
    [MovedFrom("")]
    public class SVGImage : MaskableGraphic
    {
        [SerializeField]
        private Sprite m_Sprite;

        [SerializeField]
        private bool m_PreserveAspect;

        public SVGImage()
        {
        }

        public Sprite sprite
        {
            get => m_Sprite != null ? m_Sprite : null;
            set
            {
                if (m_Sprite == value)
                    return;
                m_Sprite = value;
                SetAllDirty();
            }
        }

        public bool preserveAspect
        {
            get => m_PreserveAspect;
            set
            {
                if (m_PreserveAspect == value)
                    return;
                m_PreserveAspect = value;
                SetVerticesDirty();
            }
        }

        public override Texture mainTexture
        {
            get
            {
                if (m_Sprite == null)
                {
                    if (material != null && material.mainTexture != null)
                        return material.mainTexture;
                    return s_WhiteTexture;
                }

                Texture2D tex = m_Sprite.texture;
                return tex != null ? (Texture)tex : s_WhiteTexture;
            }
        }

        protected override void OnPopulateMesh(VertexHelper toFill)
        {
            if (m_Sprite == null)
            {
                base.OnPopulateMesh(toFill);
                return;
            }

            toFill.Clear();

            Vector2[] spriteVerts = m_Sprite.vertices;
            ushort[] spriteTris = m_Sprite.triangles;
            if (spriteVerts == null || spriteVerts.Length == 0 || spriteTris == null || spriteTris.Length == 0)
                return;

            Rect drawRect = GetPixelAdjustedRect();
            Rect spriteRect = m_Sprite.rect;
            float spriteW = spriteRect.width;
            float spriteH = spriteRect.height;

            if (m_PreserveAspect && spriteW > VectorUtils.Epsilon && spriteH > VectorUtils.Epsilon &&
                drawRect.width > VectorUtils.Epsilon && drawRect.height > VectorUtils.Epsilon)
            {
                float spriteRatio = spriteW / spriteH;
                float rectRatio = drawRect.width / drawRect.height;
                Vector2 rtPivot = rectTransform != null ? rectTransform.pivot : new Vector2(0.5f, 0.5f);

                if (spriteRatio > rectRatio)
                {
                    float oldH = drawRect.height;
                    drawRect.height = drawRect.width / spriteRatio;
                    drawRect.y += (oldH - drawRect.height) * rtPivot.y;
                }
                else
                {
                    float oldW = drawRect.width;
                    drawRect.width = drawRect.height * spriteRatio;
                    drawRect.x += (oldW - drawRect.width) * rtPivot.x;
                }
            }

            Vector2[] spriteUVs = m_Sprite.uv;
            bool hasColor = m_Sprite.HasVertexAttribute(VertexAttribute.Color);
            bool hasUv2 = m_Sprite.HasVertexAttribute(VertexAttribute.TexCoord2);
            NativeSlice<Color32> colorSlice = hasColor ? m_Sprite.GetVertexAttribute<Color32>(VertexAttribute.Color) : default;
            NativeSlice<Vector2> uv2Slice = hasUv2 ? m_Sprite.GetVertexAttribute<Vector2>(VertexAttribute.TexCoord2) : default;

            float ppu = m_Sprite.pixelsPerUnit > 0f ? m_Sprite.pixelsPerUnit : 100f;
            Vector2 spritePivot = m_Sprite.pivot;
            float invSpriteW = spriteW > VectorUtils.Epsilon ? 1f / spriteW : 0f;
            float invSpriteH = spriteH > VectorUtils.Epsilon ? 1f / spriteH : 0f;

            Color tint = color;
            Color32 tint32 = tint;
            bool whiteTint = tint32.r == 255 && tint32.g == 255 && tint32.b == 255 && tint32.a == 255;

            var uiVert = UIVertex.simpleVert;
            int vCount = spriteVerts.Length;
            for (int i = 0; i < vCount; i++)
            {
                Vector2 sv = spriteVerts[i];
                float nx = (sv.x * ppu + spritePivot.x) * invSpriteW;
                float ny = (sv.y * ppu + spritePivot.y) * invSpriteH;

                uiVert.position = new Vector3(
                    drawRect.x + nx * drawRect.width,
                    drawRect.y + ny * drawRect.height,
                    0f);

                if (hasColor && i < colorSlice.Length)
                {
                    Color32 vc = colorSlice[i];
                    if (whiteTint)
                    {
                        uiVert.color = vc;
                    }
                    else
                    {
                        uiVert.color = new Color32(
                            (byte)((vc.r * tint32.r + 127) / 255),
                            (byte)((vc.g * tint32.g + 127) / 255),
                            (byte)((vc.b * tint32.b + 127) / 255),
                            (byte)((vc.a * tint32.a + 127) / 255));
                    }
                }
                else
                {
                    uiVert.color = tint32;
                }

                if (spriteUVs != null && i < spriteUVs.Length)
                    uiVert.uv0 = new Vector4(spriteUVs[i].x, spriteUVs[i].y, 0f, 0f);
                else
                    uiVert.uv0 = Vector4.zero;

                if (hasUv2 && i < uv2Slice.Length)
                    uiVert.uv2 = new Vector4(uv2Slice[i].x, uv2Slice[i].y, 0f, 0f);
                else
                    uiVert.uv2 = Vector4.zero;

                toFill.AddVert(uiVert);
            }

            for (int i = 0; i + 2 < spriteTris.Length; i += 3)
            {
                toFill.AddTriangle(spriteTris[i], spriteTris[i + 1], spriteTris[i + 2]);
            }
        }
    }
}
