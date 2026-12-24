// Clean-room Unbound Input System implementation.
using System;

namespace UnityEngine.InputSystem.Processors
{
    public unsafe partial class AxisDeadzoneProcessor : InputProcessor<float>
    {
        public float min;
        public float max;

        private float minOrDefault => min == 0f ? InputSystem.settings.defaultDeadzoneMin : min;
        private float maxOrDefault => max == 0f ? InputSystem.settings.defaultDeadzoneMax : max;

        public AxisDeadzoneProcessor() { }

        public override float Process(float value, InputControl control = default)
        {
            float minVal = minOrDefault;
            float maxVal = maxOrDefault;
            float abs = Mathf.Abs(value);
            if (abs < minVal)
                return 0f;
            if (abs > maxVal)
                return Mathf.Sign(value);
            float range = maxVal - minVal;
            if (range <= 0f)
                return Mathf.Sign(value);
            float t = (abs - minVal) / range;
            return value < 0f ? -t : t;
        }

        public override string ToString() => $"AxisDeadzone(min={minOrDefault},max={maxOrDefault})";
    }
}
