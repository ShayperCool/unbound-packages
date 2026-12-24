// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    public sealed partial class MinMaxRangeSliderAttribute : UnityEngine.PropertyAttribute
    {
        public float Max;
        public float Min;
        public MinMaxRangeSliderAttribute(float min, float max) { }
    }
}
