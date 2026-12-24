using System;
using System.Collections.Generic;

namespace UnityEngine.Animations.Rigging
{
    public interface IMultiReferentialConstraintData
    {
        int driverValue { get; }
        string driverIntProperty { get; }
        Transform[] sourceObjects { get; }
    }

    [Serializable]
    public struct MultiReferentialConstraintData : IAnimationJobData, IMultiReferentialConstraintData
    {
        [SyncSceneToStream, SerializeField] private int m_Driver;
        [SyncSceneToStream, SerializeField] private List<Transform> m_SourceObjects;

        public int driver { get => m_Driver; set => m_Driver = value; }
        public List<Transform> sourceObjects { get => m_SourceObjects; set => m_SourceObjects = value; }

        int IMultiReferentialConstraintData.driverValue => m_Driver;
        string IMultiReferentialConstraintData.driverIntProperty => ConstraintsUtils.ConstructConstraintDataPropertyName(nameof(m_Driver));
        Transform[] IMultiReferentialConstraintData.sourceObjects => m_SourceObjects != null ? m_SourceObjects.ToArray() : Array.Empty<Transform>();

        public void UpdateDriver()
        {
            int max = m_SourceObjects != null && m_SourceObjects.Count > 0 ? m_SourceObjects.Count - 1 : 0;
            m_Driver = Mathf.Clamp(m_Driver, 0, max);
        }

        bool IAnimationJobData.IsValid()
        {
            if (m_SourceObjects == null || m_SourceObjects.Count < 2)
                return false;

            for (int i = 0; i < m_SourceObjects.Count; i++)
            {
                if (m_SourceObjects[i] == null)
                    return false;
            }
            return true;
        }

        void IAnimationJobData.SetDefaultValues()
        {
            m_Driver = 0;
            m_SourceObjects = new List<Transform>();
        }
    }

    [AddComponentMenu("Animation Rigging/Multi-Referential Constraint")]
    [DisallowMultipleComponent]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.animation.rigging@1.4/manual/constraints/MultiReferentialConstraint.html")]
    public class MultiReferentialConstraint : RigConstraint<MultiReferentialConstraintJob, MultiReferentialConstraintData, MultiReferentialConstraintJobBinder<MultiReferentialConstraintData>>
    {
        protected override void OnValidate()
        {
            base.OnValidate();
            m_Data.UpdateDriver();
        }
    }
}
