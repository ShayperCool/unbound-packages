// Clean-room Unbound Input System implementation.
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem.Controls
{
    public unsafe partial class Vector2Control : InputControl<Vector2>
    {
        public AxisControl x { get; set; }
        public AxisControl y { get; set; }

        public Vector2Control()
        {
            m_StateBlock.format = InputStateBlock.FormatVector2;
            m_StateBlock.sizeInBits = 64;
        }

        protected override void FinishSetup()
        {
            if (x == null) x = TryGetChildControl<AxisControl>("x");
            if (y == null) y = TryGetChildControl<AxisControl>("y");
            base.FinishSetup();
        }

        public override Vector2 ReadUnprocessedValueFromState(void* statePtr)
        {
            if (statePtr == null || m_StateBlock.sizeInBits == 0) return Vector2.zero;
            if (m_StateBlock.format == InputStateBlock.FormatVector2 && x == null && y == null)
                return *(Vector2*)((byte*)statePtr + m_StateBlock.byteOffset);
            if (m_OptimizedControlDataType == InputStateBlock.FormatVector2)
                return *(Vector2*)((byte*)statePtr + m_StateBlock.byteOffset);
            float vx = x != null ? x.ReadValueFromState(statePtr) : *(float*)((byte*)statePtr + m_StateBlock.byteOffset);
            float vy = y != null ? y.ReadValueFromState(statePtr) : *(float*)((byte*)statePtr + m_StateBlock.byteOffset + 4);
            return new Vector2(vx, vy);
        }

        public override void WriteValueIntoState(Vector2 value, void* statePtr)
        {
            if (statePtr == null || m_StateBlock.sizeInBits == 0) return;
            if (m_StateBlock.format == InputStateBlock.FormatVector2)
            {
                *(Vector2*)((byte*)statePtr + m_StateBlock.byteOffset) = value;
                return;
            }
            x?.WriteValueIntoState(value.x, statePtr);
            y?.WriteValueIntoState(value.y, statePtr);
        }

        public override float EvaluateMagnitude(void* statePtr)
        {
            return statePtr != null ? ReadValueFromState(statePtr).magnitude : 0f;
        }

        protected override FourCC CalculateOptimizedControlDataType()
        {
            if (m_StateBlock.sizeInBits == 0)
                return InputStateBlock.FormatInvalid;
            if (m_StateBlock.format == InputStateBlock.FormatVector2
                && (x == null || x.optimizedControlDataType == InputStateBlock.FormatFloat)
                && (y == null || y.optimizedControlDataType == InputStateBlock.FormatFloat)
                && (x == null || y == null || y.stateBlock.byteOffset == x.stateBlock.byteOffset + 4))
                return InputStateBlock.FormatVector2;
            return InputStateBlock.FormatInvalid;
        }
    }
}
