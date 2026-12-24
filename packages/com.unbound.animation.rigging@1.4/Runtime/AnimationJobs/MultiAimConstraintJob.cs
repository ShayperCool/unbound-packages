using Unity.Burst;
using Unity.Collections;

namespace UnityEngine.Animations.Rigging
{
    [BurstCompile]
    public struct MultiAimConstraintJob : IWeightedAnimationJob
    {
        public enum WorldUpType
        {
            None = 0,
            SceneUp = 1,
            ObjectUp = 2,
            ObjectRotationUp = 3,
            Vector = 4
        }

        private const float k_MinWeight = 1e-5f;
        private const float k_SqrEpsilon = 1e-5f;

        public ReadWriteTransformHandle driven;
        public ReadOnlyTransformHandle drivenParent;
        public Vector3Property drivenOffset;
        public NativeArray<ReadOnlyTransformHandle> sourceTransforms;
        public NativeArray<PropertyStreamHandle> sourceWeights;
        public NativeArray<Quaternion> sourceOffsets;
        public NativeArray<float> weightBuffer;
        public Vector3 aimAxis;
        public Vector3 upAxis;
        public WorldUpType worldUpType;
        public Vector3 worldUpAxis;
        public ReadOnlyTransformHandle worldUpObject;
        public Vector3 axesMask;
        public FloatProperty minLimit;
        public FloatProperty maxLimit;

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
            Vector3 drivenWPos = driven.GetPosition(stream);
            Quaternion drivenLRot = driven.GetLocalRotation(stream);

            Matrix4x4 drivenParentInvWorldMatrix = Matrix4x4.identity;
            Quaternion drivenParentInvRot = Quaternion.identity;
            if (drivenParent.IsValid(stream))
            {
                drivenParentInvWorldMatrix = Matrix4x4.Inverse(drivenParent.GetLocalToWorldMatrix(stream));
                drivenParentInvRot = Quaternion.Inverse(drivenParent.GetRotation(stream));
            }

            Vector3 worldUpVector = ComputeWorldUpVector(stream, drivenWPos);
            Vector3 parentSpaceWorldUp = drivenParentInvRot * worldUpVector;

            bool isAxisMasked = Vector3.Dot(axesMask, axesMask) < 3f;
            Vector3 maskedUpAxis = isAxisMasked ? Vector3.Scale(upAxis, axesMask) : upAxis;
            bool doWorldUp = worldUpType != WorldUpType.None && maskedUpAxis.sqrMagnitude > k_SqrEpsilon && parentSpaceWorldUp.sqrMagnitude > k_SqrEpsilon;

            float minL = minLimit.Get(stream);
            float maxL = maxLimit.Get(stream);

            Quaternion accumDeltaRot = QuaternionExt.zero;
            float accumWeights = 0f;
            int count = sourceTransforms.Length;

            for (int i = 0; i < count; i++)
            {
                float nw = weightBuffer[i] * weightScale;
                if (nw < k_MinWeight)
                    continue;

                Vector3 fromDir = drivenLRot * aimAxis;
                Vector3 toDir = drivenParentInvWorldMatrix.MultiplyVector(sourceTransforms[i].GetPosition(stream) - drivenWPos);
                if (toDir.sqrMagnitude < k_SqrEpsilon)
                    continue;

                Vector3 crossDir = Vector3.Cross(fromDir, toDir);
                if (crossDir.sqrMagnitude < k_SqrEpsilon && Vector3.Dot(fromDir.normalized, toDir.normalized) < 0f)
                {
                    crossDir = Vector3.Cross(fromDir, Vector3.right);
                    if (crossDir.sqrMagnitude < k_SqrEpsilon)
                        crossDir = Vector3.Cross(fromDir, Vector3.up);
                }
                crossDir = crossDir.normalized;

                if (isAxisMasked)
                {
                    crossDir = Vector3.Scale(crossDir, axesMask);
                    if (crossDir.sqrMagnitude > k_SqrEpsilon)
                    {
                        crossDir = crossDir.normalized;
                        fromDir = AnimationRuntimeUtils.ProjectOnPlane(fromDir, crossDir);
                        toDir = AnimationRuntimeUtils.ProjectOnPlane(toDir, crossDir);
                    }
                    else
                    {
                        toDir = fromDir;
                    }
                }

                float angle = Mathf.Clamp(Vector3.Angle(fromDir, toDir), minL, maxL);
                Quaternion rotToSource = crossDir.sqrMagnitude > k_SqrEpsilon
                    ? Quaternion.AngleAxis(angle, crossDir)
                    : Quaternion.identity;

                if (doWorldUp && toDir.sqrMagnitude > k_SqrEpsilon)
                {
                    Vector3 wupCross = Vector3.Cross(parentSpaceWorldUp, toDir);
                    Vector3 rup = rotToSource * drivenLRot * maskedUpAxis;
                    Vector3 rupCross = Vector3.Cross(rup, toDir);
                    if (wupCross.sqrMagnitude > k_SqrEpsilon && rupCross.sqrMagnitude > k_SqrEpsilon)
                    {
                        Vector3 wupProject = Vector3.Cross(wupCross.normalized, toDir).normalized;
                        Vector3 rupProject = Vector3.Cross(rupCross.normalized, toDir).normalized;
                        rotToSource = QuaternionExt.FromToRotation(rupProject, wupProject) * rotToSource;
                    }
                }

                accumDeltaRot = QuaternionExt.Add(accumDeltaRot, QuaternionExt.Scale(sourceOffsets[i] * rotToSource, nw));
                accumWeights += nw;
            }

            if (accumWeights < k_MinWeight)
            {
                AnimationRuntimeUtils.PassThrough(stream, driven);
                return;
            }

            accumDeltaRot = QuaternionExt.NormalizeSafe(accumDeltaRot);
            if (accumWeights < 1f)
                accumDeltaRot = Quaternion.Lerp(Quaternion.identity, accumDeltaRot, accumWeights);

            Quaternion newRot = accumDeltaRot * drivenLRot;
            if (isAxisMasked)
                newRot = Quaternion.Euler(AnimationRuntimeUtils.Lerp(drivenLRot.eulerAngles, newRot.eulerAngles, axesMask));

            Vector3 offsetEuler = drivenOffset.Get(stream);
            if (offsetEuler.sqrMagnitude > 0f)
                newRot *= Quaternion.Euler(offsetEuler);

            driven.SetLocalRotation(stream, Quaternion.Lerp(drivenLRot, newRot, w));
        }

        private Vector3 ComputeWorldUpVector(AnimationStream stream, Vector3 drivenWPos)
        {
            switch (worldUpType)
            {
                case WorldUpType.SceneUp:
                    return Vector3.up;
                case WorldUpType.ObjectUp:
                    return worldUpObject.IsValid(stream) ? (worldUpObject.GetPosition(stream) - drivenWPos).normalized : Vector3.zero;
                case WorldUpType.ObjectRotationUp:
                    return (worldUpObject.IsValid(stream) ? worldUpObject.GetRotation(stream) : Quaternion.identity) * worldUpAxis;
                case WorldUpType.Vector:
                    return worldUpAxis;
                default:
                    return Vector3.zero;
            }
        }
    }

    public class MultiAimConstraintJobBinder<T> : AnimationJobBinder<MultiAimConstraintJob, T>
        where T : struct, IAnimationJobData, IMultiAimConstraintData
    {
        public override MultiAimConstraintJob Create(Animator animator, ref T data, Component component)
        {
            WeightedTransformArray sourceObjects = data.sourceObjects;
            int count = sourceObjects.Count;

            var job = default(MultiAimConstraintJob);
            try
            {
                job.driven = ReadWriteTransformHandle.Bind(animator, data.constrainedObject);
                job.drivenOffset = Vector3Property.Bind(animator, component, data.offsetVector3Property);
                job.aimAxis = data.aimAxis;
                job.upAxis = data.upAxis;
                job.worldUpType = (MultiAimConstraintJob.WorldUpType)data.worldUpType;
                job.worldUpAxis = data.worldUpAxis;
                job.axesMask = new Vector3(
                    data.constrainedXAxis ? 1f : 0f,
                    data.constrainedYAxis ? 1f : 0f,
                    data.constrainedZAxis ? 1f : 0f);
                job.minLimit = FloatProperty.Bind(animator, component, data.minLimitFloatProperty);
                job.maxLimit = FloatProperty.Bind(animator, component, data.maxLimitFloatProperty);

                if (data.constrainedObject.parent != null)
                    job.drivenParent = ReadOnlyTransformHandle.Bind(animator, data.constrainedObject.parent);

                if (data.worldUpObject != null)
                    job.worldUpObject = ReadOnlyTransformHandle.Bind(animator, data.worldUpObject);

                job.sourceOffsets = new NativeArray<Quaternion>(count, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
                job.weightBuffer = new NativeArray<float>(count, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);

                WeightedTransformArrayBinder.BindReadOnlyTransforms(animator, component, sourceObjects, out job.sourceTransforms);
                WeightedTransformArrayBinder.BindWeights(animator, component, sourceObjects, data.sourceObjectsProperty, out job.sourceWeights);

                Vector3 drivenPos = data.constrainedObject.position;
                Matrix4x4 parentInvWorld = data.constrainedObject.parent != null
                    ? data.constrainedObject.parent.worldToLocalMatrix
                    : Matrix4x4.identity;
                Vector3 drivenAimDir = data.constrainedObject.localRotation * data.aimAxis;
                for (int i = 0; i < count; i++)
                {
                    if (data.maintainOffset)
                    {
                        Vector3 toSrc = parentInvWorld.MultiplyVector(sourceObjects.GetTransform(i).position - drivenPos);
                        job.sourceOffsets[i] = toSrc.sqrMagnitude > 1e-8f
                            ? QuaternionExt.FromToRotation(toSrc, drivenAimDir)
                            : Quaternion.identity;
                    }
                    else
                    {
                        job.sourceOffsets[i] = Quaternion.identity;
                    }
                }

                return job;
            }
            catch
            {
                Destroy(job);
                throw;
            }
        }

        public override void Destroy(MultiAimConstraintJob job)
        {
            if (job.sourceTransforms.IsCreated) job.sourceTransforms.Dispose();
            if (job.sourceWeights.IsCreated) job.sourceWeights.Dispose();
            if (job.sourceOffsets.IsCreated) job.sourceOffsets.Dispose();
            if (job.weightBuffer.IsCreated) job.weightBuffer.Dispose();
        }
    }
}
