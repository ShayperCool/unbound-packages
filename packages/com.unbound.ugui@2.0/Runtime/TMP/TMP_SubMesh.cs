// Clean-room Unbound 3D TMP_SubMesh implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
using UnityEngine;

namespace TMPro
{
    [ExecuteAlways]
    [RequireComponent(typeof(MeshRenderer))]
    [RequireComponent(typeof(MeshFilter))]
    public partial class TMP_SubMesh : MonoBehaviour
    {
        [SerializeField] private TMP_FontAsset m_fontAsset;
        [SerializeField] private TMP_SpriteAsset m_spriteAsset;
        [SerializeField] private Material m_material;
        [SerializeField] private Material m_sharedMaterial;
        [SerializeField] private bool m_isDefaultMaterial;
        [SerializeField] private float m_padding;
        private bool m_ratiosOffCached;
        [SerializeField] private Renderer m_renderer;
        [SerializeField] private TextMeshPro m_TextComponent;

        private Material m_fallbackMaterial;
        private Material m_fallbackSourceMaterial;
        private Mesh m_mesh;
        private MeshFilter m_meshFilter;
        private int m_atlasIndex;

        internal int AtlasIndex => m_atlasIndex;

        public Material fallbackMaterial { get => m_fallbackMaterial; set => m_fallbackMaterial = value; }
        public Material fallbackSourceMaterial { get => m_fallbackSourceMaterial; set => m_fallbackSourceMaterial = value; }
        public TMP_FontAsset fontAsset { get => m_fontAsset; set => m_fontAsset = value; }
        public bool isDefaultMaterial { get => m_isDefaultMaterial; set => m_isDefaultMaterial = value; }
        public Material material { get => m_material ?? m_sharedMaterial; set { m_material = value; m_sharedMaterial = value; UpdateMaterial(); } }

        public Mesh mesh
        {
            get
            {
                if (m_mesh == null)
                {
                    m_mesh = new Mesh();
                    m_mesh.hideFlags = HideFlags.HideAndDontSave;
                    m_mesh.name = "TMP_SubMesh_Mesh";
                }
                return m_mesh;
            }
            set => m_mesh = value;
        }

        public MeshFilter meshFilter
        {
            get
            {
                if (m_meshFilter == null)
                    m_meshFilter = GetComponent<MeshFilter>();
                return m_meshFilter;
            }
        }

        public float padding { get => m_padding; set => m_padding = value; }

        public Renderer renderer
        {
            get
            {
                if (m_renderer == null)
                    m_renderer = GetComponent<MeshRenderer>();
                return m_renderer;
            }
        }

        public Material sharedMaterial { get => m_sharedMaterial; set { m_sharedMaterial = value; UpdateMaterial(); } }
        public TMP_SpriteAsset spriteAsset { get => m_spriteAsset; set => m_spriteAsset = value; }
        public TMP_Text textComponent => m_TextComponent;

        public TMP_SubMesh() { }

        public static TMP_SubMesh AddSubTextObject(TextMeshPro textComponent, MaterialReference materialReference)
        {
            if (textComponent == null)
                return null;

            string matName = materialReference.material != null
                ? materialReference.material.name
                : (materialReference.spriteAsset != null
                    ? materialReference.spriteAsset.name
                    : (materialReference.fontAsset != null ? materialReference.fontAsset.name : "SubMesh"));
            var go = new GameObject("TMP SubMesh [" + matName + "]", typeof(MeshFilter), typeof(MeshRenderer), typeof(TMP_SubMesh));
            go.layer = textComponent.gameObject.layer;
            go.transform.SetParent(textComponent.transform, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            var sub = go.GetComponent<TMP_SubMesh>();
            sub.m_TextComponent = textComponent;
            sub.m_fontAsset = materialReference.fontAsset;
            sub.m_spriteAsset = materialReference.spriteAsset;
            sub.m_sharedMaterial = materialReference.material
                ?? (materialReference.spriteAsset != null ? materialReference.spriteAsset.material : null)
                ?? (materialReference.fontAsset != null ? materialReference.fontAsset.material : null);
            sub.m_isDefaultMaterial = materialReference.isDefaultMaterial;
            sub.m_padding = materialReference.padding;
            return sub;
        }

        internal void ConfigureForSlot(TextMeshPro owner, TMP_FontAsset font, TMP_SpriteAsset spriteAsset, Material mat, int atlasIndex = 0)
        {
            m_TextComponent = owner;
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
        }

        private Material ResolveMaterialForAtlas(Material candidate)
        {
            if (candidate == null || m_spriteAsset != null || m_fontAsset == null || m_atlasIndex < 0)
                return candidate;
            Texture2D expectedTex = m_fontAsset.GetAtlasTexture(m_atlasIndex);
            if (expectedTex != null && candidate.HasProperty(ShaderUtilities.ID_MainTex))
            {
                Texture curTex = candidate.GetTexture(ShaderUtilities.ID_MainTex);
                if (!ReferenceEquals(curTex, expectedTex))
                    return TMP_MaterialManager.GetFallbackMaterial(m_fontAsset, candidate, m_atlasIndex);
            }
            return candidate;
        }

        internal void UploadToRenderer(Mesh targetMesh, Material mat)
        {
            if (meshFilter != null)
                meshFilter.sharedMesh = targetMesh;
            Material useMat = ResolveMaterialForAtlas(
                mat ?? m_sharedMaterial
                ?? (m_spriteAsset != null ? m_spriteAsset.material : null)
                ?? (m_fontAsset != null ? m_fontAsset.material : null));
            if (renderer != null && useMat != null)
                renderer.sharedMaterial = useMat;
        }

        public void DestroySelf()
        {
            if (Application.isPlaying) Destroy(gameObject);
            else DestroyImmediate(gameObject);
        }

        private void OnDestroy()
        {
            if (m_mesh != null)
            {
                if (Application.isPlaying) Destroy(m_mesh);
                else DestroyImmediate(m_mesh);
                m_mesh = null;
            }
        }

        public float GetPaddingForMaterial() => m_sharedMaterial != null ? ShaderUtilities.GetPadding(m_sharedMaterial, m_TextComponent != null && m_TextComponent.extraPadding, m_TextComponent != null && m_TextComponent.isUsingBold) : 0f;
        public void SetMaterialDirty() => UpdateMaterial();
        public void SetVerticesDirty() { }

        protected void UpdateMaterial()
        {
            Material mat = ResolveMaterialForAtlas(
                m_sharedMaterial ?? m_material
                ?? (m_spriteAsset != null ? m_spriteAsset.material : null)
                ?? (m_fontAsset != null ? m_fontAsset.material : null));
            if (renderer != null && mat != null)
                renderer.sharedMaterial = mat;
        }

        public void UpdateMeshPadding(bool isExtraPadding, bool isUsingBold)
        {
            m_padding = m_sharedMaterial != null ? ShaderUtilities.GetPadding(m_sharedMaterial, isExtraPadding, isUsingBold) : 0f;
        }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
