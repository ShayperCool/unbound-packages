// Clean-room Unbound Input System implementation.
namespace UnityEngine.InputSystem.Processors
{
    public unsafe partial class NormalizeProcessor : InputProcessor<float>
    {
        public float min;
        public float max;
        public float zero;

        public NormalizeProcessor() { }

        public override float Process(float value, InputControl control) => Normalize(value, min, max, zero);

        public static float Normalize(float value, float min, float max, float zero)
        {
            if (zero < min)
                zero = min;
            if (Mathf.Approximately(value, min))
                return min < zero ? -1f : 0f;
            float pct = (value - min) / (max - min);
            if (Mathf.Approximately(zero, min))
                return Mathf.Clamp01(pct);
            float zeroPct = (zero - min) / (max - min);
            if (pct < zeroPct)
                return -1f + (pct / zeroPct);
            return (pct - zeroPct) / (1f - zeroPct);
        }

        public override string ToString() => $"Normalize(min={min},max={max},zero={zero})";
    }
}
