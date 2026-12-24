namespace UnityEngine.Animations.Rigging
{
    public interface IRigConstraint
    {
        float weight { get; set; }
        IAnimationJobData data { get; }
        IAnimationJobBinder binder { get; }
        Component component { get; }

        IAnimationJob CreateJob(Animator animator);
        void DestroyJob(IAnimationJob job);
        void UpdateJob(IAnimationJob job);
        bool IsValid();
    }
}
