// Clean-room Unbound Input System implementation.
using System;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem.Controls
{
    [Serializable]
    public unsafe partial class ButtonControl : AxisControl
    {
        public float pressPoint = -1f;
        internal uint m_LastPressedUpdateCount;
        internal uint m_LastReleasedUpdateCount;

        public float pressPointOrDefault => pressPoint > 0f ? pressPoint : InputSystem.settings.defaultButtonPressPoint;

        public ButtonControl()
        {
            m_StateBlock.format = InputStateBlock.FormatBit;
            m_StateBlock.sizeInBits = 1;
        }

        public bool IsValueConsideredPressed(float value)
        {
            return value >= pressPointOrDefault;
        }

        public bool isPressed
        {
            get
            {
                var ptr = currentStatePtr;
                return ptr != null && IsValueConsideredPressed(ReadValueFromState(ptr));
            }
        }

        public bool wasPressedThisFrame
        {
            get
            {
                if (m_Device != null && m_Device.m_PressedThisFrameMask != null &&
                    m_StateBlock.format == InputStateBlock.FormatBit && m_StateBlock.sizeInBits == 1)
                {
                    uint byteIdx = m_StateBlock.byteOffset + (m_StateBlock.bitOffset >> 3);
                    if (byteIdx < (uint)m_Device.m_StateSizeInBytes &&
                        (((byte*)m_Device.m_PressedThisFrameMask)[byteIdx] & (1 << (int)(m_StateBlock.bitOffset & 7u))) != 0)
                        return true;
                }
                else if (m_LastPressedUpdateCount == InputState.s_UpdateCount && InputState.s_UpdateCount > 0)
                {
                    return true;
                }
                var cur = currentStatePtr;
                var prev = previousFrameStatePtr;
                if (cur == null || prev == null) return false;
                return IsValueConsideredPressed(ReadValueFromState(cur)) && !IsValueConsideredPressed(ReadValueFromState(prev));
            }
        }

        public bool wasReleasedThisFrame
        {
            get
            {
                if (m_Device != null && m_Device.m_ReleasedThisFrameMask != null &&
                    m_StateBlock.format == InputStateBlock.FormatBit && m_StateBlock.sizeInBits == 1)
                {
                    uint byteIdx = m_StateBlock.byteOffset + (m_StateBlock.bitOffset >> 3);
                    if (byteIdx < (uint)m_Device.m_StateSizeInBytes &&
                        (((byte*)m_Device.m_ReleasedThisFrameMask)[byteIdx] & (1 << (int)(m_StateBlock.bitOffset & 7u))) != 0)
                        return true;
                }
                else if (m_LastReleasedUpdateCount == InputState.s_UpdateCount && InputState.s_UpdateCount > 0)
                {
                    return true;
                }
                var cur = currentStatePtr;
                var prev = previousFrameStatePtr;
                if (cur == null || prev == null) return false;
                return !IsValueConsideredPressed(ReadValueFromState(cur)) && IsValueConsideredPressed(ReadValueFromState(prev));
            }
        }

        protected override FourCC CalculateOptimizedControlDataType()
        {
            if (m_StateBlock.format == InputStateBlock.FormatBit && m_StateBlock.sizeInBits == 1 && m_ProcessorStack == null && !invert && !normalize && !scale && clamp == Clamp.None)
                return InputStateBlock.FormatBit;
            return base.CalculateOptimizedControlDataType();
        }
    }
}
