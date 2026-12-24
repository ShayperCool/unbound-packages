using UnityEngine.Playables;

namespace UnityEngine.Animations.Rigging
{
    public interface IAnimationJobBinder
    {
        IAnimationJob Create(Animator animator, IAnimationJobData data, Component component = null);
        void Destroy(IAnimationJob job);
        void Update(IAnimationJob job, IAnimationJobData data);
        AnimationScriptPlayable CreatePlayable(PlayableGraph graph, IAnimationJob job);
    }

    public abstract class AnimationJobBinder<TJob, TData> : IAnimationJobBinder
        where TJob : struct, IAnimationJob
        where TData : struct, IAnimationJobData
    {
        public abstract TJob Create(Animator animator, ref TData data, Component component);
        public abstract void Destroy(TJob job);
        public virtual void Update(TJob job, ref TData data) { }

        IAnimationJob IAnimationJobBinder.Create(Animator animator, IAnimationJobData data, Component component)
        {
            TData typedData = (TData)data;
            return Create(animator, ref typedData, component);
        }

        void IAnimationJobBinder.Destroy(IAnimationJob job)
        {
            Destroy((TJob)job);
        }

        void IAnimationJobBinder.Update(IAnimationJob job, IAnimationJobData data)
        {
            TData typedData = (TData)data;
            Update((TJob)job, ref typedData);
        }

        AnimationScriptPlayable IAnimationJobBinder.CreatePlayable(PlayableGraph graph, IAnimationJob job)
        {
            return AnimationScriptPlayable.Create(graph, (TJob)job);
        }
    }
}
