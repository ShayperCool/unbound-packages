// Clean-room Unbound Input System implementation.
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem.Controls
{
    public unsafe partial class QuaternionControl : InputControl<Quaternion>
    {
        public AxisControl x { get; set; }
        public AxisControl y { get; set; }
        public AxisControl z { get; set; }
        public AxisControl w { get; set; }

        public QuaternionControl()
        {
            m_StateBlock.format = InputStateBlock.FormatQuaternion;
            m_StateBlock.sizeInBits = 128;
        }

        protected override void FinishSetup()
        {
            if (x == null) x = TryGetChildControl<AxisControl>("x");
            if (y == null) y = TryGetChildControl<AxisControl>("y");
            if (z == null) z = TryGetChildControl<AxisControl>("z");
            if (w == null) w = TryGetChildControl<AxisControl>("w");
            base.FinishSetup();
        }

        public override Quaternion ReadUnprocessedValueFromState(void* statePtr)
        {
            if (statePtr == null) return Quaternion.identity;
            if (m_OptimizedControlDataType == InputStateBlock.FormatQuaternion || (x == null && y == null && z == null && w == null))
                return *(Quaternion*)((byte*)statePtr + m_StateBlock.byteOffset);
            return new Quaternion(
                x != null ? x.ReadValueFromState(statePtr) : 0f,
                y != null ? y.ReadValueFromState(statePtr) : 0f,
                z != null ? z.ReadValueFromState(statePtr) : 0f,
                w != null ? w.ReadValueFromState(statePtr) : 1f);
        }

        public override void WriteValueIntoState(Quaternion value, void* statePtr)
        {
            if (statePtr == null) return;
            if (m_StateBlock.format == InputStateBlock.FormatQuaternion)
            {
                *(Quaternion*)((byte*)statePtr + m_StateBlock.byteOffset) = value;
                return;
            }
            x?.WriteValueIntoState(value.x, statePtr);
            y?.WriteValueIntoState(value.y, statePtr);
            z?.WriteValueIntoState(value.z, statePtr);
            w?.WriteValueIntoState(value.w, statePtr);
        }

        protected override FourCC CalculateOptimizedControlDataType()
        {
            if (m_StateBlock.format == InputStateBlock.FormatQuaternion && m_ProcessorStack == null)
                return InputStateBlock.FormatQuaternion;
            return InputStateBlock.FormatInvalid;
        }
    }
}
