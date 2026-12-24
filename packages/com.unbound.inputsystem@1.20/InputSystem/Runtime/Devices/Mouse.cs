// Clean-room Unbound Input System implementation.
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.LowLevel;

namespace UnityEngine.InputSystem
{
    [InputControlLayout(isGenericTypeOfDevice = true, stateType = typeof(MouseState))]
    public unsafe partial class Mouse : Pointer, IInputStateCallbackReceiver
    {
        public static new Mouse current { get; private set; }

        public DeltaControl scroll { get; protected set; }
        public ButtonControl leftButton { get; protected set; }
        public ButtonControl middleButton { get; protected set; }
        public ButtonControl rightButton { get; protected set; }
        public ButtonControl backButton { get; protected set; }
        public ButtonControl forwardButton { get; protected set; }
        public IntegerControl clickCount { get; protected set; }

        public Mouse() { }

        protected override void FinishSetup()
        {
            base.FinishSetup();
            if (scroll == null) scroll = TryGetChildControl<DeltaControl>("scroll");
            if (leftButton == null) leftButton = TryGetChildControl<ButtonControl>("leftButton");
            if (press == null) press = leftButton;
            if (rightButton == null) rightButton = TryGetChildControl<ButtonControl>("rightButton");
            if (middleButton == null) middleButton = TryGetChildControl<ButtonControl>("middleButton");
            if (forwardButton == null) forwardButton = TryGetChildControl<ButtonControl>("forwardButton");
            if (backButton == null) backButton = TryGetChildControl<ButtonControl>("backButton");
            if (clickCount == null) clickCount = TryGetChildControl<IntegerControl>("clickCount");
        }

        public override void MakeCurrent()
        {
            base.MakeCurrent();
            current = this;
        }

        protected override void OnAdded()
        {
            base.OnAdded();
        }

        protected override void OnRemoved()
        {
            base.OnRemoved();
            if (current == this)
                current = InputSystem.GetDevice<Mouse>();
        }

        public void WarpCursorPosition(Vector2 position)
        {
            var cmd = WarpMousePositionCommand.Create(position);
            ExecuteCommand(ref cmd);
        }

        protected new void OnNextUpdate()
        {
            base.OnNextUpdate();
            if (scroll != null && m_CurrentStatePtr != null && m_DefaultStatePtr != null)
                scroll.m_StateBlock.CopyToFrom(m_CurrentStatePtr, m_DefaultStatePtr);
        }

        protected new void OnStateEvent(InputEventPtr eventPtr)
        {
            base.OnStateEvent(eventPtr);
        }

        void UnityEngine.InputSystem.LowLevel.IInputStateCallbackReceiver.OnNextUpdate() => OnNextUpdate();
        void UnityEngine.InputSystem.LowLevel.IInputStateCallbackReceiver.OnStateEvent(InputEventPtr eventPtr) => OnStateEvent(eventPtr);
        bool UnityEngine.InputSystem.LowLevel.IInputStateCallbackReceiver.GetStateOffsetForEvent(InputControl control, InputEventPtr eventPtr, ref uint offset) => false;
    }
}
