// Clean-room Unbound Input System implementation.
using UnityEngine.InputSystem.LowLevel;

namespace UnityEngine.InputSystem.Controls
{
    public unsafe partial class DiscreteButtonControl : ButtonControl
    {
        public int minValue;
        public int maxValue;
        public int wrapAtValue;
        public int nullValue;
        public WriteMode writeMode;

        public DiscreteButtonControl()
        {
            m_StateBlock.format = InputStateBlock.FormatBit;
            m_StateBlock.sizeInBits = 1;
        }

        protected override void FinishSetup()
        {
            base.FinishSetup();
        }

        public override float ReadUnprocessedValueFromState(void* statePtr)
        {
            if (statePtr == null) return 0f;
            int val = m_StateBlock.ReadInt(statePtr);
            if (minValue <= maxValue)
                return (val >= minValue && val <= maxValue) ? 1f : 0f;
            return (val >= minValue || val <= maxValue) ? 1f : 0f;
        }

        public override void WriteValueIntoState(float value, void* statePtr)
        {
            if (statePtr == null || writeMode == WriteMode.WriteDisabled)
                return;
            m_StateBlock.WriteInt(statePtr, value >= pressPointOrDefault ? maxValue : nullValue);
        }

        public enum WriteMode
        {
            WriteDisabled = 0,
            WriteNullAndMaxValue = 1,
        }
    }
}
