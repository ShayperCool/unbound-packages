// Clean-room Unbound Input System implementation.
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.LowLevel;

namespace UnityEngine.InputSystem.Controls
{
    [InputControlLayout(hideInUI = true)]
    public unsafe partial class TouchPressControl : ButtonControl
    {
        public TouchPressControl()
        {
            m_StateBlock.format = InputStateBlock.FormatByte;
            m_StateBlock.sizeInBits = 8;
        }

        protected override void FinishSetup()
        {
            base.FinishSetup();
        }

        public override float ReadUnprocessedValueFromState(void* statePtr)
        {
            if (statePtr == null) return 0f;
            var phase = (TouchPhase)m_StateBlock.ReadInt(statePtr);
            return (phase == TouchPhase.Began || phase == TouchPhase.Moved || phase == TouchPhase.Stationary) ? 1f : 0f;
        }

        public override void WriteValueIntoState(float value, void* statePtr)
        {
            if (statePtr == null) return;
            m_StateBlock.WriteInt(statePtr, value >= 0.5f ? (int)TouchPhase.Began : (int)TouchPhase.Ended);
        }
    }
}
