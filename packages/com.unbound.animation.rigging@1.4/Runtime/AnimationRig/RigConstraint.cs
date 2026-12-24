namespace UnityEngine.Animations.Rigging
{
    public class RigConstraint<TJob, TData, TBinder> : MonoBehaviour, IRigConstraint
        where TJob : struct, IWeightedAnimationJob
        where TData : struct, IAnimationJobData
        where TBinder : AnimationJobBinder<TJob, TData>, new()
    {
        [SerializeField, Range(0f, 1f)]
        protected float m_Weight = 1f;

        [SerializeField, ExpandChildren]
        protected TData m_Data;

        private static readonly TBinder s_Binder = new TBinder();

        public float weight
        {
            get => m_Weight;
            set => m_Weight = Mathf.Clamp01(value);
        }

        public ref TData data => ref m_Data;

        IAnimationJobData IRigConstraint.data => m_Data;
        IAnimationJobBinder IRigConstraint.binder => s_Binder;
        Component IRigConstraint.component => this;

        public void Reset()
        {
            m_Weight = 1f;
            m_Data.SetDefaultValues();
        }

        public bool IsValid()
        {
            return m_Data.IsValid();
        }

        protected virtual void OnValidate()
        {
            m_Weight = Mathf.Clamp01(m_Weight);
        }

        public IAnimationJob CreateJob(Animator animator)
        {
            TJob job = s_Binder.Create(animator, ref m_Data, this);
            job.jobWeight = FloatProperty.BindCustom(
                animator,
                ConstraintsUtils.ConstructCustomPropertyName(this, "m_Weight"));
            return job;
        }

        public void UpdateJob(IAnimationJob job)
        {
            s_Binder.Update((TJob)job, ref m_Data);
        }

        public void DestroyJob(IAnimationJob job)
        {
            s_Binder.Destroy((TJob)job);
        }
    }
}
