// Clean-room Unbound Input System implementation.
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem.Controls
{
    public unsafe partial class Vector3Control : InputControl<Vector3>
    {
        public AxisControl x { get; set; }
        public AxisControl y { get; set; }
        public AxisControl z { get; set; }

        public Vector3Control()
        {
            m_StateBlock.format = InputStateBlock.FormatVector3;
            m_StateBlock.sizeInBits = 96;
        }

        protected override void FinishSetup()
        {
            if (x == null) x = TryGetChildControl<AxisControl>("x");
            if (y == null) y = TryGetChildControl<AxisControl>("y");
            if (z == null) z = TryGetChildControl<AxisControl>("z");
            base.FinishSetup();
        }

        public override Vector3 ReadUnprocessedValueFromState(void* statePtr)
        {
            if (statePtr == null) return Vector3.zero;
            if (m_OptimizedControlDataType == InputStateBlock.FormatVector3 || (x == null && y == null && z == null))
                return *(Vector3*)((byte*)statePtr + m_StateBlock.byteOffset);
            return new Vector3(
                x != null ? x.ReadValueFromState(statePtr) : 0f,
                y != null ? y.ReadValueFromState(statePtr) : 0f,
                z != null ? z.ReadValueFromState(statePtr) : 0f);
        }

        public override void WriteValueIntoState(Vector3 value, void* statePtr)
        {
            if (statePtr == null) return;
            if (m_StateBlock.format == InputStateBlock.FormatVector3)
            {
                *(Vector3*)((byte*)statePtr + m_StateBlock.byteOffset) = value;
                return;
            }
            x?.WriteValueIntoState(value.x, statePtr);
            y?.WriteValueIntoState(value.y, statePtr);
            z?.WriteValueIntoState(value.z, statePtr);
        }

        public override float EvaluateMagnitude(void* statePtr)
        {
            return statePtr != null ? ReadValueFromState(statePtr).magnitude : 0f;
        }

        protected override FourCC CalculateOptimizedControlDataType()
        {
            if (m_StateBlock.format == InputStateBlock.FormatVector3
                && (x == null || x.optimizedControlDataType == InputStateBlock.FormatFloat)
                && (y == null || y.optimizedControlDataType == InputStateBlock.FormatFloat)
                && (z == null || z.optimizedControlDataType == InputStateBlock.FormatFloat))
                return InputStateBlock.FormatVector3;
            return InputStateBlock.FormatInvalid;
        }
    }
}
