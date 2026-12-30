// Clean-room Unbound UGUI Image (MIT License)
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Sprites;
using UnityEngine.U2D;

namespace UnityEngine.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public partial class Image : MaskableGraphic, ISerializationCallbackReceiver, ILayoutElement, ICanvasRaycastFilter
    {
        public enum Type
        {
            Simple = 0,
            Sliced = 1,
            Tiled = 2,
            Filled = 3
        }

        public enum FillMethod
        {
            Horizontal = 0,
            Vertical = 1,
            Radial90 = 2,
            Radial180 = 3,
            Radial360 = 4
        }

        public enum OriginHorizontal
        {
            Left = 0,
            Right = 1
        }

        public enum OriginVertical
        {
            Bottom = 0,
            Top = 1
        }

        public enum Origin90
        {
            BottomLeft = 0,
            TopLeft = 1,
            TopRight = 2,
            BottomRight = 3
        }

        public enum Origin180
        {
            Bottom = 0,
            Left = 1,
            Top = 2,
            Right = 3
        }

        public enum Origin360
        {
            Bottom = 0,
            Right = 1,
            Top = 2,
            Left = 3
        }

        protected static Material s_ETC1DefaultUI = null;

        [FormerlySerializedAs("m_Frame")]
        [SerializeField] private Sprite m_Sprite;
        [NonSerialized] private Sprite m_OverrideSprite;
        [SerializeField] private Type m_Type = Type.Simple;
        [SerializeField] private bool m_PreserveAspect = false;
        [SerializeField] private bool m_FillCenter = true;
        [SerializeField] private FillMethod m_FillMethod = FillMethod.Radial360;
        [Range(0, 1)] [SerializeField] private float m_FillAmount = 1.0f;
        [SerializeField] private bool m_FillClockwise = true;
        [SerializeField] private int m_FillOrigin;
        [SerializeField] private bool m_UseSpriteMesh;
        [SerializeField] private float m_PixelsPerUnitMultiplier = 1.0f;

        private float m_AlphaHitTestMinimumThreshold = 0f;
        private float m_CachedReferencePixelsPerUnit = 100f;
        private bool m_Tracked = false;

        private static readonly List<Image> s_TrackedTexturelessImages = new List<Image>();
        private static bool s_InitializedAtlasTracking;

        private static readonly Vector2[] s_VertScratch = new Vector2[4];
        private static readonly Vector2[] s_UVScratch = new Vector2[4];
        private static readonly Vector3[] s_Xy = new Vector3[4];
        private static readonly Vector3[] s_Uv = new Vector3[4];

        protected Image()
        {
            useLegacyMeshGeneration = false;
        }

        public Sprite sprite
        {
            get => m_Sprite;
            set
            {
                if (m_Sprite == value) return;
                m_Sprite = value;
                SetAllDirty();
                TrackSprite();
            }
        }

        public void DisableSpriteOptimizations() { }

        public Sprite overrideSprite
        {
            get => activeSprite;
            set
            {
                if (SetPropertyUtility.SetClass(ref m_OverrideSprite, value))
                {
                    SetAllDirty();
                    TrackSprite();
                }
            }
        }

        private Sprite activeSprite => m_OverrideSprite != null ? m_OverrideSprite : m_Sprite;

        public Type type
        {
            get => m_Type;
            set
            {
                if (SetPropertyUtility.SetStruct(ref m_Type, value))
                    SetVerticesDirty();
            }
        }

        public bool preserveAspect
        {
            get => m_PreserveAspect;
            set
            {
                if (SetPropertyUtility.SetStruct(ref m_PreserveAspect, value))
                    SetVerticesDirty();
            }
        }

        public bool fillCenter
        {
            get => m_FillCenter;
            set
            {
                if (SetPropertyUtility.SetStruct(ref m_FillCenter, value))
                    SetVerticesDirty();
            }
        }

        public FillMethod fillMethod
        {
            get => m_FillMethod;
            set
            {
                if (SetPropertyUtility.SetStruct(ref m_FillMethod, value))
                {
                    SetVerticesDirty();
                    m_FillOrigin = 0;
                }
            }
        }

        public float fillAmount
        {
            get => m_FillAmount;
            set
            {
                if (SetPropertyUtility.SetStruct(ref m_FillAmount, Mathf.Clamp01(value)))
                    SetVerticesDirty();
            }
        }

        public bool fillClockwise
        {
            get => m_FillClockwise;
            set
            {
                if (SetPropertyUtility.SetStruct(ref m_FillClockwise, value))
                    SetVerticesDirty();
            }
        }

        public int fillOrigin
        {
            get => m_FillOrigin;
            set
            {
                if (SetPropertyUtility.SetStruct(ref m_FillOrigin, value))
                    SetVerticesDirty();
            }
        }

        [Obsolete("eventAlphaThreshold has been deprecated. Use eventMinimumAlphaThreshold instead (UnityUpgradable) -> alphaHitTestMinimumThreshold")]
        public float eventAlphaThreshold
        {
            get => 1 - alphaHitTestMinimumThreshold;
            set => alphaHitTestMinimumThreshold = 1 - value;
        }

        public float alphaHitTestMinimumThreshold
        {
            get => m_AlphaHitTestMinimumThreshold;
            set => m_AlphaHitTestMinimumThreshold = value;
        }

        public bool useSpriteMesh
        {
            get => m_UseSpriteMesh;
            set
            {
                if (SetPropertyUtility.SetStruct(ref m_UseSpriteMesh, value))
                    SetVerticesDirty();
            }
        }

        public static Material defaultETC1GraphicMaterial
        {
            get
            {
                if (s_ETC1DefaultUI == null)
                    s_ETC1DefaultUI = Canvas.GetETC1SupportedCanvasMaterial();
                return s_ETC1DefaultUI;
            }
        }

        public override Texture mainTexture
        {
            get
            {
                if (activeSprite == null)
                {
                    if (material != null && material.mainTexture != null)
                        return material.mainTexture;
                    return s_WhiteTexture;
                }
                return activeSprite.texture;
            }
        }

        public bool hasBorder => activeSprite != null && activeSprite.border.sqrMagnitude > 0f;

        public float pixelsPerUnitMultiplier
        {
            get => m_PixelsPerUnitMultiplier;
            set
            {
                float clamped = Mathf.Max(0.01f, value);
                if (m_PixelsPerUnitMultiplier == clamped) return;
                m_PixelsPerUnitMultiplier = clamped;
                SetVerticesDirty();
                SetLayoutDirty();
            }
        }

        public float pixelsPerUnit
        {
            get
            {
                float spritePixelsPerUnit = 100f;
                if (activeSprite != null)
                    spritePixelsPerUnit = activeSprite.pixelsPerUnit;

                if (canvas != null)
                    m_CachedReferencePixelsPerUnit = canvas.referencePixelsPerUnit;

                return spritePixelsPerUnit / m_CachedReferencePixelsPerUnit;
            }
        }

        protected float multipliedPixelsPerUnit => pixelsPerUnit * m_PixelsPerUnitMultiplier;

        public override Material material
        {
            get
            {
                if (m_Material != null)
                    return m_Material;
                if (activeSprite != null && activeSprite.associatedAlphaSplitTexture != null)
                    return defaultETC1GraphicMaterial;
                return defaultMaterial;
            }
            set => base.material = value;
        }

        public virtual void OnBeforeSerialize() { }

        public virtual void OnAfterDeserialize()
        {
            if (m_FillOrigin < 0)
                m_FillOrigin = 0;
            else if (m_FillMethod == FillMethod.Horizontal && m_FillOrigin > 1)
                m_FillOrigin = 0;
            else if (m_FillMethod == FillMethod.Vertical && m_FillOrigin > 1)
                m_FillOrigin = 0;
            else if (m_FillOrigin > 3)
                m_FillOrigin = 0;

            m_FillAmount = Mathf.Clamp(m_FillAmount, 0f, 1f);
        }

        private void PreserveSpriteAspectRatio(ref Rect rect, Vector2 spriteSize)
        {
            float spriteRatio = spriteSize.x / spriteSize.y;
            float rectRatio = rect.width / rect.height;

            if (spriteRatio > rectRatio)
            {
                float oldHeight = rect.height;
                rect.height = rect.width * (1.0f / spriteRatio);
                rect.y += (oldHeight - rect.height) * rectTransform.pivot.y;
            }
            else
            {
                float oldWidth = rect.width;
                rect.width = rect.height * spriteRatio;
                rect.x += (oldWidth - rect.width) * rectTransform.pivot.x;
            }
        }

        private Vector4 GetDrawingDimensions(bool shouldPreserveAspect)
        {
            var padding = activeSprite == null ? Vector4.zero : DataUtility.GetPadding(activeSprite);
            var size = activeSprite == null ? Vector2.zero : new Vector2(activeSprite.rect.width, activeSprite.rect.height);

            Rect r = GetPixelAdjustedRect();

            int spriteW = Mathf.RoundToInt(size.x);
            int spriteH = Mathf.RoundToInt(size.y);

            var v = new Vector4(
                padding.x / spriteW,
                padding.y / spriteH,
                (spriteW - padding.z) / spriteW,
                (spriteH - padding.w) / spriteH);

            if (shouldPreserveAspect && size.sqrMagnitude > 0.0f)
                PreserveSpriteAspectRatio(ref r, size);

            if (spriteW == 0 || spriteH == 0)
                v = new Vector4(0f, 0f, 1f, 1f);

            return new Vector4(
                r.x + r.width * v.x,
                r.y + r.height * v.y,
                r.x + r.width * v.z,
                r.y + r.height * v.w);
        }

        public override void SetNativeSize()
        {
            if (activeSprite != null)
            {
                float w = activeSprite.rect.width / pixelsPerUnit;
                float h = activeSprite.rect.height / pixelsPerUnit;
                rectTransform.anchorMax = rectTransform.anchorMin;
                rectTransform.sizeDelta = new Vector2(w, h);
                SetAllDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper toFill)
        {
            if (activeSprite == null)
            {
                base.OnPopulateMesh(toFill);
                return;
            }

            switch (type)
            {
                case Type.Simple:
                    if (!useSpriteMesh)
                        GenerateSimpleSprite(toFill, m_PreserveAspect);
                    else
                        GenerateSprite(toFill, m_PreserveAspect);
                    break;
                case Type.Sliced:
                    GenerateSlicedSprite(toFill);
                    break;
                case Type.Tiled:
                    GenerateTiledSprite(toFill);
                    break;
                case Type.Filled:
                    GenerateFilledSprite(toFill, m_PreserveAspect);
                    break;
            }
        }

        protected override void UpdateMaterial()
        {
            base.UpdateMaterial();
            var cr = canvasRenderer;
            if (cr == null)
                return;
            if (activeSprite == null)
            {
                cr.SetAlphaTexture(null);
                return;
            }
            var alphaTex = activeSprite.associatedAlphaSplitTexture;
            if (alphaTex != null)
                cr.SetAlphaTexture(alphaTex);
        }

        protected override void OnCanvasHierarchyChanged()
        {
            base.OnCanvasHierarchyChanged();
            if (canvas == null)
                m_CachedReferencePixelsPerUnit = 100f;
            else if (canvas.referencePixelsPerUnit != m_CachedReferencePixelsPerUnit)
            {
                m_CachedReferencePixelsPerUnit = canvas.referencePixelsPerUnit;
                if (type == Type.Sliced || type == Type.Tiled)
                {
                    SetVerticesDirty();
                    SetLayoutDirty();
                }
            }
        }

        private void GenerateSimpleSprite(VertexHelper vh, bool lPreserveAspect)
        {
            Vector4 v = GetDrawingDimensions(lPreserveAspect);
            var uv = activeSprite != null ? DataUtility.GetOuterUV(activeSprite) : Vector4.zero;
            var color32 = (Color32)color;
            vh.Clear();
            vh.AddVert(new Vector3(v.x, v.y), color32, new Vector4(uv.x, uv.y, 0f, 0f));
            vh.AddVert(new Vector3(v.x, v.w), color32, new Vector4(uv.x, uv.w, 0f, 0f));
            vh.AddVert(new Vector3(v.z, v.w), color32, new Vector4(uv.z, uv.w, 0f, 0f));
            vh.AddVert(new Vector3(v.z, v.y), color32, new Vector4(uv.z, uv.y, 0f, 0f));
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(2, 3, 0);
        }

        private void GenerateSprite(VertexHelper vh, bool lPreserveAspect)
        {
            var spriteSize = new Vector2(activeSprite.rect.width, activeSprite.rect.height);
            var spritePivot = activeSprite.pivot / spriteSize;
            var rectPivot = rectTransform.pivot;
            Rect r = GetPixelAdjustedRect();

            if (lPreserveAspect && spriteSize.sqrMagnitude > 0.0f)
                PreserveSpriteAspectRatio(ref r, spriteSize);

            var drawingSize = new Vector2(r.width, r.height);
            var spriteBoundSize = activeSprite.bounds.size;
            var drawOffset = (rectPivot - spritePivot) * drawingSize;

            Color32 color32 = color;
            vh.Clear();

            Vector2[] vertices = activeSprite.vertices;
            Vector2[] uvs = activeSprite.uv;
            ushort[] triangles = activeSprite.triangles;

            if (vertices == null || vertices.Length == 0 || triangles == null || triangles.Length == 0)
            {
                GenerateSimpleSprite(vh, lPreserveAspect);
                return;
            }

            for (int i = 0; i < vertices.Length; ++i)
            {
                float x = (vertices[i].x / spriteBoundSize.x) * drawingSize.x - drawOffset.x;
                float y = (vertices[i].y / spriteBoundSize.y) * drawingSize.y - drawOffset.y;
                vh.AddVert(new Vector3(x, y), color32, new Vector4(uvs[i].x, uvs[i].y, 0f, 0f));
            }
            for (int i = 0; i < triangles.Length; i += 3)
                vh.AddTriangle(triangles[i], triangles[i + 1], triangles[i + 2]);
        }

        private Vector4 GetAdjustedBorders(Vector4 border, Rect adjustedRect)
        {
            Rect originalRect = rectTransform.rect;
            for (int axis = 0; axis <= 1; axis++)
            {
                float borderScaleRatio;
                if (originalRect.size[axis] != 0)
                {
                    borderScaleRatio = adjustedRect.size[axis] / originalRect.size[axis];
                    border[axis] *= borderScaleRatio;
                    border[axis + 2] *= borderScaleRatio;
                }
                float combinedBorders = border[axis] + border[axis + 2];
                if (adjustedRect.size[axis] < combinedBorders && combinedBorders != 0)
                {
                    borderScaleRatio = adjustedRect.size[axis] / combinedBorders;
                    border[axis] *= borderScaleRatio;
                    border[axis + 2] *= borderScaleRatio;
                }
            }
            return border;
        }

        private void GenerateSlicedSprite(VertexHelper toFill)
        {
            if (!hasBorder)
            {
                GenerateSimpleSprite(toFill, false);
                return;
            }

            Vector4 outer = DataUtility.GetOuterUV(activeSprite);
            Vector4 inner = DataUtility.GetInnerUV(activeSprite);
            Vector4 padding = DataUtility.GetPadding(activeSprite);
            Vector4 border = activeSprite.border;

            Rect rect = GetPixelAdjustedRect();
            Vector4 adjustedBorders = GetAdjustedBorders(border / multipliedPixelsPerUnit, rect);
            padding /= multipliedPixelsPerUnit;

            s_VertScratch[0] = new Vector2(padding.x, padding.y);
            s_VertScratch[3] = new Vector2(rect.width - padding.z, rect.height - padding.w);

            s_VertScratch[1].x = adjustedBorders.x;
            s_VertScratch[1].y = adjustedBorders.y;
            s_VertScratch[2].x = rect.width - adjustedBorders.z;
            s_VertScratch[2].y = rect.height - adjustedBorders.w;

            for (int i = 0; i < 4; ++i)
            {
                s_VertScratch[i].x += rect.x;
                s_VertScratch[i].y += rect.y;
            }

            s_UVScratch[0] = new Vector2(outer.x, outer.y);
            s_UVScratch[1] = new Vector2(inner.x, inner.y);
            s_UVScratch[2] = new Vector2(inner.z, inner.w);
            s_UVScratch[3] = new Vector2(outer.z, outer.w);

            toFill.Clear();
            Color32 color32 = color;

            for (int x = 0; x < 3; ++x)
            {
                int x2 = x + 1;
                for (int y = 0; y < 3; ++y)
                {
                    if (!m_FillCenter && x == 1 && y == 1)
                        continue;

                    int y2 = y + 1;
                    if (s_VertScratch[x2].x - s_VertScratch[x].x <= 0f) continue;
                    if (s_VertScratch[y2].y - s_VertScratch[y].y <= 0f) continue;

                    AddQuad(toFill,
                        new Vector2(s_VertScratch[x].x, s_VertScratch[y].y),
                        new Vector2(s_VertScratch[x2].x, s_VertScratch[y2].y),
                        color32,
                        new Vector2(s_UVScratch[x].x, s_UVScratch[y].y),
                        new Vector2(s_UVScratch[x2].x, s_UVScratch[y2].y));
                }
            }
        }

        private void GenerateTiledSprite(VertexHelper toFill)
        {
            Vector4 outer = DataUtility.GetOuterUV(activeSprite);
            Vector4 inner = DataUtility.GetInnerUV(activeSprite);
            Vector4 border = activeSprite.border;
            Vector2 spriteSize = activeSprite.rect.size;

            Rect rect = GetPixelAdjustedRect();
            float tileWidth = (spriteSize.x - border.x - border.z) / multipliedPixelsPerUnit;
            float tileHeight = (spriteSize.y - border.y - border.w) / multipliedPixelsPerUnit;
            border = GetAdjustedBorders(border / multipliedPixelsPerUnit, rect);

            var uvMin = new Vector2(inner.x, inner.y);
            var uvMax = new Vector2(inner.z, inner.w);

            float xMin = border.x;
            float xMax = rect.width - border.z;
            float yMin = border.y;
            float yMax = rect.height - border.w;

            toFill.Clear();
            Color32 color32 = color;
            var clipped = uvMax;

            if (tileWidth <= 0f) tileWidth = xMax - xMin;
            if (tileHeight <= 0f) tileHeight = yMax - yMin;

            if (activeSprite != null && (hasBorder || activeSprite.packed || (activeSprite.texture != null && activeSprite.texture.wrapMode != TextureWrapMode.Repeat)))
            {
                long nTilesW = 0;
                long nTilesH = 0;
                if (m_FillCenter)
                {
                    nTilesW = (long)Math.Ceiling((xMax - xMin) / tileWidth);
                    nTilesH = (long)Math.Ceiling((yMax - yMin) / tileHeight);
                    double nVertices = hasBorder ? (nTilesW + 2.0) * (nTilesH + 2.0) * 4.0 : nTilesW * nTilesH * 4.0;
                    if (nVertices > 65000.0)
                    {
                        double imageRatio = (double)nTilesW / Math.Max(1.0, nTilesH);
                        double maxTiles = 65000.0 / 4.0;
                        nTilesH = Math.Max(1L, (long)Math.Floor(Math.Sqrt(maxTiles / Math.Max(0.0001, imageRatio))));
                        nTilesW = Math.Max(1L, (long)Math.Floor(nTilesH * imageRatio));
                        tileWidth = (xMax - xMin) / nTilesW;
                        tileHeight = (yMax - yMin) / nTilesH;
                    }
                }
                else
                {
                    if (hasBorder)
                    {
                        nTilesW = (long)Math.Ceiling((xMax - xMin) / tileWidth);
                        nTilesH = (long)Math.Ceiling((yMax - yMin) / tileHeight);
                        double borderVerts = (nTilesW * 2.0 + nTilesH * 2.0 + 4.0) * 4.0;
                        if (borderVerts > 65000.0)
                        {
                            double scale = 64000.0 / borderVerts;
                            nTilesW = Math.Max(1L, (long)(nTilesW * scale));
                            nTilesH = Math.Max(1L, (long)(nTilesH * scale));
                            tileWidth = (xMax - xMin) / nTilesW;
                            tileHeight = (yMax - yMin) / nTilesH;
                        }
                    }
                }

                if (m_FillCenter)
                {
                    for (long j = 0; j < nTilesH; j++)
                    {
                        float y1 = yMin + j * tileHeight;
                        float y2 = yMin + (j + 1) * tileHeight;
                        if (y2 > yMax)
                        {
                            clipped.y = uvMin.y + (uvMax.y - uvMin.y) * (yMax - y1) / (y2 - y1);
                            y2 = yMax;
                        }
                        clipped.x = uvMax.x;
                        for (long i = 0; i < nTilesW; i++)
                        {
                            float x1 = xMin + i * tileWidth;
                            float x2 = xMin + (i + 1) * tileWidth;
                            if (x2 > xMax)
                            {
                                clipped.x = uvMin.x + (uvMax.x - uvMin.x) * (xMax - x1) / (x2 - x1);
                                x2 = xMax;
                            }
                            AddQuad(toFill, new Vector2(x1, y1) + rect.position, new Vector2(x2, y2) + rect.position, color32, uvMin, clipped);
                        }
                    }
                }

                if (hasBorder)
                {
                    clipped = uvMax;
                    for (long j = 0; j < nTilesH; j++)
                    {
                        float y1 = yMin + j * tileHeight;
                        float y2 = yMin + (j + 1) * tileHeight;
                        if (y2 > yMax)
                        {
                            clipped.y = uvMin.y + (uvMax.y - uvMin.y) * (yMax - y1) / (y2 - y1);
                            y2 = yMax;
                        }
                        if (border.x > 0f)
                            AddQuad(toFill, new Vector2(0, y1) + rect.position, new Vector2(xMin, y2) + rect.position, color32, new Vector2(outer.x, uvMin.y), new Vector2(uvMin.x, clipped.y));
                        if (border.z > 0f)
                            AddQuad(toFill, new Vector2(xMax, y1) + rect.position, new Vector2(rect.width, y2) + rect.position, color32, new Vector2(uvMax.x, uvMin.y), new Vector2(outer.z, clipped.y));
                    }

                    clipped = uvMax;
                    for (long i = 0; i < nTilesW; i++)
                    {
                        float x1 = xMin + i * tileWidth;
                        float x2 = xMin + (i + 1) * tileWidth;
                        if (x2 > xMax)
                        {
                            clipped.x = uvMin.x + (uvMax.x - uvMin.x) * (xMax - x1) / (x2 - x1);
                            x2 = xMax;
                        }
                        if (border.y > 0f)
                            AddQuad(toFill, new Vector2(x1, 0) + rect.position, new Vector2(x2, yMin) + rect.position, color32, new Vector2(uvMin.x, outer.y), new Vector2(clipped.x, uvMin.y));
                        if (border.w > 0f)
                            AddQuad(toFill, new Vector2(x1, yMax) + rect.position, new Vector2(x2, rect.height) + rect.position, color32, new Vector2(uvMin.x, uvMax.y), new Vector2(clipped.x, outer.w));
                    }

                    if (border.x > 0f && border.y > 0f)
                        AddQuad(toFill, new Vector2(0, 0) + rect.position, new Vector2(xMin, yMin) + rect.position, color32, new Vector2(outer.x, outer.y), new Vector2(uvMin.x, uvMin.y));
                    if (border.z > 0f && border.y > 0f)
                        AddQuad(toFill, new Vector2(xMax, 0) + rect.position, new Vector2(rect.width, yMin) + rect.position, color32, new Vector2(uvMax.x, outer.y), new Vector2(outer.z, uvMin.y));
                    if (border.x > 0f && border.w > 0f)
                        AddQuad(toFill, new Vector2(0, yMax) + rect.position, new Vector2(xMin, rect.height) + rect.position, color32, new Vector2(outer.x, uvMax.y), new Vector2(uvMin.x, outer.w));
                    if (border.z > 0f && border.w > 0f)
                        AddQuad(toFill, new Vector2(xMax, yMax) + rect.position, new Vector2(rect.width, rect.height) + rect.position, color32, new Vector2(uvMax.x, uvMax.y), new Vector2(outer.z, outer.w));
                }
            }
            else
            {
                Vector2 uvScale = new Vector2((xMax - xMin) / tileWidth, (yMax - yMin) / tileHeight);
                if (m_FillCenter)
                {
                    AddQuad(toFill,
                        new Vector2(xMin, yMin) + rect.position,
                        new Vector2(xMax, yMax) + rect.position,
                        color32,
                        Vector2.Scale(uvMin, uvScale),
                        Vector2.Scale(uvMax, uvScale));
                }
            }
        }

        private static void AddQuad(VertexHelper vertexHelper, Vector3[] quadPositions, Color32 color, Vector3[] quadUVs)
        {
            int startIndex = vertexHelper.currentVertCount;
            for (int i = 0; i < 4; ++i)
                vertexHelper.AddVert(quadPositions[i], color, new Vector4(quadUVs[i].x, quadUVs[i].y, 0f, 0f));
            vertexHelper.AddTriangle(startIndex, startIndex + 1, startIndex + 2);
            vertexHelper.AddTriangle(startIndex + 2, startIndex + 3, startIndex);
        }

        private static void AddQuad(VertexHelper vertexHelper, Vector2 posMin, Vector2 posMax, Color32 color, Vector2 uvMin, Vector2 uvMax)
        {
            int startIndex = vertexHelper.currentVertCount;
            vertexHelper.AddVert(new Vector3(posMin.x, posMin.y, 0), color, new Vector4(uvMin.x, uvMin.y, 0f, 0f));
            vertexHelper.AddVert(new Vector3(posMin.x, posMax.y, 0), color, new Vector4(uvMin.x, uvMax.y, 0f, 0f));
            vertexHelper.AddVert(new Vector3(posMax.x, posMax.y, 0), color, new Vector4(uvMax.x, uvMax.y, 0f, 0f));
            vertexHelper.AddVert(new Vector3(posMax.x, posMin.y, 0), color, new Vector4(uvMax.x, uvMin.y, 0f, 0f));
            vertexHelper.AddTriangle(startIndex, startIndex + 1, startIndex + 2);
            vertexHelper.AddTriangle(startIndex + 2, startIndex + 3, startIndex);
        }

        private void GenerateFilledSprite(VertexHelper toFill, bool preserveAspect)
        {
            toFill.Clear();
            if (m_FillAmount < 0.001f)
                return;

            Vector4 v = GetDrawingDimensions(preserveAspect);
            Vector4 outer = activeSprite != null ? DataUtility.GetOuterUV(activeSprite) : Vector4.zero;
            Color32 color32 = color;

            float tx0 = outer.x;
            float ty0 = outer.y;
            float tx1 = outer.z;
            float ty1 = outer.w;

            if (m_FillMethod == FillMethod.Horizontal || m_FillMethod == FillMethod.Vertical)
            {
                if (fillMethod == FillMethod.Horizontal)
                {
                    float fill = (tx1 - tx0) * m_FillAmount;
                    if (m_FillOrigin == 1)
                    {
                        v.x = v.z - (v.z - v.x) * m_FillAmount;
                        tx0 = tx1 - fill;
                    }
                    else
                    {
                        v.z = v.x + (v.z - v.x) * m_FillAmount;
                        tx1 = tx0 + fill;
                    }
                }
                else
                {
                    float fill = (ty1 - ty0) * m_FillAmount;
                    if (m_FillOrigin == 1)
                    {
                        v.y = v.w - (v.w - v.y) * m_FillAmount;
                        ty0 = ty1 - fill;
                    }
                    else
                    {
                        v.w = v.y + (v.w - v.y) * m_FillAmount;
                        ty1 = ty0 + fill;
                    }
                }
            }

            s_Xy[0] = new Vector2(v.x, v.y);
            s_Xy[1] = new Vector2(v.x, v.w);
            s_Xy[2] = new Vector2(v.z, v.w);
            s_Xy[3] = new Vector2(v.z, v.y);

            s_Uv[0] = new Vector2(tx0, ty0);
            s_Uv[1] = new Vector2(tx0, ty1);
            s_Uv[2] = new Vector2(tx1, ty1);
            s_Uv[3] = new Vector2(tx1, ty0);

            if (m_FillAmount < 1f && m_FillMethod != FillMethod.Horizontal && m_FillMethod != FillMethod.Vertical)
            {
                if (fillMethod == FillMethod.Radial90)
                {
                    if (RadialCut(s_Xy, s_Uv, m_FillAmount, m_FillClockwise, m_FillOrigin))
                        AddQuad(toFill, s_Xy, color32, s_Uv);
                }
                else if (fillMethod == FillMethod.Radial180)
                {
                    for (int side = 0; side < 2; ++side)
                    {
                        float fx0, fx1, fy0, fy1;
                        int even = m_FillOrigin > 1 ? 1 : 0;

                        if (m_FillOrigin == 0 || m_FillOrigin == 2)
                        {
                            fy0 = 0f; fy1 = 1f;
                            if (side == even) { fx0 = 0f; fx1 = 0.5f; }
                            else { fx0 = 0.5f; fx1 = 1f; }
                        }
                        else
                        {
                            fx0 = 0f; fx1 = 1f;
                            if (side == even) { fy0 = 0.5f; fy1 = 1f; }
                            else { fy0 = 0f; fy1 = 0.5f; }
                        }

                        s_Xy[0].x = Mathf.Lerp(v.x, v.z, fx0);
                        s_Xy[1].x = s_Xy[0].x;
                        s_Xy[2].x = Mathf.Lerp(v.x, v.z, fx1);
                        s_Xy[3].x = s_Xy[2].x;

                        s_Xy[0].y = Mathf.Lerp(v.y, v.w, fy0);
                        s_Xy[1].y = Mathf.Lerp(v.y, v.w, fy1);
                        s_Xy[2].y = s_Xy[1].y;
                        s_Xy[3].y = s_Xy[0].y;

                        s_Uv[0].x = Mathf.Lerp(tx0, tx1, fx0);
                        s_Uv[1].x = s_Uv[0].x;
                        s_Uv[2].x = Mathf.Lerp(tx0, tx1, fx1);
                        s_Uv[3].x = s_Uv[2].x;

                        s_Uv[0].y = Mathf.Lerp(ty0, ty1, fy0);
                        s_Uv[1].y = Mathf.Lerp(ty0, ty1, fy1);
                        s_Uv[2].y = s_Uv[1].y;
                        s_Uv[3].y = s_Uv[0].y;

                        float val = m_FillClockwise ? m_FillAmount * 2f - side : m_FillAmount * 2f - (1 - side);
                        if (RadialCut(s_Xy, s_Uv, Mathf.Clamp01(val), m_FillClockwise, ((side + m_FillOrigin + 3) % 4)))
                            AddQuad(toFill, s_Xy, color32, s_Uv);
                    }
                }
                else if (fillMethod == FillMethod.Radial360)
                {
                    for (int corner = 0; corner < 4; ++corner)
                    {
                        float fx0, fx1, fy0, fy1;
                        if (corner < 2) { fx0 = 0f; fx1 = 0.5f; }
                        else { fx0 = 0.5f; fx1 = 1f; }

                        if (corner == 0 || corner == 3) { fy0 = 0f; fy1 = 0.5f; }
                        else { fy0 = 0.5f; fy1 = 1f; }

                        s_Xy[0].x = Mathf.Lerp(v.x, v.z, fx0);
                        s_Xy[1].x = s_Xy[0].x;
                        s_Xy[2].x = Mathf.Lerp(v.x, v.z, fx1);
                        s_Xy[3].x = s_Xy[2].x;

                        s_Xy[0].y = Mathf.Lerp(v.y, v.w, fy0);
                        s_Xy[1].y = Mathf.Lerp(v.y, v.w, fy1);
                        s_Xy[2].y = s_Xy[1].y;
                        s_Xy[3].y = s_Xy[0].y;

                        s_Uv[0].x = Mathf.Lerp(tx0, tx1, fx0);
                        s_Uv[1].x = s_Uv[0].x;
                        s_Uv[2].x = Mathf.Lerp(tx0, tx1, fx1);
                        s_Uv[3].x = s_Uv[2].x;

                        s_Uv[0].y = Mathf.Lerp(ty0, ty1, fy0);
                        s_Uv[1].y = Mathf.Lerp(ty0, ty1, fy1);
                        s_Uv[2].y = s_Uv[1].y;
                        s_Uv[3].y = s_Uv[0].y;

                        float val = m_FillClockwise
                            ? m_FillAmount * 4f - ((corner + m_FillOrigin) % 4)
                            : m_FillAmount * 4f - (3 - ((corner + m_FillOrigin) % 4));

                        if (RadialCut(s_Xy, s_Uv, Mathf.Clamp01(val), m_FillClockwise, ((corner + 2) % 4)))
                            AddQuad(toFill, s_Xy, color32, s_Uv);
                    }
                }
            }
            else
            {
                AddQuad(toFill, s_Xy, color32, s_Uv);
            }
        }

        private static bool RadialCut(Vector3[] xy, Vector3[] uv, float fill, bool invert, int corner)
        {
            if (fill < 0.001f) return false;
            if ((corner & 1) == 1) invert = !invert;
            if (!invert && fill > 0.999f) return true;

            float angle = Mathf.Clamp01(fill);
            if (invert) angle = 1f - angle;
            angle *= 90f * Mathf.Deg2Rad;

            float cos = Mathf.Cos(angle);
            float sin = Mathf.Sin(angle);

            RadialCut(xy, cos, sin, invert, corner);
            RadialCut(uv, cos, sin, invert, corner);
            return true;
        }

        private static void RadialCut(Vector3[] xy, float cos, float sin, bool invert, int corner)
        {
            int i0 = corner;
            int i1 = (corner + 1) % 4;
            int i2 = (corner + 2) % 4;
            int i3 = (corner + 3) % 4;

            if ((corner & 1) == 1)
            {
                if (sin > cos)
                {
                    cos /= sin;
                    sin = 1f;
                    if (invert)
                    {
                        xy[i1].x = Mathf.Lerp(xy[i0].x, xy[i2].x, cos);
                        xy[i2].x = xy[i1].x;
                    }
                }
                else if (cos > sin)
                {
                    sin /= cos;
                    cos = 1f;
                    if (!invert)
                    {
                        xy[i2].y = Mathf.Lerp(xy[i0].y, xy[i2].y, sin);
                        xy[i3].y = xy[i2].y;
                    }
                }
                else
                {
                    cos = 1f;
                    sin = 1f;
                }

                if (!invert) xy[i3].x = Mathf.Lerp(xy[i0].x, xy[i2].x, cos);
                else xy[i1].y = Mathf.Lerp(xy[i0].y, xy[i2].y, sin);
            }
            else
            {
                if (cos > sin)
                {
                    sin /= cos;
                    cos = 1f;
                    if (!invert)
                    {
                        xy[i1].y = Mathf.Lerp(xy[i0].y, xy[i2].y, sin);
                        xy[i2].y = xy[i1].y;
                    }
                }
                else if (sin > cos)
                {
                    cos /= sin;
                    sin = 1f;
                    if (invert)
                    {
                        xy[i2].x = Mathf.Lerp(xy[i0].x, xy[i2].x, cos);
                        xy[i3].x = xy[i2].x;
                    }
                }
                else
                {
                    cos = 1f;
                    sin = 1f;
                }

                if (invert) xy[i3].y = Mathf.Lerp(xy[i0].y, xy[i2].y, sin);
                else xy[i1].x = Mathf.Lerp(xy[i0].x, xy[i2].x, cos);
            }
        }

        public virtual void CalculateLayoutInputHorizontal() { }
        public virtual void CalculateLayoutInputVertical() { }
        public virtual float minWidth => 0;
        public virtual float preferredWidth => activeSprite == null ? 0 : activeSprite.rect.size.x / pixelsPerUnit;
        public virtual float flexibleWidth => -1;
        public virtual float minHeight => 0;
        public virtual float preferredHeight => activeSprite == null ? 0 : activeSprite.rect.size.y / pixelsPerUnit;
        public virtual float flexibleHeight => -1;
        public virtual int layoutPriority => 0;

        public virtual bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            if (alphaHitTestMinimumThreshold <= 0f) return true;
            if (alphaHitTestMinimumThreshold > 1f) return false;
            if (activeSprite == null) return true;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, eventCamera, out Vector2 local))
                return false;

            Rect rect = GetPixelAdjustedRect();
            local.x += rectTransform.pivot.x * rect.width;
            local.y += rectTransform.pivot.y * rect.height;

            Rect spriteRect = activeSprite.textureRect;
            if (rect.width <= 0f || rect.height <= 0f) return false;

            float x = spriteRect.x + (local.x / rect.width) * spriteRect.width;
            float y = spriteRect.y + (local.y / rect.height) * spriteRect.height;

            var tex = activeSprite.texture;
            if (tex == null) return true;

            try
            {
                return tex.GetPixelBilinear(x / tex.width, y / tex.height).a >= alphaHitTestMinimumThreshold;
            }
            catch (UnityException)
            {
                return true;
            }
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            TrackSprite();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (m_Tracked)
                UnTrackImage(this);
        }

        private void TrackSprite()
        {
            if (isActiveAndEnabled && activeSprite != null && activeSprite.texture == null)
            {
                TrackImage(this);
            }
            else if (m_Tracked)
            {
                UnTrackImage(this);
            }
        }

        private static void RebuildImage(SpriteAtlas spriteAtlas)
        {
            for (int i = s_TrackedTexturelessImages.Count - 1; i >= 0; i--)
            {
                var image = s_TrackedTexturelessImages[i];
                if (image == null)
                {
                    s_TrackedTexturelessImages.RemoveAt(i);
                    continue;
                }
                var sp = image.activeSprite;
                if (sp != null && spriteAtlas != null && spriteAtlas.CanBindTo(sp))
                {
                    if (sp.texture != null)
                    {
                        s_TrackedTexturelessImages.RemoveAt(i);
                        image.m_Tracked = false;
                    }
                    image.SetAllDirty();
                }
            }
        }

        private static void TrackImage(Image g)
        {
            if (!s_InitializedAtlasTracking)
            {
                SpriteAtlasManager.atlasRegistered += RebuildImage;
                s_InitializedAtlasTracking = true;
            }
            if (!g.m_Tracked)
            {
                s_TrackedTexturelessImages.Add(g);
                g.m_Tracked = true;
            }
        }

        private static void UnTrackImage(Image g)
        {
            s_TrackedTexturelessImages.Remove(g);
            g.m_Tracked = false;
        }

        internal static void ResetStaticsForDomainReload()
        {
            if (s_InitializedAtlasTracking)
            {
                SpriteAtlasManager.atlasRegistered -= RebuildImage;
                s_InitializedAtlasTracking = false;
            }
            s_TrackedTexturelessImages.Clear();
        }

        protected override void OnDidApplyAnimationProperties()
        {
            SetAllDirty();
            TrackSprite();
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            m_PixelsPerUnitMultiplier = Mathf.Max(0.01f, m_PixelsPerUnitMultiplier);
        }
    }
}
