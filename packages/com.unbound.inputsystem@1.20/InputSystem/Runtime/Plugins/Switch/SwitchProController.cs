// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.Switch
{
    public abstract unsafe partial class SwitchProController : global::UnityEngine.InputSystem.Gamepad
    {
        public global::UnityEngine.InputSystem.Controls.ButtonControl aButton => buttonEast;
        public global::UnityEngine.InputSystem.Controls.ButtonControl bButton => buttonSouth;
        public global::UnityEngine.InputSystem.Controls.ButtonControl xButton => buttonNorth;
        public global::UnityEngine.InputSystem.Controls.ButtonControl yButton => buttonWest;
    }
}
