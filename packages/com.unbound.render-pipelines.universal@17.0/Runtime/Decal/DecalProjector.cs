using UnityEngine;

namespace UnityEngine.Rendering.Universal
{
    [ExecuteAlways]
    public partial class DecalProjector : MonoBehaviour
    {
        [SerializeField] private Material m_Material = null;
        [SerializeField] private float m_DrawDistance = 1000.0f;
        [SerializeField] private float m_FadeScale = 0.9f;
        [SerializeField] private float m_StartAngleFade = 180.0f;
        [SerializeField] private float m_EndAngleFade = 180.0f;
        [SerializeField] private Vector2 m_UVScale = Vector2.one;
        [SerializeField] private Vector2 m_UVBias = Vector2.zero;
        [SerializeField] private uint m_DecalLayerMask = 1u;
        [SerializeField] private DecalScaleMode m_ScaleMode = DecalScaleMode.ScaleInvariant;
        [SerializeField] internal Vector3 m_Offset = new Vector3(0f, 0f, 0.5f);
        [SerializeField] internal Vector3 m_Size = new Vector3(1f, 1f, 1f);
        [SerializeField] private float m_FadeFactor = 1.0f;

        public Material material { get => m_Material; set => m_Material = value; }
        public float drawDistance { get => m_DrawDistance; set => m_DrawDistance = Mathf.Max(0f, value); }
        public float fadeScale { get => m_FadeScale; set => m_FadeScale = Mathf.Clamp01(value); }
        public float startAngleFade { get => m_StartAngleFade; set => m_StartAngleFade = Mathf.Clamp(value, 0f, 180f); }
        public float endAngleFade { get => m_EndAngleFade; set => m_EndAngleFade = Mathf.Clamp(value, m_StartAngleFade, 180f); }
        public Vector2 uvScale { get => m_UVScale; set => m_UVScale = value; }
        public Vector2 uvBias { get => m_UVBias; set => m_UVBias = value; }
        public uint renderingLayerMask { get => m_DecalLayerMask; set => m_DecalLayerMask = value; }
        public DecalScaleMode scaleMode { get => m_ScaleMode; set => m_ScaleMode = value; }
        public Vector3 pivot { get => m_Offset; set => m_Offset = value; }
        public Vector3 size { get => m_Size; set => m_Size = value; }
        public float fadeFactor { get => m_FadeFactor; set => m_FadeFactor = Mathf.Clamp01(value); }

        public DecalProjector() { }
        public bool IsValid() => m_Material != null;
    }
}
