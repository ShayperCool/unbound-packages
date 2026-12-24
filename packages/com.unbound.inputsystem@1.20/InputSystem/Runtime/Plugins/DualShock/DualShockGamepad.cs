// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.DualShock
{
    [global::UnityEngine.InputSystem.Layouts.InputControlLayout(displayName = "PlayStation Controller")]
    public unsafe partial class DualShockGamepad : global::UnityEngine.InputSystem.Gamepad, global::UnityEngine.InputSystem.DualShock.IDualShockHaptics
    {
        public global::UnityEngine.InputSystem.Controls.ButtonControl L1 { get; protected set; }
        public global::UnityEngine.InputSystem.Controls.ButtonControl L2 { get; protected set; }
        public global::UnityEngine.InputSystem.Controls.ButtonControl L3 { get; protected set; }
        public global::UnityEngine.InputSystem.Controls.ButtonControl R1 { get; protected set; }
        public global::UnityEngine.InputSystem.Controls.ButtonControl R2 { get; protected set; }
        public global::UnityEngine.InputSystem.Controls.ButtonControl R3 { get; protected set; }
        public static global::UnityEngine.InputSystem.DualShock.DualShockGamepad current { get; private set; }
        public global::UnityEngine.InputSystem.Controls.ButtonControl optionsButton { get; protected set; }
        public global::UnityEngine.InputSystem.Controls.ButtonControl shareButton { get; protected set; }
        public global::UnityEngine.InputSystem.Controls.ButtonControl touchpadButton { get; protected set; }
        public DualShockGamepad() { }
        protected override void FinishSetup()
        {
            base.FinishSetup();
            L1 = leftShoulder;
            L2 = leftTrigger;
            L3 = leftStickButton;
            R1 = rightShoulder;
            R2 = rightTrigger;
            R3 = rightStickButton;
            optionsButton = startButton;
            shareButton = selectButton;
            touchpadButton = TryGetChildControl<global::UnityEngine.InputSystem.Controls.ButtonControl>("touchpadButton");
        }
        public override void MakeCurrent()
        {
            base.MakeCurrent();
            current = this;
        }
        protected override void OnRemoved()
        {
            base.OnRemoved();
            if (current == this)
                current = InputSystem.GetDevice<DualShockGamepad>();
        }
        public virtual void SetLightBarColor(global::UnityEngine.Color color) {  }
    }
}
