// Clean-room Unbound Input System implementation.
using UnityEngine.InputSystem.LowLevel;

namespace UnityEngine.InputSystem.Controls
{
    public unsafe partial class DoubleControl : InputControl<double>
    {
        public DoubleControl()
        {
            m_StateBlock.format = InputStateBlock.FormatDouble;
            m_StateBlock.sizeInBits = 64;
        }

        public override double ReadUnprocessedValueFromState(void* statePtr)
        {
            return statePtr != null ? m_StateBlock.ReadDouble(statePtr) : 0.0;
        }

        public override void WriteValueIntoState(double value, void* statePtr)
        {
            if (statePtr != null)
                m_StateBlock.WriteDouble(statePtr, value);
        }
    }
}
