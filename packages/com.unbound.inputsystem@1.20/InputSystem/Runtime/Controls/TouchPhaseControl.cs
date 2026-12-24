// Clean-room Unbound Input System implementation.
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.LowLevel;

namespace UnityEngine.InputSystem.Controls
{
    [InputControlLayout(hideInUI = true)]
    public unsafe partial class TouchPhaseControl : InputControl<TouchPhase>
    {
        public TouchPhaseControl()
        {
            m_StateBlock.format = InputStateBlock.FormatByte;
            m_StateBlock.sizeInBits = 8;
        }

        public override TouchPhase ReadUnprocessedValueFromState(void* statePtr)
        {
            if (statePtr == null) return TouchPhase.None;
            return (TouchPhase)m_StateBlock.ReadInt(statePtr);
        }

        public override void WriteValueIntoState(TouchPhase value, void* statePtr)
        {
            if (statePtr == null) return;
            m_StateBlock.WriteInt(statePtr, (int)value);
        }
    }
}
