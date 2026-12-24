// Clean-room Unbound Input System implementation.
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.LowLevel;

namespace UnityEngine.InputSystem.Controls
{
    [InputControlLayout(hideInUI = true)]
    public unsafe partial class AnyKeyControl : ButtonControl
    {
        public AnyKeyControl()
        {
            m_StateBlock.sizeInBits = KeyboardState.kSizeInBits;
            m_StateBlock.format = InputStateBlock.FormatBit;
        }

        public override float ReadUnprocessedValueFromState(void* statePtr)
        {
            if (statePtr == null) return 0f;
            byte* p = (byte*)statePtr + m_StateBlock.byteOffset;
            uint byteCount = m_StateBlock.alignedSizeInBytes;
            for (uint i = 0; i < byteCount; i++)
            {
                // Skip bit 0 (Key.None) on byte 0
                byte b = i == 0 ? (byte)(p[0] & ~1) : p[i];
                if (b != 0) return 1f;
            }
            return 0f;
        }
    }
}
