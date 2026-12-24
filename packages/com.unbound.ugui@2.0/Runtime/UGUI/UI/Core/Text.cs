// Clean-room Unbound UGUI Text (MIT License)
using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public partial class Text : MaskableGraphic, ILayoutElement
    {
        [SerializeField] private FontData m_FontData = FontData.defaultFontData;
        [TextArea(3, 10)] [SerializeField] protected string m_Text = string.Empty;

        private TextGenerator m_TextCache;
        private TextGenerator m_TextCacheForLayout;

        protected static Material s_DefaultText = null;
        [NonSerialized] protected bool m_DisableFontTextureRebuiltCallback = false;

        private readonly UIVertex[] m_TempVerts = new UIVertex[4];

        protected Text()
        {
            useLegacyMeshGeneration = false;
        }

        public TextGenerator cachedTextGenerator => m_TextCache ?? (m_TextCache = (m_Text.Length != 0 ? new TextGenerator(m_Text.Length) : new TextGenerator()));
        public TextGenerator cachedTextGeneratorForLayout => m_TextCacheForLayout ?? (m_TextCacheForLayout = new TextGenerator());

        public override Texture mainTexture
        {
            get
            {
                if (font != null && font.material != null && font.material.mainTexture != null)
                    return font.material.mainTexture;
                if (m_Material != null)
                    return m_Material.mainTexture;
                return base.mainTexture;
            }
        }

        public void FontTextureChanged()
        {
            if (!this) return;
            if (m_DisableFontTextureRebuiltCallback) return;
            cachedTextGenerator.Invalidate();
            if (!IsActive()) return;
            if (CanvasUpdateRegistry.IsRebuildingGraphics() || CanvasUpdateRegistry.IsRebuildingLayout())
                UpdateGeometry();
            else
                SetAllDirty();
        }

        public Font font
        {
            get => m_FontData.font;
            set
            {
                if (m_FontData.font == value) return;
                if (isActiveAndEnabled) FontUpdateTracker.UntrackText(this);
                m_FontData.font = value;
                if (isActiveAndEnabled) FontUpdateTracker.TrackText(this);
                SetAllDirty();
            }
        }

        public virtual string text
        {
            get => m_Text;
            set
            {
                if (string.IsNullOrEmpty(value))
                {
                    if (string.IsNullOrEmpty(m_Text)) return;
                    m_Text = "";
                    SetVerticesDirty();
                }
                else if (m_Text != value)
                {
                    m_Text = value;
                    SetVerticesDirty();
                    SetLayoutDirty();
                }
            }
        }

        public bool supportRichText
        {
            get => m_FontData.richText;
            set { if (m_FontData.richText != value) { m_FontData.richText = value; SetVerticesDirty(); SetLayoutDirty(); } }
        }

        public bool resizeTextForBestFit
        {
            get => m_FontData.bestFit;
            set { if (m_FontData.bestFit != value) { m_FontData.bestFit = value; SetVerticesDirty(); SetLayoutDirty(); } }
        }

        public int resizeTextMinSize
        {
            get => m_FontData.minSize;
            set { if (m_FontData.minSize != value) { m_FontData.minSize = value; SetVerticesDirty(); SetLayoutDirty(); } }
        }

        public int resizeTextMaxSize
        {
            get => m_FontData.maxSize;
            set { if (m_FontData.maxSize != value) { m_FontData.maxSize = value; SetVerticesDirty(); SetLayoutDirty(); } }
        }

        public TextAnchor alignment
        {
            get => m_FontData.alignment;
            set { if (m_FontData.alignment != value) { m_FontData.alignment = value; SetVerticesDirty(); SetLayoutDirty(); } }
        }

        public bool alignByGeometry
        {
            get => m_FontData.alignByGeometry;
            set { if (m_FontData.alignByGeometry != value) { m_FontData.alignByGeometry = value; SetVerticesDirty(); } }
        }

        public int fontSize
        {
            get => m_FontData.fontSize;
            set { if (m_FontData.fontSize != value) { m_FontData.fontSize = value; SetVerticesDirty(); SetLayoutDirty(); } }
        }

        public HorizontalWrapMode horizontalOverflow
        {
            get => m_FontData.horizontalOverflow;
            set { if (m_FontData.horizontalOverflow != value) { m_FontData.horizontalOverflow = value; SetVerticesDirty(); SetLayoutDirty(); } }
        }

        public VerticalWrapMode verticalOverflow
        {
            get => m_FontData.verticalOverflow;
            set { if (m_FontData.verticalOverflow != value) { m_FontData.verticalOverflow = value; SetVerticesDirty(); SetLayoutDirty(); } }
        }

        public float lineSpacing
        {
            get => m_FontData.lineSpacing;
            set { if (m_FontData.lineSpacing != value) { m_FontData.lineSpacing = value; SetVerticesDirty(); SetLayoutDirty(); } }
        }

        public FontStyle fontStyle
        {
            get => m_FontData.fontStyle;
            set { if (m_FontData.fontStyle != value) { m_FontData.fontStyle = value; SetVerticesDirty(); SetLayoutDirty(); } }
        }

        public float pixelsPerUnit
        {
            get
            {
                var localCanvas = canvas;
                if (!localCanvas) return 1f;
                if (!font || font.dynamic) return localCanvas.scaleFactor;
                if (m_FontData.fontSize <= 0 || font.fontSize <= 0) return 1f;
                return font.fontSize / (float)m_FontData.fontSize;
            }
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            cachedTextGenerator.Invalidate();
            FontUpdateTracker.TrackText(this);
        }

        protected override void OnDisable()
        {
            FontUpdateTracker.UntrackText(this);
            base.OnDisable();
        }

        protected override void UpdateGeometry()
        {
            if (font != null)
                base.UpdateGeometry();
        }

        public TextGenerationSettings GetGenerationSettings(Vector2 extents)
        {
            var settings = new TextGenerationSettings();
            settings.generationExtents = extents;
            if (font != null && font.dynamic)
            {
                settings.fontSize = m_FontData.fontSize;
                settings.resizeTextMinSize = m_FontData.minSize;
                settings.resizeTextMaxSize = m_FontData.maxSize;
            }
            settings.textAnchor = m_FontData.alignment;
            settings.alignByGeometry = m_FontData.alignByGeometry;
            settings.scaleFactor = pixelsPerUnit;
            settings.color = color;
            settings.font = font;
            settings.pivot = rectTransform.pivot;
            settings.richText = m_FontData.richText;
            settings.lineSpacing = m_FontData.lineSpacing;
            settings.fontStyle = m_FontData.fontStyle;
            settings.resizeTextForBestFit = m_FontData.bestFit;
            settings.updateBounds = false;
            settings.horizontalOverflow = m_FontData.horizontalOverflow;
            settings.verticalOverflow = m_FontData.verticalOverflow;
            return settings;
        }

        public static Vector2 GetTextAnchorPivot(TextAnchor anchor)
        {
            switch (anchor)
            {
                case TextAnchor.LowerLeft: return new Vector2(0, 0);
                case TextAnchor.LowerCenter: return new Vector2(0.5f, 0);
                case TextAnchor.LowerRight: return new Vector2(1, 0);
                case TextAnchor.MiddleLeft: return new Vector2(0, 0.5f);
                case TextAnchor.MiddleCenter: return new Vector2(0.5f, 0.5f);
                case TextAnchor.MiddleRight: return new Vector2(1, 0.5f);
                case TextAnchor.UpperLeft: return new Vector2(0, 1);
                case TextAnchor.UpperCenter: return new Vector2(0.5f, 1);
                case TextAnchor.UpperRight: return new Vector2(1, 1);
                default: return Vector2.zero;
            }
        }

        protected override void OnPopulateMesh(VertexHelper toFill)
        {
            if (font == null) return;
            m_DisableFontTextureRebuiltCallback = true;

            Vector2 extents = rectTransform.rect.size;
            var settings = GetGenerationSettings(extents);
            cachedTextGenerator.PopulateWithErrors(text, settings, gameObject);

            IList<UIVertex> verts = cachedTextGenerator.verts;
            float unitsPerPixel = 1f / pixelsPerUnit;
            int vertCount = verts.Count;

            if (vertCount <= 0)
            {
                toFill.Clear();
                m_DisableFontTextureRebuiltCallback = false;
                return;
            }

            Vector2 roundingOffset = new Vector2(verts[0].position.x, verts[0].position.y) * unitsPerPixel;
            roundingOffset = PixelAdjustPoint(roundingOffset) - roundingOffset;
            toFill.Clear();

            for (int i = 0; i < vertCount; ++i)
            {
                int tempVertsIndex = i & 3;
                m_TempVerts[tempVertsIndex] = verts[i];
                m_TempVerts[tempVertsIndex].position *= unitsPerPixel;
                m_TempVerts[tempVertsIndex].position.x += roundingOffset.x;
                m_TempVerts[tempVertsIndex].position.y += roundingOffset.y;
                if (tempVertsIndex == 3)
                    toFill.AddUIVertexQuad(m_TempVerts);
            }

            m_DisableFontTextureRebuiltCallback = false;
        }

        public virtual void CalculateLayoutInputHorizontal() { }
        public virtual void CalculateLayoutInputVertical() { }
        public virtual float minWidth => 0;
        public virtual float preferredWidth
        {
            get
            {
                var settings = GetGenerationSettings(Vector2.zero);
                return cachedTextGeneratorForLayout.GetPreferredWidth(m_Text, settings) / pixelsPerUnit;
            }
        }
        public virtual float flexibleWidth => -1;
        public virtual float minHeight => 0;
        public virtual float preferredHeight
        {
            get
            {
                var settings = GetGenerationSettings(new Vector2(GetPixelAdjustedRect().size.x, 0.0f));
                return cachedTextGeneratorForLayout.GetPreferredHeight(m_Text, settings) / pixelsPerUnit;
            }
        }
        public virtual float flexibleHeight => -1;
        public virtual int layoutPriority => 0;

        public override void OnRebuildRequested()
        {
            base.OnRebuildRequested();
            cachedTextGenerator.Invalidate();
        }

        protected override void Reset()
        {
            base.Reset();
            m_FontData = FontData.defaultFontData;
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            SetAllDirty();
        }
    }
}
