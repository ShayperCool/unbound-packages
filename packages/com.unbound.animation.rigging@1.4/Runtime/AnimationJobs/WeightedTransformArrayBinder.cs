using Unity.Collections;

namespace UnityEngine.Animations.Rigging
{
    public class WeightedTransformArrayBinder
    {
        public static void BindReadOnlyTransforms(
            Animator animator,
            Component component,
            WeightedTransformArray weightedTransformArray,
            out NativeArray<ReadOnlyTransformHandle> transforms)
        {
            int count = weightedTransformArray.Count;
            transforms = new NativeArray<ReadOnlyTransformHandle>(count, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            try
            {
                for (int i = 0; i < count; i++)
                    transforms[i] = ReadOnlyTransformHandle.Bind(animator, weightedTransformArray.GetTransform(i));
            }
            catch
            {
                if (transforms.IsCreated)
                    transforms.Dispose();
                transforms = default;
                throw;
            }
        }

        public static void BindReadWriteTransforms(
            Animator animator,
            Component component,
            WeightedTransformArray weightedTransformArray,
            out NativeArray<ReadWriteTransformHandle> transforms)
        {
            int count = weightedTransformArray.Count;
            transforms = new NativeArray<ReadWriteTransformHandle>(count, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            try
            {
                for (int i = 0; i < count; i++)
                    transforms[i] = ReadWriteTransformHandle.Bind(animator, weightedTransformArray.GetTransform(i));
            }
            catch
            {
                if (transforms.IsCreated)
                    transforms.Dispose();
                transforms = default;
                throw;
            }
        }

        public static void BindWeights(
            Animator animator,
            Component component,
            WeightedTransformArray weightedTransformArray,
            string name,
            out NativeArray<PropertyStreamHandle> weights)
        {
            int count = weightedTransformArray.Count;
            weights = new NativeArray<PropertyStreamHandle>(count, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            try
            {
                Transform t = component.transform;
                System.Type compType = component.GetType();
                for (int i = 0; i < count; i++)
                {
                    string propName = name + ".m_Item" + i + ".weight";
                    weights[i] = animator.BindStreamProperty(t, compType, propName);
                }
            }
            catch
            {
                if (weights.IsCreated)
                    weights.Dispose();
                weights = default;
                throw;
            }
        }
    }
}
