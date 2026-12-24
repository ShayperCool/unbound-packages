// Clean-room Unbound Input System implementation.
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.LowLevel;

namespace UnityEngine.InputSystem
{
    [InputControlLayout(isGenericTypeOfDevice = true, stateType = typeof(PointerState))]
    public unsafe partial class Pointer : InputDevice, IInputStateCallbackReceiver
    {
        public static Pointer current { get; internal set; }

        public Vector2Control position { get; protected set; }
        public DeltaControl delta { get; protected set; }
        public Vector2Control radius { get; protected set; }
        public AxisControl pressure { get; protected set; }
        public ButtonControl press { get; protected set; }
        public IntegerControl displayIndex { get; protected set; }

        public Pointer() { }

        protected override void FinishSetup()
        {
            base.FinishSetup();
            if (position == null) position = TryGetChildControl<Vector2Control>("position");
            if (delta == null) delta = TryGetChildControl<DeltaControl>("delta");
            if (radius == null) radius = TryGetChildControl<Vector2Control>("radius");
            if (pressure == null) pressure = TryGetChildControl<AxisControl>("pressure");
            if (press == null) press = TryGetChildControl<ButtonControl>("press");
            if (displayIndex == null) displayIndex = TryGetChildControl<IntegerControl>("displayIndex");
        }

        public override void MakeCurrent()
        {
            base.MakeCurrent();
            current = this;
        }

        protected override void OnRemoved()
        {
            base.OnRemoved();
            if (current == this)
                current = InputSystem.GetDevice<Pointer>();
        }

        protected void OnNextUpdate()
        {
            if (delta != null && m_CurrentStatePtr != null && m_DefaultStatePtr != null)
                delta.m_StateBlock.CopyToFrom(m_CurrentStatePtr, m_DefaultStatePtr);
        }

        protected void OnStateEvent(InputEventPtr eventPtr)
        {
        }

        void UnityEngine.InputSystem.LowLevel.IInputStateCallbackReceiver.OnNextUpdate() => OnNextUpdate();
        void UnityEngine.InputSystem.LowLevel.IInputStateCallbackReceiver.OnStateEvent(InputEventPtr eventPtr) => OnStateEvent(eventPtr);
        bool UnityEngine.InputSystem.LowLevel.IInputStateCallbackReceiver.GetStateOffsetForEvent(InputControl control, InputEventPtr eventPtr, ref uint offset) => false;
    }
}
