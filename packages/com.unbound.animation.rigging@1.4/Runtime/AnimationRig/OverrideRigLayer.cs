using System;
using System.Collections.Generic;
using UnityEngine.Serialization;

namespace UnityEngine.Animations.Rigging
{
    [Serializable]
    public class OverrideRigLayer : IRigLayer
    {
        [SerializeField, FormerlySerializedAs("rig")]
        private Rig m_Rig;

        [SerializeField, FormerlySerializedAs("active")]
        private bool m_Active = true;

        private IRigConstraint[] m_SourceConstraints;
        private IRigConstraint[] m_Constraints;
        private IAnimationJob[] m_Jobs;
        private bool m_IsInitialized;

        public Rig rig => m_Rig;

        public bool active
        {
            get => m_Active;
            set => m_Active = value;
        }

        public string name => m_Rig != null ? m_Rig.gameObject.name : "no-name";
        public IRigConstraint[] constraints => m_Constraints;
        public IAnimationJob[] jobs => m_Jobs;
        public bool isInitialized => m_IsInitialized;

        public OverrideRigLayer(Rig rig, IRigConstraint[] constraints, bool active = true)
        {
            m_Rig = rig;
            m_SourceConstraints = constraints;
            m_Active = active;
        }

        public bool Initialize(Animator animator)
        {
            if (m_IsInitialized)
                return true;

            if (m_Rig == null || animator == null || m_SourceConstraints == null || m_SourceConstraints.Length == 0)
                return false;

            var validConstraints = new List<IRigConstraint>(m_SourceConstraints.Length);
            for (int i = 0; i < m_SourceConstraints.Length; i++)
            {
                var c = m_SourceConstraints[i];
                if (c != null && c.IsValid())
                    validConstraints.Add(c);
            }

            if (validConstraints.Count == 0)
                return false;

            m_Constraints = validConstraints.ToArray();
            m_Jobs = new IAnimationJob[m_Constraints.Length];
            try
            {
                for (int i = 0; i < m_Constraints.Length; i++)
                    m_Jobs[i] = m_Constraints[i].CreateJob(animator);
            }
            catch
            {
                for (int i = 0; i < m_Constraints.Length; i++)
                {
                    if (m_Constraints[i] != null && m_Jobs[i] != null)
                        m_Constraints[i].DestroyJob(m_Jobs[i]);
                }
                m_Constraints = null;
                m_Jobs = null;
                m_IsInitialized = false;
                throw;
            }

            m_IsInitialized = true;
            return true;
        }

        public void Update()
        {
            if (!m_IsInitialized || m_Constraints == null || m_Jobs == null)
                return;

            for (int i = 0; i < m_Constraints.Length; i++)
                m_Constraints[i].UpdateJob(m_Jobs[i]);
        }

        public void Reset()
        {
            if (m_IsInitialized && m_Constraints != null && m_Jobs != null)
            {
                for (int i = 0; i < m_Constraints.Length; i++)
                {
                    if (m_Constraints[i] != null && m_Jobs[i] != null)
                        m_Constraints[i].DestroyJob(m_Jobs[i]);
                }
            }

            m_Constraints = null;
            m_Jobs = null;
            m_IsInitialized = false;
        }

        public bool IsValid()
        {
            return m_Rig != null && m_IsInitialized;
        }
    }
}
