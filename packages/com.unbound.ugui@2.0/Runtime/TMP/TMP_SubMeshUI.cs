// Clean-room Unbound TMP_SubMeshUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
using UnityEngine;
using UnityEngine.UI;

namespace TMPro
{
    [ExecuteAlways]
    [RequireComponent(typeof(CanvasRenderer))]
    public partial class TMP_SubMeshUI : MaskableGraphic
    {
        [SerializeField] private TMP_FontAsset m_fontAsset;
        [SerializeField] private TMP_SpriteAsset m_spriteAsset;
        [SerializeField] private Material m_material;
        [SerializeField] private Material m_sharedMaterial;
        [SerializeField] private bool m_isDefaultMaterial;
        [SerializeField] private float m_padding;
        [SerializeField] private TextMeshProUGUI m_TextComponent;
        [SerializeField] private int m_materialReferenceIndex;

        private Material m_fallbackMaterial;
        private Material m_fallbackSourceMaterial;
        private Mesh m_mesh;
        private CanvasRenderer m_LocalCanvasRenderer;
        private bool m_ratiosOffCached;
        private int m_atlasIndex;

        internal int AtlasIndex => m_atlasIndex;

        public Material fallbackMaterial { get => m_fallbackMaterial; set => m_fallbackMaterial = value; }
        public Material fallbackSourceMaterial { get => m_fallbackSourceMaterial; set => m_fallbackSourceMaterial = value; }
        public TMP_FontAsset fontAsset { get => m_fontAsset; set => m_fontAsset = value; }
        public bool isDefaultMaterial { get => m_isDefaultMaterial; set => m_isDefaultMaterial = value; }

        public override Texture mainTexture
        {
            get
            {
                if (m_spriteAsset != null && m_spriteAsset.spriteSheet != null)
                    return m_spriteAsset.spriteSheet;
                if (m_fontAsset != null)
                {
                    Texture atlasTex = m_fontAsset.GetAtlasTexture(m_atlasIndex);
                    if (atlasTex != null) return atlasTex;
                }
                Material mat = m_sharedMaterial ?? m_material;
                if (mat != null && mat.HasProperty(ShaderUtilities.ID_MainTex))
                {
                    Texture t = mat.GetTexture(ShaderUtilities.ID_MainTex);
                    if (t != null) return t;
                }
                return s_WhiteTexture;
            }
        }

        public override Material material
        {
            get => m_material ?? m_sharedMaterial;
            set
            {
                if (ReferenceEquals(m_material, value)) return;
                m_material = value;
                m_sharedMaterial = value;
                SetMaterialDirty();
            }
        }

        public override Material materialForRendering => GetModifiedMaterial(
            m_sharedMaterial ?? m_material
            ?? (m_spriteAsset != null ? m_spriteAsset.material : null)
            ?? (m_fontAsset != null ? m_fontAsset.material : null));

        public Mesh mesh
        {
            get
            {
                if (m_mesh == null)
                {
                    m_mesh = new Mesh();
                    m_mesh.hideFlags = HideFlags.HideAndDontSave;
                    m_mesh.name = "TMP_SubMeshUI_Mesh";
                }
                return m_mesh;
            }
            set => m_mesh = value;
        }

        public float padding { get => m_padding; set => m_padding = value; }

        public Material sharedMaterial
        {
            get => m_sharedMaterial;
            set
            {
                if (ReferenceEquals(m_sharedMaterial, value)) return;
                m_sharedMaterial = value;
                m_padding = GetPaddingForMaterial(value);
                SetMaterialDirty();
            }
        }

        public TMP_SpriteAsset spriteAsset { get => m_spriteAsset; set => m_spriteAsset = value; }
        public TMP_Text textComponent => m_TextComponent;

        private CanvasRenderer LocalCanvasRenderer
        {
            get
            {
                if (m_LocalCanvasRenderer == null)
                    TryGetComponent(out m_LocalCanvasRenderer);
                return m_LocalCanvasRenderer;
            }
        }

        public TMP_SubMeshUI() { }

        public static TMP_SubMeshUI AddSubTextObject(TextMeshProUGUI textComponent, MaterialReference materialReference)
        {
            if (textComponent == null)
                return null;

            string matName = materialReference.material != null
                ? materialReference.material.name
                : (materialReference.spriteAsset != null
                    ? materialReference.spriteAsset.name
                    : (materialReference.fontAsset != null ? materialReference.fontAsset.name : "SubMesh"));
            var go = new GameObject("TMP SubMeshUI [" + matName + "]", typeof(RectTransform), typeof(CanvasRenderer), typeof(TMP_SubMeshUI));
            go.layer = textComponent.gameObject.layer;

            var parentRt = textComponent.rectTransform;
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(textComponent.transform, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;
            rt.anchoredPosition = Vector2.zero;
            rt.pivot = parentRt != null ? parentRt.pivot : new Vector2(0.5f, 0.5f);
            rt.localPosition = Vector3.zero;
            rt.localRotation = Quaternion.identity;
            rt.localScale = Vector3.one;

            var sub = go.GetComponent<TMP_SubMeshUI>();
            sub.m_TextComponent = textComponent;
            sub.m_fontAsset = materialReference.fontAsset;
            sub.m_spriteAsset = materialReference.spriteAsset;
            sub.m_sharedMaterial = materialReference.material
                ?? (materialReference.spriteAsset != null ? materialReference.spriteAsset.material : null)
                ?? (materialReference.fontAsset != null ? materialReference.fontAsset.material : null);
            sub.m_isDefaultMaterial = materialReference.isDefaultMaterial;
            sub.m_materialReferenceIndex = materialReference.index;
            sub.m_padding = materialReference.padding;
            sub.raycastTarget = false;
            sub.maskable = textComponent.maskable;
            return sub;
        }

        internal void ConfigureForSlot(TextMeshProUGUI owner, int slotIndex, TMP_FontAsset font, TMP_SpriteAsset spriteAsset, Material mat, int atlasIndex = 0)
        {
            m_TextComponent = owner;
            m_materialReferenceIndex = slotIndex;
            m_fontAsset = font;
            m_atlasIndex = atlasIndex;
            m_spriteAsset = spriteAsset;
            m_material = null;
            Material resolved = mat
                ?? (spriteAsset != null ? spriteAsset.material : null)
                ?? (font != null ? font.material : null);
            if (!ReferenceEquals(m_sharedMaterial, resolved))
            {
                m_sharedMaterial = resolved;
                m_ratiosOffCached = resolved != null && spriteAsset == null && ShaderUtilities.HasRatiosOff(resolved);
            }
            m_padding = (spriteAsset == null && m_sharedMaterial != null)
                ? ShaderUtilities.GetPaddingCore(m_sharedMaterial, m_TextComponent != null && m_TextComponent.extraPadding,
                    m_ratiosOffCached || m_sharedMaterial.IsKeywordEnabled(ShaderUtilities.Keyword_Ratios))
                : 0f;
            raycastTarget = false;
            if (owner != null)
            {
                maskable = owner.maskable;
                var ownerRt = owner.rectTransform;
                var rt = rectTransform;
                if (ownerRt != null && rt != null && rt.pivot != ownerRt.pivot)
                    rt.pivot = ownerRt.pivot;
            }
        }

        internal void UploadMeshOnlyToCanvasRenderer(Mesh targetMesh)
        {
            if (!IsActive()) return;
            var cr = LocalCanvasRenderer;
            if (cr != null)
                cr.SetMesh(targetMesh);
        }

        internal void UploadToCanvasRenderer(Mesh targetMesh, Material mat, TMP_FontAsset font, TMP_SpriteAsset spriteAsset = null, int atlasIndex = 0)
        {
            if (!IsActive()) return;
            var cr = LocalCanvasRenderer;
            if (cr == null) return;
            cr.SetMesh(targetMesh);
            Material useMat = mat
                ?? m_sharedMaterial
                ?? (spriteAsset != null ? spriteAsset.material : null)
                ?? (font != null ? font.material : null);
            if (useMat != null)
            {
                cr.materialCount = 1;
                cr.SetMaterial(GetModifiedMaterial(useMat), 0);
                Texture tex = (spriteAsset != null ? spriteAsset.spriteSheet : null)
                    ?? (font != null ? (Texture)font.GetAtlasTexture(atlasIndex) : null)
                    ?? (useMat.HasProperty(ShaderUtilities.ID_MainTex) ? useMat.GetTexture(ShaderUtilities.ID_MainTex) : null)
                    ?? mainTexture;
                if (tex != null)
                    cr.SetTexture(tex);
            }
        }

        public override void Cull(Rect clipRect, bool validRect) => base.Cull(clipRect, validRect);
        public override Material GetModifiedMaterial(Material baseMaterial) => base.GetModifiedMaterial(baseMaterial);
        public float GetPaddingForMaterial() => GetPaddingForMaterial(m_sharedMaterial);
        public float GetPaddingForMaterial(Material mat) => mat != null ? ShaderUtilities.GetPadding(mat, m_TextComponent != null && m_TextComponent.extraPadding, m_TextComponent != null && m_TextComponent.isUsingBold) : 0f;

        protected override void OnEnable()
        {
            base.OnEnable();
            TryGetComponent(out m_LocalCanvasRenderer);
            if (m_TextComponent == null && transform.parent != null)
                m_TextComponent = transform.parent.GetComponent<TextMeshProUGUI>();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
        }

        protected override void OnDestroy()
        {
            if (m_mesh != null)
            {
                if (Application.isPlaying) Destroy(m_mesh);
                else DestroyImmediate(m_mesh);
                m_mesh = null;
            }
            base.OnDestroy();
        }

        protected override void OnTransformParentChanged() => base.OnTransformParentChanged();

        public override void Rebuild(CanvasUpdate update)
        {
            if (update == CanvasUpdate.PreRender)
                UpdateMaterial();
        }

        public override void RecalculateClipping() => base.RecalculateClipping();

        public void RefreshMaterial()
        {
            UpdateMaterial();
        }

        public override void SetAllDirty()
        {
            SetMaterialDirty();
        }

        public override void SetLayoutDirty() { }

        public override void SetMaterialDirty()
        {
            if (!IsActive()) return;
            UpdateMaterial();
        }

        public void SetPivotDirty()
        {
            if (m_TextComponent != null && m_TextComponent.rectTransform != null && rectTransform != null)
                rectTransform.pivot = m_TextComponent.rectTransform.pivot;
        }

        public override void SetVerticesDirty() { }

        protected override void UpdateGeometry()
        {
            // Geometry is populated and uploaded by parent TextMeshProUGUI.
        }

        protected override void UpdateMaterial()
        {
            var cr = LocalCanvasRenderer;
            if (cr == null) return;
            Material mat = m_sharedMaterial ?? m_material
                ?? (m_spriteAsset != null ? m_spriteAsset.material : null)
                ?? (m_fontAsset != null ? m_fontAsset.material : null);
            if (mat != null)
            {
                cr.materialCount = 1;
                cr.SetMaterial(GetModifiedMaterial(mat), 0);
                Texture tex = mainTexture;
                if (tex != null)
                    cr.SetTexture(tex);
            }
        }

        public void UpdateMeshPadding(bool isExtraPadding, bool isUsingBold)
        {
            m_padding = m_sharedMaterial != null ? ShaderUtilities.GetPadding(m_sharedMaterial, isExtraPadding, isUsingBold) : 0f;
        }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
