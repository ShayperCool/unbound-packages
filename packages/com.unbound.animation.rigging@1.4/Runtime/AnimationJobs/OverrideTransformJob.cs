using Unity.Burst;

namespace UnityEngine.Animations.Rigging
{
    [BurstCompile]
    public struct OverrideTransformJob : IWeightedAnimationJob
    {
        public enum Space
        {
            World = 0,
            Local = 1,
            Pivot = 2
        }

        public ReadWriteTransformHandle driven;
        public ReadOnlyTransformHandle source;
        public AffineTransform sourceInvLocalBindTx;
        public Quaternion sourceToWorldRot;
        public Quaternion sourceToLocalRot;
        public Quaternion sourceToPivotRot;
        public Vector3Property position;
        public Vector3Property rotation;
        public FloatProperty positionWeight;
        public FloatProperty rotationWeight;
        public AnimationJobCache cache;
        public CacheIndex spaceIdx;
        public CacheIndex sourceToCurrSpaceRotIdx;

        public FloatProperty jobWeight { get; set; }

        public void ProcessRootMotion(AnimationStream stream)
        {
        }

        public void ProcessAnimation(AnimationStream stream)
        {
            float w = jobWeight.Get(stream);
            if (w <= 0f)
            {
                AnimationRuntimeUtils.PassThrough(stream, driven);
                return;
            }

            AffineTransform overrideTx;
            if (source.IsValid(stream))
            {
                Quaternion spaceRot = cache.Get<Quaternion>(sourceToCurrSpaceRotIdx);
                source.GetLocalTRS(stream, out Vector3 srcLPos, out Quaternion srcLRot, out _);
                var srcLocalTx = new AffineTransform(srcLPos, srcLRot);
                overrideTx = (Quaternion.Inverse(spaceRot) * (sourceInvLocalBindTx * srcLocalTx)) * spaceRot;
            }
            else
            {
                overrideTx = new AffineTransform(position.Get(stream), Quaternion.Euler(rotation.Get(stream)));
            }

            float posW = positionWeight.Get(stream) * w;
            float rotW = rotationWeight.Get(stream) * w;
            Space space = (Space)(int)cache.GetRaw(spaceIdx);

            switch (space)
            {
                case Space.World:
                {
                    driven.GetGlobalTR(stream, out Vector3 pos, out Quaternion rot);
                    driven.SetGlobalTR(
                        stream,
                        Vector3.Lerp(pos, overrideTx.translation, posW),
                        Quaternion.Lerp(rot, overrideTx.rotation, rotW));
                    break;
                }
                case Space.Local:
                {
                    driven.GetLocalTRS(stream, out Vector3 pos, out Quaternion rot, out Vector3 scale);
                    driven.SetLocalTRS(
                        stream,
                        Vector3.Lerp(pos, overrideTx.translation, posW),
                        Quaternion.Lerp(rot, overrideTx.rotation, rotW),
                        scale);
                    break;
                }
                case Space.Pivot:
                default:
                {
                    driven.GetLocalTRS(stream, out Vector3 pos, out Quaternion rot, out Vector3 scale);
                    AffineTransform targetTx = new AffineTransform(pos, rot) * overrideTx;
                    driven.SetLocalTRS(
                        stream,
                        Vector3.Lerp(pos, targetTx.translation, posW),
                        Quaternion.Lerp(rot, targetTx.rotation, rotW),
                        scale);
                    break;
                }
            }
        }
    }

    public class OverrideTransformJobBinder<T> : AnimationJobBinder<OverrideTransformJob, T>
        where T : struct, IAnimationJobData, IOverrideTransformData
    {
        public override OverrideTransformJob Create(Animator animator, ref T data, Component component)
        {
            var job = new OverrideTransformJob
            {
                driven = ReadWriteTransformHandle.Bind(animator, data.constrainedObject),
                position = Vector3Property.Bind(animator, component, data.positionVector3Property),
                rotation = Vector3Property.Bind(animator, component, data.rotationVector3Property),
                positionWeight = FloatProperty.Bind(animator, component, data.positionWeightFloatProperty),
                rotationWeight = FloatProperty.Bind(animator, component, data.rotationWeightFloatProperty),
                sourceInvLocalBindTx = AffineTransform.identity,
                sourceToWorldRot = Quaternion.identity,
                sourceToLocalRot = Quaternion.identity,
                sourceToPivotRot = Quaternion.identity
            };

            if (data.sourceObject != null)
            {
                Transform src = data.sourceObject;
                Transform driven = data.constrainedObject;
                job.source = ReadOnlyTransformHandle.Bind(animator, src);
                job.sourceInvLocalBindTx = new AffineTransform(src.localPosition, src.localRotation).Inverse();

                var srcWorldTx = new AffineTransform(src.position, src.rotation);
                var drivenWorldTx = new AffineTransform(driven.position, driven.rotation);

                job.sourceToWorldRot = srcWorldTx.Inverse().rotation;
                job.sourceToPivotRot = srcWorldTx.InverseMul(drivenWorldTx).rotation;
                if (driven.parent != null)
                {
                    var parentWorldTx = new AffineTransform(driven.parent.position, driven.parent.rotation);
                    job.sourceToLocalRot = srcWorldTx.InverseMul(parentWorldTx).rotation;
                }
                else
                {
                    job.sourceToLocalRot = job.sourceToPivotRot;
                }
            }

            var cacheBuilder = new AnimationJobCacheBuilder();
            job.spaceIdx = cacheBuilder.Add(data.space);
            job.sourceToCurrSpaceRotIdx = cacheBuilder.Add(GetSpaceRotation(ref job, (OverrideTransformJob.Space)data.space));
            job.cache = cacheBuilder.Build();

            return job;
        }

        public override void Update(OverrideTransformJob job, ref T data)
        {
            job.cache.SetRaw(data.space, job.spaceIdx);
            job.cache.Set(GetSpaceRotation(ref job, (OverrideTransformJob.Space)data.space), job.sourceToCurrSpaceRotIdx);
        }

        public override void Destroy(OverrideTransformJob job)
        {
            job.cache.Dispose();
        }

        private static Quaternion GetSpaceRotation(ref OverrideTransformJob job, OverrideTransformJob.Space space)
        {
            switch (space)
            {
                case OverrideTransformJob.Space.World: return job.sourceToWorldRot;
                case OverrideTransformJob.Space.Local: return job.sourceToLocalRot;
                case OverrideTransformJob.Space.Pivot:
                default: return job.sourceToPivotRot;
            }
        }
    }
}
