// Clean-room Unbound 3D TextMeshPro implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
using System;
using UnityEngine;
using UnityEngine.UI;

namespace TMPro
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshRenderer))]
    [RequireComponent(typeof(MeshFilter))]
    public partial class TextMeshPro : TMP_Text, ILayoutElement
    {
        protected TMP_SubMesh[] m_subTextObjects = new TMP_SubMesh[8];
        [SerializeField] internal int _SortingLayer;
        [SerializeField] internal int _SortingLayerID;
        [SerializeField] internal int _SortingOrder;
        [SerializeField] private bool m_hasFontAssetChanged;
        [SerializeField] private Renderer m_renderer;
        [SerializeField] private MaskingTypes m_maskType = MaskingTypes.MaskOff;

        private MeshFilter m_MeshFilter;
        private TextContainer m_TextContainer;

        public override event Action<TMP_TextInfo> OnPreRenderText;

        public override bool autoSizeTextContainer { get => m_autoSizeTextContainer; set => m_autoSizeTextContainer = value; }
        public MaskingTypes maskType { get => m_maskType; set { m_maskType = value; SetMaterialDirty(); } }
        public override Mesh mesh => EnsureMesh();

        public MeshFilter meshFilter
        {
            get
            {
                if (m_MeshFilter == null)
                {
                    m_MeshFilter = GetComponent<MeshFilter>();
                    if (m_MeshFilter == null)
                        m_MeshFilter = gameObject.AddComponent<MeshFilter>();
                }
                return m_MeshFilter;
            }
        }

        public new Renderer renderer
        {
            get
            {
                if (m_renderer == null)
                {
                    m_renderer = GetComponent<MeshRenderer>();
                    if (m_renderer == null)
                        m_renderer = gameObject.AddComponent<MeshRenderer>();
                }
                return m_renderer;
            }
        }

        public int sortingLayerID
        {
            get => renderer != null ? renderer.sortingLayerID : _SortingLayerID;
            set { _SortingLayerID = value; if (renderer != null) renderer.sortingLayerID = value; }
        }

        public int sortingOrder
        {
            get => renderer != null ? renderer.sortingOrder : _SortingOrder;
            set { _SortingOrder = value; if (renderer != null) renderer.sortingOrder = value; }
        }

        [Obsolete("The Text Container is now obsolete. Use the RectTransform instead.")]
        public TextContainer textContainer => m_TextContainer ?? (m_TextContainer = GetComponent<TextContainer>());

        public new Transform transform => base.transform;

        public TextMeshPro() { }

        protected override void Awake()
        {
            base.Awake();
            ConvertLegacyAlignmentIfNeeded();
            m_isAwake = true;
            if (GetComponent<RectTransform>() == null)
                gameObject.AddComponent<RectTransform>();
            _ = meshFilter;
            _ = renderer;
            LoadFontAsset();
        }

        internal override float TextUnitScale => 0.1f;

        // 3D TextMeshPro renders via MeshRenderer, not CanvasRenderer; never register it in Canvas GraphicRegistry.
        internal override bool RegisterWithGraphicRegistry => false;

        protected override void OnEnable()
        {
            base.OnEnable();
            LoadFontAsset();
            TMP_UpdateManager.RegisterActiveTextElement(this);
            SetActiveSubTextObjectRenderers(true);
            SetAllDirty();
        }

        protected override void OnDisable()
        {
            TMP_UpdateManager.UnRegisterActiveTextElement(this);
            TMP_UpdateManager.UnRegisterTextElementForRebuild(this);
            SetActiveSubTextObjectRenderers(false);
            base.OnDisable();
        }

        protected override void OnDestroy()
        {
            TMP_UpdateManager.UnRegisterActiveTextElement(this);
            TMP_UpdateManager.UnRegisterTextElementForRebuild(this);
            DestroySubMeshObjects();
            base.OnDestroy();
        }

        protected override void OnRectTransformDimensionsChange() { ComputeMarginSize(); MarkTextDirty(); }
        protected override void OnTransformParentChanged() => base.OnTransformParentChanged();
        protected override void OnDidApplyAnimationProperties() => MarkTextDirty();
        protected override void OnValidate() { base.OnValidate(); MarkTextDirty(); }
        protected override void Reset() { base.Reset(); m_fontSize = 36f; m_fontSizeBase = 36f; }

        public void CalculateLayoutInputHorizontal() => GetPreferredWidth();
        public void CalculateLayoutInputVertical() => GetPreferredHeight();

        protected override void InvokeOnPreRenderText(TMP_TextInfo info)
        {
            base.InvokeOnPreRenderText(info);
            OnPreRenderText?.Invoke(info);
        }

        internal override Material GetCandidateSharedMaterial()
        {
            if (m_sharedMaterial != null)
                return m_sharedMaterial;
            return renderer != null ? renderer.sharedMaterial : null;
        }

        private static Material ResolveRendererMaterial(TMP_FontAsset activeFont, Material candidate)
        {
            Material renderMat = ResolvePrimaryMaterial(activeFont, candidate);
            if (renderMat != null && activeFont != null && !DoesMaterialMatchFontAtlas(renderMat, activeFont))
            {
                Texture2D atlas0 = activeFont.GetAtlasTexture(0);
                if (atlas0 != null && renderMat.HasProperty(ShaderUtilities.ID_MainTex))
                    renderMat = TMP_MaterialManager.GetFallbackMaterial(activeFont, renderMat, 0);
            }
            return renderMat;
        }

        protected override void UploadMeshToRenderer(Mesh mesh, Material mat)
        {
            if (meshFilter != null)
                meshFilter.sharedMesh = mesh;
            if (renderer != null)
            {
                var activeFont = m_fontAsset != null ? m_fontAsset : TMP_Settings.defaultFontAsset;
                Material renderMat = ResolveRendererMaterial(activeFont, mat);
                if (renderMat != null && !ReferenceEquals(renderer.sharedMaterial, renderMat))
                    renderer.sharedMaterial = renderMat;
            }
        }

        internal override void UploadUpdatedMeshGeometry(Mesh mesh, int slotIndex)
        {
            if (slotIndex == 0)
            {
                if (meshFilter != null && !ReferenceEquals(meshFilter.sharedMesh, mesh))
                    meshFilter.sharedMesh = mesh;
            }
            else if (m_subTextObjects != null && slotIndex > 0 && slotIndex < m_subTextObjects.Length && m_subTextObjects[slotIndex] != null)
            {
                var mf = m_subTextObjects[slotIndex].meshFilter;
                if (mf != null && !ReferenceEquals(mf.sharedMesh, mesh))
                    mf.sharedMesh = mesh;
            }
        }

        private bool IsSubMeshAssigned(TMP_SubMesh candidate, int maxExclusive)
        {
            for (int k = 1; k < maxExclusive; k++)
            {
                if (ReferenceEquals(m_subTextObjects[k], candidate))
                    return true;
            }
            return false;
        }

        private TMP_SubMesh FindUnassignedChildSubMesh(int maxExclusive)
        {
            var t = transform;
            int childCount = t.childCount;
            for (int c = 0; c < childCount; c++)
            {
                var sub = t.GetChild(c).GetComponent<TMP_SubMesh>();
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
                TMP_SubMesh sub = m_subTextObjects[m];
                if (sub == null)
                {
                    sub = FindUnassignedChildSubMesh(m_subTextObjects.Length);
                    if (sub == null)
                    {
                        var matRef = new MaterialReference(m, fonts[m], slotSprite, materials[m], 0f);
                        sub = TMP_SubMesh.AddSubTextObject(this, matRef);
                    }
                    m_subTextObjects[m] = sub;
                }
                if (sub != null)
                {
                    int slotAtlasIdx = atlasIndices != null && m < atlasIndices.Length ? atlasIndices[m] : 0;
                    sub.ConfigureForSlot(this, fonts[m], slotSprite, materials[m], slotAtlasIdx);
                    if (!sub.gameObject.activeSelf)
                        sub.gameObject.SetActive(true);
                    if (sub.renderer != null && sub.renderer.enabled != enabled)
                        sub.renderer.enabled = enabled;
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
                    sub.UploadToRenderer(slotMi.mesh ?? sub.mesh, slotMi.material ?? sub.sharedMaterial);
                }
                else
                {
                    sub.UploadToRenderer(sub.mesh, sub.sharedMaterial);
                }
            }
        }

        public override void ForceMeshUpdate(bool ignoreActiveState = false, bool forceTextReparsing = false)
        {
            base.ForceMeshUpdate(ignoreActiveState, forceTextReparsing);
        }

        protected virtual void GenerateTextMesh() => GenerateTextMeshCore();

        public override void Rebuild(CanvasUpdate update)
        {
            if (update == CanvasUpdate.PreRender)
            {
                if (m_havePropertiesChanged)
                    GenerateTextMesh();
                if (m_isMaterialDirty)
                {
                    m_isMaterialDirty = false;
                    UpdateMaterial();
                }
            }
        }

        public override void ClearMesh(bool updateMesh) => base.ClearMesh(updateMesh);
        public override void ComputeMarginSize() => base.ComputeMarginSize();
        protected override void DestroySubMeshObjects()
        {
            if (m_subTextObjects == null) return;
            for (int m = 1; m < m_subTextObjects.Length; m++)
            {
                if (m_subTextObjects[m] != null)
                {
                    if (m_subTextObjects[m].renderer != null)
                        m_subTextObjects[m].renderer.enabled = false;
                    m_subTextObjects[m].DestroySelf();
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
        protected override Material[] GetSharedMaterials() => base.GetSharedMaterials();
        protected override Vector3[] GetTextContainerLocalCorners() => base.GetTextContainerLocalCorners();
        public override TMP_TextInfo GetTextInfo(string text) => base.GetTextInfo(text);
        protected override void LoadFontAsset()
        {
            base.LoadFontAsset();
            if (renderer != null && m_sharedMaterial != null)
            {
                var activeFont = m_fontAsset != null ? m_fontAsset : TMP_Settings.defaultFontAsset;
                Material renderMat = ResolveRendererMaterial(activeFont, m_sharedMaterial);
                if (renderMat != null && !ReferenceEquals(renderer.sharedMaterial, renderMat))
                    renderer.sharedMaterial = renderMat;
            }
        }
        protected override void SetActiveSubMeshes(bool state)
        {
            if (m_subTextObjects == null) return;
            for (int m = 1; m < m_subTextObjects.Length; m++)
            {
                if (m_subTextObjects[m] != null)
                    m_subTextObjects[m].gameObject.SetActive(state);
            }
        }
        protected void SetActiveSubTextObjectRenderers(bool state)
        {
            if (m_subTextObjects == null) return;
            for (int m = 1; m < m_subTextObjects.Length; m++)
            {
                if (m_subTextObjects[m] != null && m_subTextObjects[m].renderer != null)
                    m_subTextObjects[m].renderer.enabled = state;
            }
        }
        public override void SetAllDirty() { SetLayoutDirty(); SetVerticesDirty(); SetMaterialDirty(); }
        protected override void SetCulling() => base.SetCulling();
        protected override void SetFaceColor(Color32 color) => base.SetFaceColor(color);
        public override void SetLayoutDirty()
        {
            m_isLayoutDirty = true;
            if (IsActive())
                TMP_UpdateManager.RegisterTextElementForLayoutRebuild(this);
        }
        public void SetMask(MaskingTypes type, Vector4 maskCoords) { m_maskType = type; SetMaterialDirty(); }
        public void SetMask(MaskingTypes type, Vector4 maskCoords, float softnessX, float softnessY) { m_maskType = type; SetMaterialDirty(); }
        public override void SetMaterialDirty()
        {
            m_isMaterialDirty = true;
            if (IsActive())
                TMP_UpdateManager.RegisterTextElementForGraphicRebuild(this);
        }
        protected override void SetOutlineColor(Color32 color) => base.SetOutlineColor(color);
        protected override void SetOutlineThickness(float thickness) => base.SetOutlineThickness(thickness);
        protected override void SetShaderDepth() => base.SetShaderDepth();
        protected override void SetSharedMaterial(Material mat) => base.SetSharedMaterial(mat);
        protected override void SetSharedMaterials(Material[] materials) => base.SetSharedMaterials(materials);
        public override void SetVerticesDirty()
        {
            m_havePropertiesChanged = true;
            if (IsActive())
                TMP_UpdateManager.RegisterTextElementForGraphicRebuild(this);
        }
        public void UpdateFontAsset() => LoadFontAsset();
        public override void UpdateGeometry(Mesh mesh, int index)
        {
            if (index == 0)
                UploadMeshToRenderer(mesh, fontSharedMaterial);
            else if (m_subTextObjects != null && index > 0 && index < m_subTextObjects.Length && m_subTextObjects[index] != null)
                m_subTextObjects[index].UploadToRenderer(mesh, m_subTextObjects[index].sharedMaterial);
        }
        protected override void UpdateMaterial()
        {
            var activeFont = m_fontAsset != null ? m_fontAsset : TMP_Settings.defaultFontAsset;
            var mat = ResolvePrimaryMaterial(activeFont, GetCandidateSharedMaterial());
            if (activeFont != null)
                SyncResolvedSharedMaterial(mat);
            UploadMeshToRenderer(EnsureMesh(), mat);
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
                    sub.SetMaterialDirty();
                }
            }
        }
        public override void UpdateMeshPadding() => base.UpdateMeshPadding();
        public override void UpdateVertexData() => base.UpdateVertexData();
        public override void UpdateVertexData(TMP_VertexDataUpdateFlags flags) => base.UpdateVertexData(flags);
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
