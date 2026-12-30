// Clean-room Unbound TextMeshProUGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
using System;
using UnityEngine;
using UnityEngine.UI;

namespace TMPro
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    [RequireComponent(typeof(CanvasRenderer))]
    public partial class TextMeshProUGUI : TMP_Text, ILayoutElement
    {
        protected TMP_SubMeshUI[] m_subTextObjects = new TMP_SubMeshUI[8];
        [SerializeField] private bool m_hasFontAssetChanged;
        [SerializeField] private Material m_baseMaterial;
        [SerializeField] private Vector4 m_maskOffset;

        private CanvasRenderer m_LocalCanvasRenderer;

        public override event Action<TMP_TextInfo> OnPreRenderText;

        public override bool autoSizeTextContainer { get => m_autoSizeTextContainer; set => m_autoSizeTextContainer = value; }
        public new CanvasRenderer canvasRenderer
        {
            get
            {
                if (m_LocalCanvasRenderer == null)
                    TryGetComponent(out m_LocalCanvasRenderer);
                return m_LocalCanvasRenderer;
            }
        }
        public Vector4 maskOffset { get => m_maskOffset; set { m_maskOffset = value; SetMaterialDirty(); } }
        public override Material materialForRendering
        {
            get
            {
                var activeFont = m_fontAsset != null ? m_fontAsset : TMP_Settings.defaultFontAsset;
                return GetModifiedMaterial(ResolvePrimaryMaterial(activeFont, GetCandidateSharedMaterial()));
            }
        }
        public override Mesh mesh => EnsureMesh();

        public TextMeshProUGUI() { }

        protected override void Awake()
        {
            base.Awake();
            ConvertLegacyAlignmentIfNeeded();
            m_isAwake = true;
            TryGetComponent(out m_LocalCanvasRenderer);
            LoadFontAsset();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            TryGetComponent(out m_LocalCanvasRenderer);
            LoadFontAsset();
            TMP_UpdateManager.RegisterActiveTextElement(this);
            if (m_subTextObjects != null)
            {
                for (int m = 1; m < m_subTextObjects.Length; m++)
                {
                    if (m_subTextObjects[m] != null)
                        m_subTextObjects[m].enabled = true;
                }
            }
            SetAllDirty();
        }

        protected override void OnDisable()
        {
            TMP_UpdateManager.UnRegisterActiveTextElement(this);
            TMP_UpdateManager.UnRegisterTextElementForRebuild(this);
            if (m_subTextObjects != null)
            {
                for (int m = 1; m < m_subTextObjects.Length; m++)
                {
                    if (m_subTextObjects[m] != null)
                        m_subTextObjects[m].enabled = false;
                }
            }
            base.OnDisable();
        }

        protected override void OnDestroy()
        {
            TMP_UpdateManager.UnRegisterActiveTextElement(this);
            TMP_UpdateManager.UnRegisterTextElementForRebuild(this);
            DestroySubMeshObjects();
            base.OnDestroy();
        }

        protected override void OnRectTransformDimensionsChange()
        {
            if (!gameObject.activeInHierarchy) return;
            ComputeMarginSize();
            MarkTextDirty();
        }

        protected override void OnTransformParentChanged() => base.OnTransformParentChanged();
        protected override void OnCanvasHierarchyChanged() => base.OnCanvasHierarchyChanged();
        protected override void OnDidApplyAnimationProperties() => MarkTextDirty();
        protected override void OnValidate() { base.OnValidate(); MarkTextDirty(); }
        protected override void Reset() { base.Reset(); m_fontSize = 36f; m_fontSizeBase = 36f; }

        public void CalculateLayoutInputHorizontal()
        {
            GetPreferredWidth();
        }

        public void CalculateLayoutInputVertical()
        {
            GetPreferredHeight();
        }

        internal override float GetSdfLossyScale()
        {
            if (m_IsTextObjectScaleStatic || rectTransform == null)
                return 1f;
            float sy = Mathf.Abs(rectTransform.lossyScale.y);
            if (!(sy > 1e-5f) || float.IsInfinity(sy))
                return 1f;
            var root = canvas != null ? canvas.rootCanvas : null;
            if (root != null &&
                (root.renderMode == RenderMode.ScreenSpaceOverlay ||
                 (root.renderMode == RenderMode.ScreenSpaceCamera && root.worldCamera == null)))
            {
                float rootSy = Mathf.Abs(root.transform.lossyScale.y);
                if (rootSy > 1e-5f && !float.IsInfinity(rootSy))
                    return sy / rootSy;
                if (root.scaleFactor > 1e-5f && !float.IsInfinity(root.scaleFactor))
                    return sy / root.scaleFactor;
            }
            return sy;
        }

        internal override void UploadUpdatedMeshGeometry(Mesh mesh, int slotIndex)
        {
            if (slotIndex == 0)
            {
                var cr = canvasRenderer;
                if (cr != null)
                    cr.SetMesh(mesh);
            }
            else if (m_subTextObjects != null && slotIndex > 0 && slotIndex < m_subTextObjects.Length && m_subTextObjects[slotIndex] != null)
            {
                m_subTextObjects[slotIndex].UploadMeshOnlyToCanvasRenderer(mesh);
            }
        }

        protected override void InvokeOnPreRenderText(TMP_TextInfo info)
        {
            base.InvokeOnPreRenderText(info);
            OnPreRenderText?.Invoke(info);
        }

        internal override Material GetCandidateSharedMaterial() => m_sharedMaterial != null ? m_sharedMaterial : m_baseMaterial;

        internal override void SyncResolvedSharedMaterial(Material resolved)
        {
            base.SyncResolvedSharedMaterial(resolved);
            m_baseMaterial = resolved;
        }

        protected override void UploadMeshToRenderer(Mesh mesh, Material mat)
        {
            var cr = canvasRenderer;
            if (cr == null) return;
            cr.SetMesh(mesh);
            var activeFont = m_fontAsset != null ? m_fontAsset : TMP_Settings.defaultFontAsset;
            Material renderMat = ResolvePrimaryMaterial(activeFont, mat);
            if (renderMat != null)
            {
                cr.materialCount = 1;
                cr.SetMaterial(GetModifiedMaterial(renderMat), 0);
                Texture atlasTex = (activeFont != null ? (Texture)activeFont.GetAtlasTexture(0) : null)
                    ?? (renderMat.HasProperty(ShaderUtilities.ID_MainTex) ? renderMat.GetTexture(ShaderUtilities.ID_MainTex) : null);
                if (atlasTex != null)
                    cr.SetTexture(atlasTex);
            }
        }

        private bool IsSubMeshAssigned(TMP_SubMeshUI candidate, int maxExclusive)
        {
            for (int k = 1; k < maxExclusive; k++)
            {
                if (ReferenceEquals(m_subTextObjects[k], candidate))
                    return true;
            }
            return false;
        }

        private TMP_SubMeshUI FindUnassignedChildSubMesh(int maxExclusive)
        {
            var t = transform;
            int childCount = t.childCount;
            for (int c = 0; c < childCount; c++)
            {
                var sub = t.GetChild(c).GetComponent<TMP_SubMeshUI>();
                if (sub != null && !IsSubMeshAssigned(sub, maxExclusive))
                    return sub;
            }
            return null;
        }

        internal override void SyncSubMeshes(int materialCount, TMP_FontAsset[] fonts, TMP_SpriteAsset[] spriteAssets, Material[] materials, int[] atlasIndices)
        {
            if (m_subTextObjects == null || m_subTextObjects.Length < materialCount)
                Array.Resize(ref m_subTextObjects, Mathf.Max(8, materialCount));

            for (int m = 1; m < materialCount; m++)
            {
                TMP_SpriteAsset slotSprite = spriteAssets != null && m < spriteAssets.Length ? spriteAssets[m] : null;
                TMP_SubMeshUI sub = m_subTextObjects[m];
                if (sub == null)
                {
                    sub = FindUnassignedChildSubMesh(m_subTextObjects.Length);
                    if (sub == null)
                    {
                        var matRef = new MaterialReference(m, fonts[m], slotSprite, materials[m], 0f);
                        sub = TMP_SubMeshUI.AddSubTextObject(this, matRef);
                    }
                    m_subTextObjects[m] = sub;
                }
                if (sub != null)
                {
                    int slotAtlasIdx = atlasIndices != null && m < atlasIndices.Length ? atlasIndices[m] : 0;
                    sub.ConfigureForSlot(this, m, fonts[m], slotSprite, materials[m], slotAtlasIdx);
                    if (!sub.gameObject.activeSelf)
                        sub.gameObject.SetActive(true);
                    if (sub.enabled != enabled)
                        sub.enabled = enabled;
                }
            }

            // Unused slots >= materialCount have their vertex buffers zeroed by TMP_TextEngine
            // without calling Mesh.Clear(), preserving index buffers for zero-alloc reuse.
        }

        internal override Mesh GetSubMesh(int slotIndex)
        {
            if (m_subTextObjects != null && slotIndex > 0 && slotIndex < m_subTextObjects.Length && m_subTextObjects[slotIndex] != null)
                return m_subTextObjects[slotIndex].mesh;
            return null;
        }

        internal override void UploadSubMeshesToRenderers(TMP_TextInfo info)
        {
            if (m_subTextObjects == null) return;
            int activeCount = info != null ? info.materialCount : 1;
            for (int m = 1; m < m_subTextObjects.Length; m++)
            {
                var sub = m_subTextObjects[m];
                if (sub == null) continue;
                if (info != null && m < activeCount && info.meshInfo != null && m < info.meshInfo.Length)
                {
                    ref var slotMi = ref info.meshInfo[m];
                    sub.UploadToCanvasRenderer(slotMi.mesh ?? sub.mesh, slotMi.material ?? sub.sharedMaterial, sub.fontAsset, sub.spriteAsset, sub.AtlasIndex);
                }
                else
                {
                    sub.UploadToCanvasRenderer(sub.mesh, sub.sharedMaterial, sub.fontAsset, sub.spriteAsset, sub.AtlasIndex);
                }
            }
        }

        public override void ForceMeshUpdate(bool ignoreActiveState = false, bool forceTextReparsing = false)
        {
            base.ForceMeshUpdate(ignoreActiveState, forceTextReparsing);
        }

        protected virtual void GenerateTextMesh()
        {
            GenerateTextMeshCore();
        }

        public override void Rebuild(CanvasUpdate update)
        {
            if (update == CanvasUpdate.Prelayout && m_autoSizeTextContainer)
                ComputeMarginSize();

            if (update == CanvasUpdate.PreRender)
            {
                if (m_havePropertiesChanged)
                    GenerateTextMesh();
                UpdateMaterial();
            }
        }

        protected override void UpdateMaterial()
        {
            var cr = canvasRenderer;
            if (cr == null) return;
            var activeFont = m_fontAsset != null ? m_fontAsset : TMP_Settings.defaultFontAsset;
            var mat = ResolvePrimaryMaterial(activeFont, GetCandidateSharedMaterial());
            if (activeFont != null)
                SyncResolvedSharedMaterial(mat);
            if (mat != null)
            {
                cr.materialCount = 1;
                cr.SetMaterial(GetModifiedMaterial(mat), 0);
                Texture atlasTex = (activeFont != null ? (Texture)activeFont.GetAtlasTexture(0) : null)
                    ?? (mat.HasProperty(ShaderUtilities.ID_MainTex) ? mat.GetTexture(ShaderUtilities.ID_MainTex) : null);
                if (atlasTex != null)
                    cr.SetTexture(atlasTex);
            }
            if (m_subTextObjects != null)
            {
                for (int m = 1; m < m_subTextObjects.Length; m++)
                {
                    var sub = m_subTextObjects[m];
                    if (sub == null) continue;
                    bool inheritsPrimaryMat = sub.fontAsset != null && (
                        (activeFont != null && ReferenceEquals(sub.fontAsset, activeFont) && sub.AtlasIndex > 0) ||
                        sub.fontAsset.material == null);
                    if (mat != null && inheritsPrimaryMat)
                    {
                        Material updatedSubMat = TMP_MaterialManager.GetFallbackMaterial(sub.fontAsset, mat, sub.AtlasIndex);
                        if (!ReferenceEquals(sub.sharedMaterial, updatedSubMat))
                        {
                            sub.sharedMaterial = updatedSubMat;
                            if (m_textInfo != null && m_textInfo.meshInfo != null && m < m_textInfo.meshInfo.Length)
                                m_textInfo.meshInfo[m].material = updatedSubMat;
                            continue;
                        }
                    }
                    sub.RefreshMaterial();
                }
            }
        }

        public override void ClearMesh() => base.ClearMesh(true);
        public override void ComputeMarginSize() => base.ComputeMarginSize();
        public override void Cull(Rect clipRect, bool validRect) => base.Cull(clipRect, validRect);
        protected override void DestroySubMeshObjects()
        {
            if (m_subTextObjects == null) return;
            for (int m = 1; m < m_subTextObjects.Length; m++)
            {
                if (m_subTextObjects[m] != null)
                {
                    m_subTextObjects[m].enabled = false;
                    if (Application.isPlaying) Destroy(m_subTextObjects[m].gameObject);
                    else DestroyImmediate(m_subTextObjects[m].gameObject);
                    m_subTextObjects[m] = null;
                }
            }
        }
        protected override Bounds GetCompoundBounds()
        {
            if (m_subTextObjects == null) return base.GetCompoundBounds();
            bool hasBounds = false;
            Bounds combined = default;
            if (m_textInfo != null && m_textInfo.meshInfo != null && m_textInfo.meshInfo.Length > 0 && m_textInfo.meshInfo[0].vertexCount > 0 && m_mesh != null)
            {
                combined = m_mesh.bounds;
                hasBounds = true;
            }
            int limit = m_textInfo != null ? Math.Min(m_textInfo.materialCount, m_subTextObjects.Length) : m_subTextObjects.Length;
            for (int m = 1; m < limit; m++)
            {
                var sub = m_subTextObjects[m];
                if (sub != null && sub.mesh != null && m_textInfo != null && m < m_textInfo.meshInfo.Length && m_textInfo.meshInfo[m].vertexCount > 0)
                {
                    if (!hasBounds) { combined = sub.mesh.bounds; hasBounds = true; }
                    else combined.Encapsulate(sub.mesh.bounds);
                }
            }
            return hasBounds ? combined : base.GetCompoundBounds();
        }
        protected override Material GetMaterial(Material mat) => base.GetMaterial(mat);
        protected override Material[] GetMaterials(Material[] mats) => base.GetMaterials(mats);
        public override Material GetModifiedMaterial(Material baseMaterial) => base.GetModifiedMaterial(baseMaterial);
        protected override Material[] GetSharedMaterials() => base.GetSharedMaterials();
        protected override Vector3[] GetTextContainerLocalCorners() => base.GetTextContainerLocalCorners();
        public override TMP_TextInfo GetTextInfo(string text) => base.GetTextInfo(text);
        protected override void InternalCrossFadeAlpha(float alpha, float duration, bool ignoreTimeScale) => base.InternalCrossFadeAlpha(alpha, duration, ignoreTimeScale);
        protected override void InternalCrossFadeColor(Color targetColor, float duration, bool ignoreTimeScale, bool useAlpha) => base.InternalCrossFadeColor(targetColor, duration, ignoreTimeScale, useAlpha);
        protected override void LoadFontAsset() => base.LoadFontAsset();
        public override void RecalculateClipping() => base.RecalculateClipping();
        protected override void SetActiveSubMeshes(bool state)
        {
            if (m_subTextObjects == null) return;
            for (int m = 1; m < m_subTextObjects.Length; m++)
            {
                if (m_subTextObjects[m] != null)
                    m_subTextObjects[m].gameObject.SetActive(state);
            }
        }
        public override void SetAllDirty() { SetLayoutDirty(); SetVerticesDirty(); SetMaterialDirty(); }
        protected override void SetCulling() => base.SetCulling();
        protected override void SetFaceColor(Color32 color) => base.SetFaceColor(color);
        public override void SetLayoutDirty() { if (this == null) return; m_isLayoutDirty = true; base.SetLayoutDirty(); }
        public override void SetMaterialDirty() { if (this == null) return; m_isMaterialDirty = true; base.SetMaterialDirty(); }
        protected override void SetOutlineColor(Color32 color) => base.SetOutlineColor(color);
        protected override void SetOutlineThickness(float thickness) => base.SetOutlineThickness(thickness);
        protected override void SetShaderDepth() => base.SetShaderDepth();
        protected override void SetSharedMaterial(Material mat) { m_baseMaterial = mat; base.SetSharedMaterial(mat); }
        protected override void SetSharedMaterials(Material[] materials) => base.SetSharedMaterials(materials);
        public override void SetVerticesDirty() { if (this == null) return; m_havePropertiesChanged = true; base.SetVerticesDirty(); }
        public void UpdateFontAsset() => LoadFontAsset();
        public override void UpdateGeometry(Mesh mesh, int index)
        {
            if (index == 0)
                UploadMeshToRenderer(mesh, fontSharedMaterial);
            else if (m_subTextObjects != null && index > 0 && index < m_subTextObjects.Length && m_subTextObjects[index] != null)
                m_subTextObjects[index].UploadToCanvasRenderer(mesh, m_subTextObjects[index].sharedMaterial, m_subTextObjects[index].fontAsset, m_subTextObjects[index].spriteAsset, m_subTextObjects[index].AtlasIndex);
        }
        public override void UpdateMeshPadding() => base.UpdateMeshPadding();
        public override void UpdateVertexData() => base.UpdateVertexData();
        public override void UpdateVertexData(TMP_VertexDataUpdateFlags flags) => base.UpdateVertexData(flags);
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
