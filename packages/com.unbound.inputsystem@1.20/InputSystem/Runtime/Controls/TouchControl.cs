// Clean-room Unbound Input System implementation.
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.LowLevel;

namespace UnityEngine.InputSystem.Controls
{
    [InputControlLayout(stateType = typeof(TouchState))]
    public unsafe partial class TouchControl : InputControl<TouchState>
    {
        public TouchPressControl press { get; set; }
        public IntegerControl displayIndex { get; set; }
        public IntegerControl touchId { get; set; }
        public Vector2Control position { get; set; }
        public DeltaControl delta { get; set; }
        public AxisControl pressure { get; set; }
        public Vector2Control radius { get; set; }
        public TouchPhaseControl phase { get; set; }
        public ButtonControl indirectTouch { get; set; }
        public ButtonControl tap { get; set; }
        public IntegerControl tapCount { get; set; }
        public DoubleControl startTime { get; set; }
        public Vector2Control startPosition { get; set; }

        public bool isInProgress
        {
            get
            {
                if (phase == null) return false;
                var p = phase.ReadValue();
                return p == TouchPhase.Began || p == TouchPhase.Moved || p == TouchPhase.Stationary;
            }
        }

        public TouchControl()
        {
            m_StateBlock.format = TouchState.Format;
            m_StateBlock.sizeInBits = 56 * 8;
        }

        protected override void FinishSetup()
        {
            if (touchId == null) touchId = TryGetChildControl<IntegerControl>("touchId");
            if (position == null) position = TryGetChildControl<Vector2Control>("position");
            if (delta == null) delta = TryGetChildControl<DeltaControl>("delta");
            if (pressure == null) pressure = TryGetChildControl<AxisControl>("pressure");
            if (radius == null) radius = TryGetChildControl<Vector2Control>("radius");
            if (phase == null) phase = TryGetChildControl<TouchPhaseControl>("phase");
            if (press == null) press = TryGetChildControl<TouchPressControl>("press");
            if (tapCount == null) tapCount = TryGetChildControl<IntegerControl>("tapCount");
            if (displayIndex == null) displayIndex = TryGetChildControl<IntegerControl>("displayIndex");
            if (tap == null) tap = TryGetChildControl<ButtonControl>("tap");
            if (indirectTouch == null) indirectTouch = TryGetChildControl<ButtonControl>("indirectTouch");
            if (startTime == null) startTime = TryGetChildControl<DoubleControl>("startTime");
            if (startPosition == null) startPosition = TryGetChildControl<Vector2Control>("startPosition");
            base.FinishSetup();
        }

        public override TouchState ReadUnprocessedValueFromState(void* statePtr)
        {
            if (statePtr == null) return default;
            TouchState result = default;
            UnsafeUtility.MemCpy(UnsafeUtility.AddressOf(ref result), (byte*)statePtr + m_StateBlock.byteOffset, sizeof(TouchState));
            return result;
        }

        public override void WriteValueIntoState(TouchState value, void* statePtr)
        {
            if (statePtr == null) return;
            UnsafeUtility.MemCpy((byte*)statePtr + m_StateBlock.byteOffset, UnsafeUtility.AddressOf(ref value), sizeof(TouchState));
        }
    }
}
