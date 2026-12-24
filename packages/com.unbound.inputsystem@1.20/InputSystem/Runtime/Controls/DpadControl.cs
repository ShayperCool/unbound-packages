// Clean-room Unbound Input System implementation.
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.LowLevel;

namespace UnityEngine.InputSystem.Controls
{
    public unsafe partial class DpadControl : Vector2Control
    {
        public ButtonControl up { get; set; }
        public ButtonControl down { get; set; }
        public ButtonControl left { get; set; }
        public ButtonControl right { get; set; }

        public DpadControl()
        {
            m_StateBlock.sizeInBits = 4;
            m_StateBlock.format = InputStateBlock.FormatBit;
        }

        protected override void FinishSetup()
        {
            if (up == null) up = TryGetChildControl<ButtonControl>("up");
            if (down == null) down = TryGetChildControl<ButtonControl>("down");
            if (left == null) left = TryGetChildControl<ButtonControl>("left");
            if (right == null) right = TryGetChildControl<ButtonControl>("right");
            base.FinishSetup();
        }

        public static Vector2 MakeDpadVector(bool up, bool down, bool left, bool right, bool normalize = true)
        {
            float y = (up ? 1f : 0f) - (down ? 1f : 0f);
            float x = (right ? 1f : 0f) - (left ? 1f : 0f);
            if (normalize && x != 0f && y != 0f)
            {
                const float invSqrt2 = 0.70710678f;
                x *= invSqrt2;
                y *= invSqrt2;
            }
            return new Vector2(x, y);
        }

        public static Vector2 MakeDpadVector(float up, float down, float left, float right)
        {
            return new Vector2(right - left, up - down);
        }

        public override Vector2 ReadUnprocessedValueFromState(void* statePtr)
        {
            if (statePtr == null) return Vector2.zero;
            bool u = up != null && up.IsValueConsideredPressed(up.ReadValueFromState(statePtr));
            bool d = down != null && down.IsValueConsideredPressed(down.ReadValueFromState(statePtr));
            bool l = left != null && left.IsValueConsideredPressed(left.ReadValueFromState(statePtr));
            bool r = right != null && right.IsValueConsideredPressed(right.ReadValueFromState(statePtr));
            return MakeDpadVector(u, d, l, r, normalize: true);
        }

        public override void WriteValueIntoState(Vector2 value, void* statePtr)
        {
            if (statePtr == null) return;
            up?.WriteValueIntoState(value.y > 0f ? value.y : 0f, statePtr);
            down?.WriteValueIntoState(value.y < 0f ? -value.y : 0f, statePtr);
            left?.WriteValueIntoState(value.x < 0f ? -value.x : 0f, statePtr);
            right?.WriteValueIntoState(value.x > 0f ? value.x : 0f, statePtr);
        }

        [InputControlLayout(hideInUI = true)]
        public unsafe partial class DpadAxisControl : AxisControl
        {
            public int component { get; set; }

            public DpadAxisControl()
            {
            }

            protected override void FinishSetup()
            {
                base.FinishSetup();
            }

            public override float ReadUnprocessedValueFromState(void* statePtr)
            {
                if (parent is DpadControl dpad)
                {
                    var v = dpad.ReadUnprocessedValueFromState(statePtr);
                    return component == 0 ? v.x : v.y;
                }
                return 0f;
            }
        }
    }
}
