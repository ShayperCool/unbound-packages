using Unity.Burst;

namespace UnityEngine.Animations.Rigging
{
    [BurstCompile]
    public struct DampedTransformJob : IWeightedAnimationJob
    {
        private const float k_FixedDt = 0.01667f;
        private const float k_DampFactor = 40f;
        private const float k_SqrEpsilon = 1e-8f;

        public ReadWriteTransformHandle driven;
        public ReadOnlyTransformHandle source;
        public FloatProperty dampPosition;
        public FloatProperty dampRotation;
        public AffineTransform localBindTx;
        public AffineTransform prevDrivenTx;
        public Vector3 aimBindAxis;

        public FloatProperty jobWeight { get; set; }

        public void ProcessRootMotion(AnimationStream stream)
        {
        }

        public void ProcessAnimation(AnimationStream stream)
        {
            float w = jobWeight.Get(stream);
            float streamDt = Mathf.Abs(stream.deltaTime);

            driven.GetGlobalTR(stream, out Vector3 drivenPos, out Quaternion drivenRot);

            if (w > 0f && streamDt > 0f)
            {
                source.GetGlobalTR(stream, out Vector3 sourcePos, out Quaternion sourceRot);
                AffineTransform targetTx = new AffineTransform(sourcePos, sourceRot) * localBindTx;
                targetTx.translation = Vector3.Lerp(drivenPos, targetTx.translation, w);
                targetTx.rotation = Quaternion.Lerp(drivenRot, targetTx.rotation, w);

                float dampPosW = AnimationRuntimeUtils.Square(1f - Mathf.Clamp01(dampPosition.Get(stream)));
                float dampRotW = AnimationRuntimeUtils.Square(1f - Mathf.Clamp01(dampRotation.Get(stream)));
                bool doAim = aimBindAxis.sqrMagnitude > k_SqrEpsilon;

                while (streamDt > 0f)
                {
                    float factoredDt = k_DampFactor * Mathf.Min(k_FixedDt, streamDt);
                    prevDrivenTx.translation += (targetTx.translation - prevDrivenTx.translation) * dampPosW * factoredDt;
                    prevDrivenTx.rotation *= Quaternion.Lerp(
                        Quaternion.identity,
                        Quaternion.Inverse(prevDrivenTx.rotation) * targetTx.rotation,
                        dampRotW * factoredDt);

                    if (doAim)
                    {
                        Vector3 fromDir = prevDrivenTx.rotation * aimBindAxis;
                        Vector3 toDir = sourcePos - prevDrivenTx.translation;
                        Vector3 cross = Vector3.Cross(fromDir, toDir);
                        if (cross.sqrMagnitude > k_SqrEpsilon)
                        {
                            prevDrivenTx.rotation = Quaternion.AngleAxis(Vector3.Angle(fromDir, toDir), cross.normalized) * prevDrivenTx.rotation;
                        }
                    }

                    streamDt -= k_FixedDt;
                }

                driven.SetGlobalTR(stream, prevDrivenTx.translation, prevDrivenTx.rotation);
            }
            else
            {
                prevDrivenTx.Set(drivenPos, drivenRot);
                AnimationRuntimeUtils.PassThrough(stream, driven);
            }
        }
    }

    public class DampedTransformJobBinder<T> : AnimationJobBinder<DampedTransformJob, T>
        where T : struct, IAnimationJobData, IDampedTransformData
    {
        public override DampedTransformJob Create(Animator animator, ref T data, Component component)
        {
            var drivenTx = new AffineTransform(data.constrainedObject.position, data.constrainedObject.rotation);
            var sourceTx = new AffineTransform(data.sourceObject.position, data.sourceObject.rotation);

            Vector3 aimAxis = Vector3.zero;
            if (data.maintainAim && AnimationRuntimeUtils.SqrDistance(drivenTx.translation, sourceTx.translation) > 0f)
            {
                aimAxis = Quaternion.Inverse(drivenTx.rotation) * (sourceTx.translation - drivenTx.translation).normalized;
            }

            return new DampedTransformJob
            {
                driven = ReadWriteTransformHandle.Bind(animator, data.constrainedObject),
                source = ReadOnlyTransformHandle.Bind(animator, data.sourceObject),
                dampPosition = FloatProperty.Bind(animator, component, data.dampPositionFloatProperty),
                dampRotation = FloatProperty.Bind(animator, component, data.dampRotationFloatProperty),
                localBindTx = sourceTx.InverseMul(drivenTx),
                prevDrivenTx = drivenTx,
                aimBindAxis = aimAxis
            };
        }

        public override void Destroy(DampedTransformJob job)
        {
        }
    }
}
