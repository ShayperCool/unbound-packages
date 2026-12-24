using Unity.Burst;
using Unity.Collections;

namespace UnityEngine.Animations.Rigging
{
    [BurstCompile]
    internal struct RigSyncSceneToStreamJob : IAnimationJob
    {
        public NativeArray<TransformSceneHandle> sceneTransforms;
        public NativeArray<TransformStreamHandle> streamTransforms;

        public NativeArray<PropertySceneHandle> sceneFloatProperties;
        public NativeArray<PropertyStreamHandle> streamFloatProperties;
        public NativeArray<float> floatPropertyBuffer;

        public NativeArray<PropertySceneHandle> sceneIntProperties;
        public NativeArray<PropertyStreamHandle> streamIntProperties;
        public NativeArray<int> intPropertyBuffer;

        public NativeArray<PropertySceneHandle> rigWeightSceneProperties;
        public NativeArray<PropertyStreamHandle> rigWeightStreamProperties;
        public NativeArray<float> rigWeightBuffer;
        public NativeArray<byte> rigStates;
        public NativeArray<int> rigConstraintCounts;

        public NativeArray<PropertySceneHandle> constraintWeightSceneProperties;
        public NativeArray<PropertyStreamHandle> constraintWeightStreamProperties;
        public NativeArray<PropertyStreamHandle> modulatedConstraintWeightProperties;
        public NativeArray<float> constraintWeightBuffer;

        public void ProcessRootMotion(AnimationStream stream)
        {
        }

        public void ProcessAnimation(AnimationStream stream)
        {
            // 1. Sync scene transforms into stream (respecting clip mask)
            int txCount = streamTransforms.Length;
            for (int i = 0; i < txCount; i++)
            {
                TransformSceneHandle sceneHandle = sceneTransforms[i];
                if (sceneHandle.IsValid(stream))
                {
                    sceneHandle.GetLocalTRS(stream, out Vector3 pos, out Quaternion rot, out Vector3 scale);
                    streamTransforms[i].SetLocalTRS(stream, pos, rot, scale, true);
                }
            }

            // 2. Sync float/bool/vector properties
            if (sceneFloatProperties.Length > 0)
            {
                AnimationSceneHandleUtility.ReadFloats(stream, sceneFloatProperties, floatPropertyBuffer);
                AnimationStreamHandleUtility.WriteFloats(stream, streamFloatProperties, floatPropertyBuffer, true);
            }

            // 3. Sync int properties
            if (sceneIntProperties.Length > 0)
            {
                AnimationSceneHandleUtility.ReadInts(stream, sceneIntProperties, intPropertyBuffer);
                AnimationStreamHandleUtility.WriteInts(stream, streamIntProperties, intPropertyBuffer, true);
            }

            // 4. Sync Rig & Constraint weights and compute modulated effective weights
            if (rigWeightSceneProperties.Length > 0)
            {
                AnimationSceneHandleUtility.ReadFloats(stream, rigWeightSceneProperties, rigWeightBuffer);
                AnimationStreamHandleUtility.WriteFloats(stream, rigWeightStreamProperties, rigWeightBuffer, true);
                AnimationStreamHandleUtility.ReadFloats(stream, rigWeightStreamProperties, rigWeightBuffer);
            }

            if (constraintWeightSceneProperties.Length > 0)
            {
                AnimationSceneHandleUtility.ReadFloats(stream, constraintWeightSceneProperties, constraintWeightBuffer);
                AnimationStreamHandleUtility.WriteFloats(stream, constraintWeightStreamProperties, constraintWeightBuffer, true);
                AnimationStreamHandleUtility.ReadFloats(stream, constraintWeightStreamProperties, constraintWeightBuffer);

                int cIdx = 0;
                int rigCount = rigStates.Length;
                for (int r = 0; r < rigCount; r++)
                {
                    float rigW = rigStates[r] != 0 ? rigWeightBuffer[r] : 0f;
                    int count = rigConstraintCounts[r];
                    for (int j = 0; j < count; j++)
                    {
                        constraintWeightBuffer[cIdx] *= rigW;
                        cIdx++;
                    }
                }

                AnimationStreamHandleUtility.WriteFloats(stream, modulatedConstraintWeightProperties, constraintWeightBuffer, false);
            }
        }

        public void Destroy()
        {
            if (sceneTransforms.IsCreated) sceneTransforms.Dispose();
            if (streamTransforms.IsCreated) streamTransforms.Dispose();
            if (sceneFloatProperties.IsCreated) sceneFloatProperties.Dispose();
            if (streamFloatProperties.IsCreated) streamFloatProperties.Dispose();
            if (floatPropertyBuffer.IsCreated) floatPropertyBuffer.Dispose();
            if (sceneIntProperties.IsCreated) sceneIntProperties.Dispose();
            if (streamIntProperties.IsCreated) streamIntProperties.Dispose();
            if (intPropertyBuffer.IsCreated) intPropertyBuffer.Dispose();
            if (rigWeightSceneProperties.IsCreated) rigWeightSceneProperties.Dispose();
            if (rigWeightStreamProperties.IsCreated) rigWeightStreamProperties.Dispose();
            if (rigWeightBuffer.IsCreated) rigWeightBuffer.Dispose();
            if (rigStates.IsCreated) rigStates.Dispose();
            if (rigConstraintCounts.IsCreated) rigConstraintCounts.Dispose();
            if (constraintWeightSceneProperties.IsCreated) constraintWeightSceneProperties.Dispose();
            if (constraintWeightStreamProperties.IsCreated) constraintWeightStreamProperties.Dispose();
            if (modulatedConstraintWeightProperties.IsCreated) modulatedConstraintWeightProperties.Dispose();
            if (constraintWeightBuffer.IsCreated) constraintWeightBuffer.Dispose();
        }
    }
}
