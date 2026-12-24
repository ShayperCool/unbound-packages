using System;

namespace UnityEngine.Animations.Rigging
{
    public interface ITransformProvider
    {
        Transform transform { get; set; }
    }

    public interface IWeightProvider
    {
        float weight { get; set; }
    }

    [Serializable]
    public struct WeightedTransform : IEquatable<WeightedTransform>, ITransformProvider, IWeightProvider
    {
        public Transform transform;
        public float weight;

        Transform ITransformProvider.transform
        {
            get => transform;
            set => transform = value;
        }

        float IWeightProvider.weight
        {
            get => weight;
            set => weight = value;
        }

        public WeightedTransform(Transform transform, float weight)
        {
            this.transform = transform;
            this.weight = weight;
        }

        public static WeightedTransform Default(float weight)
        {
            return new WeightedTransform(null, weight);
        }

        public bool Equals(WeightedTransform other)
        {
            return transform == other.transform && weight == other.weight;
        }
    }
}
