using System.Collections.Generic;

namespace UnityEngine.VFX.Utility
{
    [VFXBinder("Point Cache/Hierarchy to Attribute Map")]
    internal class VFXHierarchyAttributeMapBinder : VFXBinderBase
    {
        public enum RadiusMode
        {
            Fixed = 0,
            Interpolate = 1
        }

        [VFXPropertyBinding("System.UInt32"), SerializeField]
        protected ExposedProperty m_BoneCount = "BoneCount";

        [VFXPropertyBinding("UnityEngine.Texture2D"), SerializeField]
        protected ExposedProperty m_PositionMap = "PositionMap";

        [VFXPropertyBinding("UnityEngine.Texture2D"), SerializeField]
        protected ExposedProperty m_TargetPositionMap = "TargetPositionMap";

        [VFXPropertyBinding("UnityEngine.Texture2D"), SerializeField]
        protected ExposedProperty m_RadiusPositionMap = "RadiusPositionMap";

        public Transform HierarchyRoot = null;
        public float DefaultRadius = 0.1f;
        public uint MaximumDepth = 3;
        public RadiusMode Radius = RadiusMode.Fixed;

        private Texture2D m_PosTex;
        private Texture2D m_TargetTex;
        private Texture2D m_RadiusTex;
        private readonly List<(Vector3 src, Vector3 dst, float r)> m_Bones = new List<(Vector3, Vector3, float)>(32);
        private Color[] m_PosPixels;
        private Color[] m_TargetPixels;
        private Color[] m_RadiusPixels;

        protected override void OnDestroy()
        {
            base.OnDestroy();
            DestroyTex(ref m_PosTex);
            DestroyTex(ref m_TargetTex);
            DestroyTex(ref m_RadiusTex);
            m_Bones.Clear();
            m_PosPixels = null;
            m_TargetPixels = null;
            m_RadiusPixels = null;
        }

        private static void DestroyTex(ref Texture2D tex)
        {
            if (tex != null)
            {
                if (Application.isPlaying) Destroy(tex);
                else DestroyImmediate(tex);
                tex = null;
            }
        }

        public override bool IsValid(VisualEffect component)
        {
            return HierarchyRoot != null
                && m_BoneCount != null && m_PositionMap != null && m_TargetPositionMap != null && m_RadiusPositionMap != null
                && component.HasUInt((int)m_BoneCount)
                && component.HasTexture((int)m_PositionMap)
                && component.HasTexture((int)m_TargetPositionMap)
                && component.HasTexture((int)m_RadiusPositionMap);
        }

        public override void UpdateBinding(VisualEffect component)
        {
            m_Bones.Clear();
            CollectBones(HierarchyRoot, 0, m_Bones);
            int count = m_Bones.Count;
            component.SetUInt((int)m_BoneCount, (uint)count);
            if (count == 0) return;

            EnsureTex(ref m_PosTex, count);
            EnsureTex(ref m_TargetTex, count);
            EnsureTex(ref m_RadiusTex, count);

            if (m_PosPixels == null || m_PosPixels.Length != count)
            {
                m_PosPixels = new Color[count];
                m_TargetPixels = new Color[count];
                m_RadiusPixels = new Color[count];
            }

            for (int i = 0; i < count; i++)
            {
                var b = m_Bones[i];
                m_PosPixels[i] = new Color(b.src.x, b.src.y, b.src.z, 1f);
                m_TargetPixels[i] = new Color(b.dst.x, b.dst.y, b.dst.z, 1f);
                m_RadiusPixels[i] = new Color(b.r, 0f, 0f, 1f);
            }
            m_PosTex.SetPixels(m_PosPixels);
            m_TargetTex.SetPixels(m_TargetPixels);
            m_RadiusTex.SetPixels(m_RadiusPixels);
            m_PosTex.Apply(false, false);
            m_TargetTex.Apply(false, false);
            m_RadiusTex.Apply(false, false);

            component.SetTexture((int)m_PositionMap, m_PosTex);
            component.SetTexture((int)m_TargetPositionMap, m_TargetTex);
            component.SetTexture((int)m_RadiusPositionMap, m_RadiusTex);
        }

        private void CollectBones(Transform node, uint depth, List<(Vector3, Vector3, float)> bones)
        {
            if (node == null || depth >= MaximumDepth) return;
            for (int i = 0; i < node.childCount; i++)
            {
                var child = node.GetChild(i);
                float r = Radius == RadiusMode.Fixed ? DefaultRadius : DefaultRadius / (depth + 1u);
                bones.Add((node.position, child.position, r));
                CollectBones(child, depth + 1u, bones);
            }
        }

        private static void EnsureTex(ref Texture2D tex, int width)
        {
            if (tex == null || tex.width != width)
            {
                DestroyTex(ref tex);
                tex = new Texture2D(width, 1, TextureFormat.RGBAFloat, false);
            }
        }
    }
}
