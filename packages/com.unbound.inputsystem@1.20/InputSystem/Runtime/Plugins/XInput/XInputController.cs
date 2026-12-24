// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.XInput
{
    [global::UnityEngine.InputSystem.Layouts.InputControlLayout(displayName = "Xbox Controller")]
    public unsafe partial class XInputController : global::UnityEngine.InputSystem.Gamepad
    {
        public global::UnityEngine.InputSystem.XInput.XInputController.DeviceFlags flags { get; private set; }
        public global::UnityEngine.InputSystem.Controls.ButtonControl menu { get; protected set; }
        public global::UnityEngine.InputSystem.XInput.XInputController.DeviceSubType subType { get; private set; }
        public global::UnityEngine.InputSystem.Controls.ButtonControl view { get; protected set; }
        public XInputController() { }
        protected override void FinishSetup()
        {
            base.FinishSetup();
            menu = startButton;
            view = selectButton;
        }
        [global::System.Serializable]
        internal partial struct Capabilities
        {
            public global::UnityEngine.InputSystem.XInput.XInputController.DeviceType type;
            public global::UnityEngine.InputSystem.XInput.XInputController.DeviceSubType subType;
            public global::UnityEngine.InputSystem.XInput.XInputController.DeviceFlags flags;
        }
        [global::System.Flags]
        public enum DeviceFlags
        {
            ForceFeedbackSupported = 1,
            Wireless = 2,
            VoiceSupported = 4,
            PluginModulesSupported = 8,
            NoNavigation = 16,
        }
        public enum DeviceSubType
        {
            Unknown = 0,
            Gamepad = 1,
            Wheel = 2,
            ArcadeStick = 3,
            FlightStick = 4,
            DancePad = 5,
            Guitar = 6,
            GuitarAlternate = 7,
            DrumKit = 8,
            GuitarBass = 11,
            ArcadePad = 19,
        }
    }
}
