// Clean-room Unbound Input System implementation.
using UnityEngine.InputSystem.Layouts;

namespace UnityEngine.InputSystem.Composites
{
    public unsafe partial class Vector3Composite : InputBindingComposite<Vector3>
    {
        [InputControl(layout = "Axis")] public int up;
        [InputControl(layout = "Axis")] public int down;
        [InputControl(layout = "Axis")] public int left;
        [InputControl(layout = "Axis")] public int right;
        [InputControl(layout = "Axis")] public int forward;
        [InputControl(layout = "Axis")] public int backward;

        public Mode mode = Mode.Analog;

        public Vector3Composite() { }

        public override Vector3 ReadValue(ref InputBindingCompositeContext context)
        {
            if (mode == Mode.Analog)
            {
                float u = context.ReadValue<float>(up);
                float d = context.ReadValue<float>(down);
                float l = context.ReadValue<float>(left);
                float r = context.ReadValue<float>(right);
                float f = context.ReadValue<float>(forward);
                float b = context.ReadValue<float>(backward);
                return new Vector3(r - l, u - d, f - b);
            }

            float x = (context.ReadValueAsButton(right) ? 1f : 0f) - (context.ReadValueAsButton(left) ? 1f : 0f);
            float y = (context.ReadValueAsButton(up) ? 1f : 0f) - (context.ReadValueAsButton(down) ? 1f : 0f);
            float z = (context.ReadValueAsButton(forward) ? 1f : 0f) - (context.ReadValueAsButton(backward) ? 1f : 0f);
            var v = new Vector3(x, y, z);
            if (mode == Mode.DigitalNormalized && v.sqrMagnitude > 0f)
                v.Normalize();
            return v;
        }

        public override float EvaluateMagnitude(ref InputBindingCompositeContext context)
        {
            return ReadValue(ref context).magnitude;
        }

        public enum Mode
        {
            Analog = 0,
            DigitalNormalized = 1,
            Digital = 2,
        }
    }
}
