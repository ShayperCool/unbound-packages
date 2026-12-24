using Unity.Burst;
using Unity.Collections;

namespace UnityEngine.Animations.Rigging
{
    [BurstCompile]
    public struct MultiReferentialConstraintJob : IWeightedAnimationJob
    {
        public IntProperty driver;
        public NativeArray<ReadWriteTransformHandle> sources;
        public NativeArray<AffineTransform> sourceBindTx;
        public NativeArray<AffineTransform> offsetTx;

        private int m_PrevDriverIdx;

        public FloatProperty jobWeight { get; set; }

        internal void InitializeDriver(int driverIdx)
        {
            m_PrevDriverIdx = -1;
            UpdateOffsets(driverIdx);
        }

        private void UpdateOffsets(int driverIdx)
        {
            int count = sources.Length;
            driverIdx = Mathf.Clamp(driverIdx, 0, count - 1);
            if (driverIdx == m_PrevDriverIdx)
                return;

            m_PrevDriverIdx = driverIdx;
            AffineTransform invDriver = sourceBindTx[driverIdx].Inverse();
            int offsetIdx = 0;
            for (int i = 0; i < count; i++)
            {
                if (i == driverIdx)
                    continue;

                offsetTx[offsetIdx++] = invDriver * sourceBindTx[i];
            }
        }

        public void ProcessRootMotion(AnimationStream stream)
        {
        }

        public void ProcessAnimation(AnimationStream stream)
        {
            float w = jobWeight.Get(stream);
            int count = sources.Length;
            if (w > 0f && count >= 2)
            {
                int driverIdx = Mathf.Clamp(driver.Get(stream), 0, count - 1);
                if (driverIdx != m_PrevDriverIdx)
                    UpdateOffsets(driverIdx);

                sources[driverIdx].GetGlobalTR(stream, out Vector3 driverPos, out Quaternion driverRot);
                var driverTx = new AffineTransform(driverPos, driverRot);

                int offsetIdx = 0;
                for (int i = 0; i < count; i++)
                {
                    if (i == driverIdx)
                    {
                        AnimationRuntimeUtils.PassThrough(stream, sources[i]);
                        continue;
                    }

                    sources[i].GetGlobalTR(stream, out Vector3 currentPos, out Quaternion currentRot);
                    AffineTransform tx = driverTx * offsetTx[offsetIdx++];
                    sources[i].SetGlobalTR(
                        stream,
                        Vector3.Lerp(currentPos, tx.translation, w),
                        Quaternion.Lerp(currentRot, tx.rotation, w));
                }
            }
            else
            {
                for (int i = 0; i < count; i++)
                    AnimationRuntimeUtils.PassThrough(stream, sources[i]);
            }
        }
    }

    public class MultiReferentialConstraintJobBinder<T> : AnimationJobBinder<MultiReferentialConstraintJob, T>
        where T : struct, IAnimationJobData, IMultiReferentialConstraintData
    {
        public override MultiReferentialConstraintJob Create(Animator animator, ref T data, Component component)
        {
            Transform[] sourceObjs = data.sourceObjects;
            int count = sourceObjs.Length;

            var job = default(MultiReferentialConstraintJob);
            try
            {
                job.driver = IntProperty.Bind(animator, component, data.driverIntProperty);
                job.sources = new NativeArray<ReadWriteTransformHandle>(count, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
                job.sourceBindTx = new NativeArray<AffineTransform>(count, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
                job.offsetTx = new NativeArray<AffineTransform>(Mathf.Max(0, count - 1), Allocator.Persistent, NativeArrayOptions.UninitializedMemory);

                for (int i = 0; i < count; i++)
                {
                    Transform src = sourceObjs[i];
                    job.sources[i] = ReadWriteTransformHandle.Bind(animator, src);
                    job.sourceBindTx[i] = new AffineTransform(src.position, src.rotation);
                }

                job.InitializeDriver(data.driverValue);
                return job;
            }
            catch
            {
                Destroy(job);
                throw;
            }
        }

        public override void Destroy(MultiReferentialConstraintJob job)
        {
            if (job.sources.IsCreated) job.sources.Dispose();
            if (job.sourceBindTx.IsCreated) job.sourceBindTx.Dispose();
            if (job.offsetTx.IsCreated) job.offsetTx.Dispose();
        }
    }
}
