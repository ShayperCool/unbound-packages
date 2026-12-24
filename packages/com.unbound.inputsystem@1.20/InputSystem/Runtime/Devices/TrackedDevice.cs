// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Layouts;

namespace UnityEngine.InputSystem
{
    [InputControlLayout(displayName = "Tracked Device", isGenericTypeOfDevice = true)]
    public unsafe partial class TrackedDevice : InputDevice
    {
        public IntegerControl trackingState { get; protected set; }
        public ButtonControl isTracked { get; protected set; }
        public Vector3Control devicePosition { get; protected set; }
        public QuaternionControl deviceRotation { get; protected set; }

        public TrackedDevice() { }

        protected override void FinishSetup()
        {
            base.FinishSetup();
            trackingState = TryGetChildControl<IntegerControl>("trackingState");
            isTracked = TryGetChildControl<ButtonControl>("isTracked");
            devicePosition = TryGetChildControl<Vector3Control>("devicePosition");
            deviceRotation = TryGetChildControl<QuaternionControl>("deviceRotation");
        }
    }
}
