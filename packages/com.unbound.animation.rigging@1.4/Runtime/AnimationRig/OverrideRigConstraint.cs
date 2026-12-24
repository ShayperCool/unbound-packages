namespace UnityEngine.Animations.Rigging
{
    public class OverrideRigConstraint<TConstraint, TJob, TData, TBinder> : IRigConstraint
        where TConstraint : MonoBehaviour, IRigConstraint
        where TJob : struct, IWeightedAnimationJob
        where TData : struct, IAnimationJobData
        where TBinder : AnimationJobBinder<TJob, TData>, new()
    {
        [SerializeField]
        protected TConstraint m_Constraint;

        private static readonly TBinder s_Binder = new TBinder();

        public OverrideRigConstraint(TConstraint baseConstraint)
        {
            m_Constraint = baseConstraint;
        }

        public float weight
        {
            get => m_Constraint != null ? m_Constraint.weight : 0f;
            set
            {
                if (m_Constraint != null)
                    m_Constraint.weight = Mathf.Clamp01(value);
            }
        }

        IAnimationJobData IRigConstraint.data => m_Constraint != null ? m_Constraint.data : null;
        IAnimationJobBinder IRigConstraint.binder => s_Binder;
        Component IRigConstraint.component => m_Constraint;

        public bool IsValid()
        {
            return m_Constraint != null && m_Constraint.IsValid();
        }

        public IAnimationJob CreateJob(Animator animator)
        {
            TData data = (TData)m_Constraint.data;
            TJob job = s_Binder.Create(animator, ref data, m_Constraint);
            job.jobWeight = FloatProperty.BindCustom(
                animator,
                ConstraintsUtils.ConstructCustomPropertyName(m_Constraint, "m_Weight"));
            return job;
        }

        public void UpdateJob(IAnimationJob job)
        {
            TData data = (TData)m_Constraint.data;
            s_Binder.Update((TJob)job, ref data);
        }

        public void DestroyJob(IAnimationJob job)
        {
            s_Binder.Destroy((TJob)job);
        }
    }
}
