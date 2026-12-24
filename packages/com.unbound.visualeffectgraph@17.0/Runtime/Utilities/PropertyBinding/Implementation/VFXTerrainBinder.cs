#if VFX_HAS_TERRAINMODULE
using UnityEngine.Serialization;

namespace UnityEngine.VFX.Utility
{
    [VFXBinder("Utility/Terrain")]
    internal class VFXTerrainBinder : VFXBinderBase
    {
        [VFXPropertyBinding("UnityEditor.VFX.TerrainType"), SerializeField, FormerlySerializedAs("TerrainParameter")]
        protected ExposedProperty m_Property = "Terrain";

        public Terrain Terrain;

        private ExposedProperty m_BoundsCenter;
        private ExposedProperty m_BoundsSize;
        private ExposedProperty m_HeightMap;
        private ExposedProperty m_Height;

        protected override void OnEnable()
        {
            base.OnEnable();
            UpdateSubProperties();
        }

        private void OnValidate() => UpdateSubProperties();

        private void UpdateSubProperties()
        {
            if (m_Property == null)
                return;
            m_BoundsCenter = m_Property + "_Bounds_center";
            m_BoundsSize = m_Property + "_Bounds_size";
            m_HeightMap = m_Property + "_HeightMap";
            m_Height = m_Property + "_Height";
        }

        public override bool IsValid(VisualEffect component)
        {
            if (m_BoundsCenter == null)
                UpdateSubProperties();
            return Terrain != null && Terrain.terrainData != null
                && component.HasVector3((int)m_BoundsCenter)
                && component.HasVector3((int)m_BoundsSize)
                && component.HasTexture((int)m_HeightMap)
                && component.HasFloat((int)m_Height);
        }

        public override void UpdateBinding(VisualEffect component)
        {
            var data = Terrain.terrainData;
            var bounds = data.bounds;
            component.SetVector3((int)m_BoundsCenter, bounds.center + Terrain.transform.position);
            component.SetVector3((int)m_BoundsSize, bounds.size);
            component.SetTexture((int)m_HeightMap, data.heightmapTexture);
            component.SetFloat((int)m_Height, data.size.y);
        }
    }
}
#endif
