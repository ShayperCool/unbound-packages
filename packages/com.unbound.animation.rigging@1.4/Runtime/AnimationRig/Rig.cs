using System.Collections.Generic;

namespace UnityEngine.Animations.Rigging
{
    [AddComponentMenu("Animation Rigging/Setup/Rig")]
    [DisallowMultipleComponent]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.animation.rigging@1.4/manual/RiggingWorkflow.html#rig-component")]
    public class Rig : MonoBehaviour, IRigEffectorHolder
    {
        [SerializeField, Range(0f, 1f)]
        private float m_Weight = 1f;

        [SerializeField]
        private List<RigEffectorData> m_Effectors = new List<RigEffectorData>();

        public float weight
        {
            get => m_Weight;
            set => m_Weight = Mathf.Clamp01(value);
        }

#if UNITY_EDITOR
        public IEnumerable<RigEffectorData> effectors
        {
            get
            {
                if (m_Effectors == null)
                    m_Effectors = new List<RigEffectorData>();
                return m_Effectors;
            }
        }

        public void AddEffector(Transform transform, RigEffectorData.Style style)
        {
            if (transform == null)
                return;
            if (m_Effectors == null)
                m_Effectors = new List<RigEffectorData>();

            for (int i = 0; i < m_Effectors.Count; i++)
            {
                if (m_Effectors[i].transform == transform)
                {
                    m_Effectors[i].Initialize(transform, style);
                    return;
                }
            }

            var data = new RigEffectorData();
            data.Initialize(transform, style);
            m_Effectors.Add(data);
        }

        public void RemoveEffector(Transform transform)
        {
            if (m_Effectors == null)
                return;

            for (int i = m_Effectors.Count - 1; i >= 0; i--)
            {
                if (m_Effectors[i].transform == transform)
                    m_Effectors.RemoveAt(i);
            }
        }

        public bool ContainsEffector(Transform transform)
        {
            if (m_Effectors == null)
                return false;

            for (int i = 0; i < m_Effectors.Count; i++)
            {
                if (m_Effectors[i].transform == transform)
                    return true;
            }
            return false;
        }
#endif
    }
}
