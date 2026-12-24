// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem.XR
{
    [global::UnityEngine.InputSystem.Layouts.InputControlLayout(stateType = typeof(global::UnityEngine.InputSystem.XR.PoseState))]
    public unsafe partial class PoseControl : global::UnityEngine.InputSystem.InputControl<global::UnityEngine.InputSystem.XR.PoseState>
    {
        public global::UnityEngine.InputSystem.Controls.Vector3Control angularVelocity { get; set; }
        public global::UnityEngine.InputSystem.Controls.ButtonControl isTracked { get; set; }
        public global::UnityEngine.InputSystem.Controls.Vector3Control position { get; set; }
        public global::UnityEngine.InputSystem.Controls.QuaternionControl rotation { get; set; }
        public global::UnityEngine.InputSystem.Controls.IntegerControl trackingState { get; set; }
        public global::UnityEngine.InputSystem.Controls.Vector3Control velocity { get; set; }

        public PoseControl()
        {
            m_StateBlock.format = InputStateBlock.FormatPose;
            m_StateBlock.sizeInBits = 480;
        }

        protected override global::UnityEngine.InputSystem.Utilities.FourCC CalculateOptimizedControlDataType()
        {
            if (m_StateBlock.format == InputStateBlock.FormatPose && m_StateBlock.sizeInBits == 480 && m_ProcessorStack == null)
                return InputStateBlock.FormatPose;
            return InputStateBlock.FormatInvalid;
        }

        protected override void FinishSetup()
        {
            if (isTracked == null) isTracked = TryGetChildControl<ButtonControl>("isTracked");
            if (trackingState == null) trackingState = TryGetChildControl<IntegerControl>("trackingState");
            if (position == null) position = TryGetChildControl<Vector3Control>("position");
            if (rotation == null) rotation = TryGetChildControl<QuaternionControl>("rotation");
            if (velocity == null) velocity = TryGetChildControl<Vector3Control>("velocity");
            if (angularVelocity == null) angularVelocity = TryGetChildControl<Vector3Control>("angularVelocity");
            base.FinishSetup();
        }

        public override global::UnityEngine.InputSystem.XR.PoseState ReadUnprocessedValueFromState(void* statePtr)
        {
            if (statePtr == null || m_StateBlock.sizeInBits == 0)
                return default;
            if (m_StateBlock.format == InputStateBlock.FormatPose && m_StateBlock.sizeInBits >= 480)
                return *(PoseState*)((byte*)statePtr + m_StateBlock.byteOffset);
            var result = default(PoseState);
            if (isTracked != null) result.isTracked = isTracked.ReadValueFromState(statePtr) > 0.5f;
            if (trackingState != null)
            {
#if UNITY_INPUT_SYSTEM_ENABLE_XR
                result.trackingState = (UnityEngine.XR.InputTrackingState)trackingState.ReadValueFromState(statePtr);
#else
                result.trackingState = (uint)trackingState.ReadValueFromState(statePtr);
#endif
            }
            if (position != null) result.position = position.ReadValueFromState(statePtr);
            if (rotation != null) result.rotation = rotation.ReadValueFromState(statePtr);
            if (velocity != null) result.velocity = velocity.ReadValueFromState(statePtr);
            if (angularVelocity != null) result.angularVelocity = angularVelocity.ReadValueFromState(statePtr);
            return result;
        }

        public override void WriteValueIntoState(global::UnityEngine.InputSystem.XR.PoseState value, void* statePtr)
        {
            if (statePtr == null || m_StateBlock.sizeInBits == 0)
                return;
            if (m_StateBlock.format == InputStateBlock.FormatPose && m_StateBlock.sizeInBits >= 480)
            {
                *(PoseState*)((byte*)statePtr + m_StateBlock.byteOffset) = value;
                return;
            }
            isTracked?.WriteValueIntoState(value.isTracked ? 1f : 0f, statePtr);
            trackingState?.WriteValueIntoState((int)value.trackingState, statePtr);
            position?.WriteValueIntoState(value.position, statePtr);
            rotation?.WriteValueIntoState(value.rotation, statePtr);
            velocity?.WriteValueIntoState(value.velocity, statePtr);
            angularVelocity?.WriteValueIntoState(value.angularVelocity, statePtr);
        }
    }
}
