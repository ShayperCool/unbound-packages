// Clean-room Unbound Input System implementation.
using System;
using UnityEngine.InputSystem.Layouts;

namespace UnityEngine.InputSystem.Composites
{
    public unsafe partial class Vector2Composite : InputBindingComposite<Vector2>
    {
        [InputControl(layout = "Axis")] public int up;
        [InputControl(layout = "Axis")] public int down;
        [InputControl(layout = "Axis")] public int left;
        [InputControl(layout = "Axis")] public int right;

        [Obsolete("Use Mode.DigitalNormalized with 'mode' instead")]
        public bool normalize = true;

        public Mode mode = Mode.DigitalNormalized;

        public Vector2Composite() { }

        public override Vector2 ReadValue(ref InputBindingCompositeContext context)
        {
            var effectiveMode = mode;
            if (effectiveMode == Mode.Analog)
            {
                float u = context.ReadValue<float>(up);
                float d = context.ReadValue<float>(down);
                float l = context.ReadValue<float>(left);
                float r = context.ReadValue<float>(right);
                return new Vector2(r - l, u - d);
            }

            bool uPressed = context.ReadValueAsButton(up);
            bool dPressed = context.ReadValueAsButton(down);
            bool lPressed = context.ReadValueAsButton(left);
            bool rPressed = context.ReadValueAsButton(right);

            bool shouldNormalize = effectiveMode == Mode.DigitalNormalized;
            return Controls.DpadControl.MakeDpadVector(uPressed, dPressed, lPressed, rPressed, shouldNormalize);
        }

        public override float EvaluateMagnitude(ref InputBindingCompositeContext context)
        {
            return ReadValue(ref context).magnitude;
        }

        public enum Mode
        {
            DigitalNormalized = 0,
            Digital = 1,
            Analog = 2,
        }
    }
}
