// Clean-room Unbound Input System implementation.
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem.Controls
{
    public unsafe partial class IntegerControl : InputControl<int>
    {
        public IntegerControl()
        {
            m_StateBlock.format = InputStateBlock.FormatInt;
            m_StateBlock.sizeInBits = 32;
        }

        public override int ReadUnprocessedValueFromState(void* statePtr)
        {
            return statePtr != null ? m_StateBlock.ReadInt(statePtr) : 0;
        }

        public override void WriteValueIntoState(int value, void* statePtr)
        {
            if (statePtr != null)
                m_StateBlock.WriteInt(statePtr, value);
        }

        protected override FourCC CalculateOptimizedControlDataType()
        {
            return m_StateBlock.format == InputStateBlock.FormatInt && m_ProcessorStack == null
                ? InputStateBlock.FormatInt
                : InputStateBlock.FormatInvalid;
        }
    }
}
