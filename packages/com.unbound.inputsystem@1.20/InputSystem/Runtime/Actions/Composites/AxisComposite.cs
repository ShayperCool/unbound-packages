// Clean-room Unbound Input System implementation.
using UnityEngine.InputSystem.Layouts;

namespace UnityEngine.InputSystem.Composites
{
    public unsafe partial class AxisComposite : InputBindingComposite<float>
    {
        [InputControl(layout = "Axis")] public int negative;
        [InputControl(layout = "Axis")] public int positive;

        public float minValue = -1f;
        public float maxValue = 1f;
        public WhichSideWins whichSideWins = WhichSideWins.Neither;

        public float midPoint => (maxValue + minValue) * 0.5f;

        public AxisComposite() { }

        public override float ReadValue(ref InputBindingCompositeContext context)
        {
            float neg = Mathf.Abs(context.ReadValue<float>(negative));
            float pos = Mathf.Abs(context.ReadValue<float>(positive));
            bool negActive = neg > 0f;
            bool posActive = pos > 0f;

            if (negActive && posActive)
            {
                switch (whichSideWins)
                {
                    case WhichSideWins.Neither: return midPoint;
                    case WhichSideWins.Positive: negActive = false; break;
                    case WhichSideWins.Negative: posActive = false; break;
                }
            }

            float mid = midPoint;
            if (negActive)
                return mid - (mid - minValue) * neg;
            if (posActive)
                return mid + (maxValue - mid) * pos;
            return mid;
        }

        public override float EvaluateMagnitude(ref InputBindingCompositeContext context)
        {
            float v = ReadValue(ref context);
            float mid = midPoint;
            if (v < mid)
                return Mathf.Abs(mid - minValue) > 0f ? Mathf.Abs(v - mid) / Mathf.Abs(mid - minValue) : 0f;
            return Mathf.Abs(maxValue - mid) > 0f ? Mathf.Abs(v - mid) / Mathf.Abs(maxValue - mid) : 0f;
        }

        public enum WhichSideWins
        {
            Neither = 0,
            Positive = 1,
            Negative = 2,
        }
    }
}
