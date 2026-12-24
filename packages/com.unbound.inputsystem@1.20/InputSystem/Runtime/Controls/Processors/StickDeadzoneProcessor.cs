// Clean-room Unbound Input System implementation.
namespace UnityEngine.InputSystem.Processors
{
    public unsafe partial class StickDeadzoneProcessor : InputProcessor<Vector2>
    {
        public float min;
        public float max;

        private float minOrDefault => min == 0f ? InputSystem.settings.defaultDeadzoneMin : min;
        private float maxOrDefault => max == 0f ? InputSystem.settings.defaultDeadzoneMax : max;

        public StickDeadzoneProcessor() { }

        public override Vector2 Process(Vector2 value, InputControl control = default)
        {
            float mag = value.magnitude;
            float minVal = minOrDefault;
            float maxVal = maxOrDefault;
            if (mag < minVal || mag <= 0f)
                return Vector2.zero;
            if (mag >= maxVal)
                return value / mag;
            float range = maxVal - minVal;
            if (range <= 0f)
                return value / mag;
            float scaled = (mag - minVal) / range;
            return value * (scaled / mag);
        }

        public override string ToString() => $"StickDeadzone(min={minOrDefault},max={maxOrDefault})";
    }
}
