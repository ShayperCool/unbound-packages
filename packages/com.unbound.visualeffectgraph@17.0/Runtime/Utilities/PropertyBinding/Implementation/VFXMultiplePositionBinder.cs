using UnityEngine.Serialization;

namespace UnityEngine.VFX.Utility
{
    [VFXBinder("Point Cache/Multiple Position Binder")]
    internal class VFXMultiplePositionBinder : VFXBinderBase
    {
        [VFXPropertyBinding("UnityEngine.Texture2D"), FormerlySerializedAs("PositionMapParameter")]
        public ExposedProperty PositionMapProperty = "PositionMap";

        [VFXPropertyBinding("System.Int32"), FormerlySerializedAs("PositionCountParameter")]
        public ExposedProperty PositionCountProperty = "PositionCount";

        public GameObject[] Targets = null;
        public bool EveryFrame = false;

        private Texture2D m_PositionMap;
        private Color[] m_Buffer;
        private int m_Count;

        protected override void OnEnable()
        {
            base.OnEnable();
            UpdateTexture();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (m_PositionMap != null)
            {
                if (Application.isPlaying) Destroy(m_PositionMap);
                else DestroyImmediate(m_PositionMap);
                m_PositionMap = null;
            }
        }

        private void UpdateTexture()
        {
            if (Targets == null || Targets.Length == 0)
            {
                m_Count = 0;
                return;
            }
            int valid = 0;
            for (int i = 0; i < Targets.Length; i++)
                if (Targets[i] != null) valid++;
            m_Count = valid;
            if (m_Count == 0)
                return;
            if (m_PositionMap == null || m_PositionMap.width != m_Count)
            {
                if (m_PositionMap != null)
                {
                    if (Application.isPlaying) Destroy(m_PositionMap);
                    else DestroyImmediate(m_PositionMap);
                }
                m_PositionMap = new Texture2D(m_Count, 1, TextureFormat.RGBAFloat, false);
                m_Buffer = new Color[m_Count];
            }
            int idx = 0;
            for (int i = 0; i < Targets.Length; i++)
            {
                if (Targets[i] == null) continue;
                Vector3 p = Targets[i].transform.position;
                m_Buffer[idx++] = new Color(p.x, p.y, p.z, 1.0f);
            }
            m_PositionMap.SetPixels(m_Buffer);
            m_PositionMap.Apply(false, false);
        }

        public override bool IsValid(VisualEffect component)
        {
            return Targets != null && PositionMapProperty != null && PositionCountProperty != null
                && component.HasTexture((int)PositionMapProperty)
                && component.HasInt((int)PositionCountProperty);
        }

        public override void UpdateBinding(VisualEffect component)
        {
            if (EveryFrame || m_PositionMap == null)
                UpdateTexture();
            component.SetTexture((int)PositionMapProperty, m_PositionMap);
            component.SetInt((int)PositionCountProperty, m_Count);
        }
    }
}
