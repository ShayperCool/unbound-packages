using Unity.Burst;
using Unity.Collections;

namespace UnityEngine.Animations.Rigging
{
    [BurstCompile]
    public struct MultiParentConstraintJob : IWeightedAnimationJob
    {
        private const float k_MinWeight = 1e-5f;

        public ReadWriteTransformHandle driven;
        public ReadOnlyTransformHandle drivenParent;
        public NativeArray<ReadOnlyTransformHandle> sourceTransforms;
        public NativeArray<PropertyStreamHandle> sourceWeights;
        public NativeArray<AffineTransform> sourceOffsets;
        public NativeArray<float> weightBuffer;
        public Vector3 positionAxesMask;
        public Vector3 rotationAxesMask;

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

            AnimationStreamHandleUtility.ReadFloats(stream, sourceWeights, weightBuffer);
            float sumWeights = AnimationRuntimeUtils.Sum(weightBuffer);
            if (sumWeights < k_MinWeight)
            {
                AnimationRuntimeUtils.PassThrough(stream, driven);
                return;
            }

            float weightScale = sumWeights > 1f ? 1f / sumWeights : 1f;
            driven.GetGlobalTR(stream, out Vector3 currentWPos, out Quaternion currentWRot);

            var accumTx = new AffineTransform(Vector3.zero, QuaternionExt.zero);
            float accumWeights = 0f;
            int count = sourceTransforms.Length;

            for (int i = 0; i < count; i++)
            {
                float nw = weightBuffer[i] * weightScale;
                if (nw < k_MinWeight)
                    continue;

                sourceTransforms[i].GetGlobalTR(stream, out Vector3 srcWPos, out Quaternion srcWRot);
                AffineTransform sourceTx = new AffineTransform(srcWPos, srcWRot) * sourceOffsets[i];

                accumTx.translation += sourceTx.translation * nw;
                accumTx.rotation = QuaternionExt.Add(accumTx.rotation, QuaternionExt.Scale(sourceTx.rotation, nw));
                accumWeights += nw;
            }

            if (accumWeights < k_MinWeight)
            {
                AnimationRuntimeUtils.PassThrough(stream, driven);
                return;
            }

            accumTx.rotation = QuaternionExt.NormalizeSafe(accumTx.rotation);
            if (accumWeights < 1f)
            {
                accumTx.translation += currentWPos * (1f - accumWeights);
                accumTx.rotation = Quaternion.Lerp(currentWRot, accumTx.rotation, accumWeights);
            }

            bool hasParent = drivenParent.IsValid(stream);
            bool maskPos = Vector3.Dot(positionAxesMask, positionAxesMask) < 3f;
            bool maskRot = Vector3.Dot(rotationAxesMask, rotationAxesMask) < 3f;

            if (maskPos || maskRot)
            {
                var drivenTx = new AffineTransform(currentWPos, currentWRot);
                if (hasParent)
                {
                    drivenParent.GetGlobalTR(stream, out Vector3 parentPos, out Quaternion parentRot);
                    var parentTx = new AffineTransform(parentPos, parentRot);
                    AffineTransform localAccum = parentTx.InverseMul(accumTx);
                    AffineTransform localDriven = parentTx.InverseMul(drivenTx);

                    if (maskPos)
                        localAccum.translation = AnimationRuntimeUtils.Lerp(localDriven.translation, localAccum.translation, positionAxesMask);
                    if (maskRot)
                        localAccum.rotation = Quaternion.Euler(AnimationRuntimeUtils.Lerp(localDriven.rotation.eulerAngles, localAccum.rotation.eulerAngles, rotationAxesMask));

                    accumTx = parentTx * localAccum;
                }
                else
                {
                    if (maskPos)
                        accumTx.translation = AnimationRuntimeUtils.Lerp(drivenTx.translation, accumTx.translation, positionAxesMask);
                    if (maskRot)
                        accumTx.rotation = Quaternion.Euler(AnimationRuntimeUtils.Lerp(drivenTx.rotation.eulerAngles, accumTx.rotation.eulerAngles, rotationAxesMask));
                }
            }

            driven.SetGlobalTR(
                stream,
                Vector3.Lerp(currentWPos, accumTx.translation, w),
                Quaternion.Lerp(currentWRot, accumTx.rotation, w));
        }
    }

    public class MultiParentConstraintJobBinder<T> : AnimationJobBinder<MultiParentConstraintJob, T>
        where T : struct, IAnimationJobData, IMultiParentConstraintData
    {
        public override MultiParentConstraintJob Create(Animator animator, ref T data, Component component)
        {
            WeightedTransformArray sourceObjects = data.sourceObjects;
            int count = sourceObjects.Count;

            var job = default(MultiParentConstraintJob);
            try
            {
                job.driven = ReadWriteTransformHandle.Bind(animator, data.constrainedObject);
                job.positionAxesMask = new Vector3(
                    data.constrainedPositionXAxis ? 1f : 0f,
                    data.constrainedPositionYAxis ? 1f : 0f,
                    data.constrainedPositionZAxis ? 1f : 0f);
                job.rotationAxesMask = new Vector3(
                    data.constrainedRotationXAxis ? 1f : 0f,
                    data.constrainedRotationYAxis ? 1f : 0f,
                    data.constrainedRotationZAxis ? 1f : 0f);

                if (data.constrainedObject.parent != null)
                    job.drivenParent = ReadOnlyTransformHandle.Bind(animator, data.constrainedObject.parent);

                job.sourceOffsets = new NativeArray<AffineTransform>(count, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
                job.weightBuffer = new NativeArray<float>(count, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);

                WeightedTransformArrayBinder.BindReadOnlyTransforms(animator, component, sourceObjects, out job.sourceTransforms);
                WeightedTransformArrayBinder.BindWeights(animator, component, sourceObjects, data.sourceObjectsProperty, out job.sourceWeights);

                var drivenTx = new AffineTransform(data.constrainedObject.position, data.constrainedObject.rotation);
                for (int i = 0; i < count; i++)
                {
                    Transform src = sourceObjects.GetTransform(i);
                    var srcTx = new AffineTransform(src.position, src.rotation);
                    AffineTransform tmp = srcTx.InverseMul(drivenTx);
                    var offset = AffineTransform.identity;
                    if (data.maintainPositionOffset)
                        offset.translation = tmp.translation;
                    if (data.maintainRotationOffset)
                        offset.rotation = tmp.rotation;
                    job.sourceOffsets[i] = offset;
                }

                return job;
            }
            catch
            {
                Destroy(job);
                throw;
            }
        }

        public override void Destroy(MultiParentConstraintJob job)
        {
            if (job.sourceTransforms.IsCreated) job.sourceTransforms.Dispose();
            if (job.sourceWeights.IsCreated) job.sourceWeights.Dispose();
            if (job.sourceOffsets.IsCreated) job.sourceOffsets.Dispose();
            if (job.weightBuffer.IsCreated) job.weightBuffer.Dispose();
        }
    }
}
