// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.Android.LowLevel
{
    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential)]
    public unsafe partial struct AndroidGameControllerState : global::UnityEngine.InputSystem.LowLevel.IInputStateTypeInfo
    {
        public const int MaxAxes = 48;
        public const int MaxButtons = 220;
        [global::UnityEngine.InputSystem.Layouts.InputControl(format = "VEC2", layout = "Dpad", name = "dpad", offset = 88u, sizeInBits = 64u, variants = "DpadAxes")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 0u, format = "FLT", name = "dpad/right", offset = 0u, parameters = "clamp=3,clampConstant=0,clampMin=0,clampMax=1", sizeInBits = 32u, variants = "DpadAxes")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 0u, format = "FLT", name = "dpad/left", offset = 0u, parameters = "clamp=3,clampConstant=0,clampMin=-1,clampMax=0,invert", sizeInBits = 32u, variants = "DpadAxes")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 0u, format = "FLT", name = "dpad/down", offset = 4u, parameters = "clamp=3,clampConstant=0,clampMin=0,clampMax=1", sizeInBits = 32u, variants = "DpadAxes")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 0u, format = "FLT", name = "dpad/up", offset = 4u, parameters = "clamp=3,clampConstant=0,clampMin=-1,clampMax=0,invert", sizeInBits = 32u, variants = "DpadAxes")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(name = "leftTrigger", offset = 120u, parameters = "clamp=1,clampMin=0,clampMax=1.0", variants = "Gamepad")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(name = "rightTrigger", offset = 116u, parameters = "clamp=1,clampMin=0,clampMax=1.0", variants = "Gamepad")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(name = "leftStick", variants = "Gamepad")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(name = "leftStick/y", parameters = "invert", variants = "Gamepad")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(name = "leftStick/up", parameters = "invert,clamp=1,clampMin=-1.0,clampMax=0.0", variants = "Gamepad")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(name = "leftStick/down", parameters = "invert=false,clamp=1,clampMin=0,clampMax=1.0", variants = "Gamepad")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(name = "rightStick", offset = 72u, sizeInBits = 128u, variants = "Gamepad")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(name = "rightStick/x", variants = "Gamepad")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(name = "rightStick/y", offset = 12u, parameters = "invert", variants = "Gamepad")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(name = "rightStick/up", offset = 12u, parameters = "invert,clamp=1,clampMin=-1.0,clampMax=0.0", variants = "Gamepad")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(name = "rightStick/down", offset = 12u, parameters = "invert=false,clamp=1,clampMin=0,clampMax=1.0", variants = "Gamepad")]
        public fixed float axis[48];
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 19u, layout = "Dpad", name = "dpad", sizeInBits = 4u, variants = "DpadButtons")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 19u, name = "dpad/up", variants = "DpadButtons")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 20u, name = "dpad/down", variants = "DpadButtons")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 21u, name = "dpad/left", variants = "DpadButtons")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 22u, name = "dpad/right", variants = "DpadButtons")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 96u, name = "buttonSouth", variants = "Gamepad")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 99u, name = "buttonWest", variants = "Gamepad")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 100u, name = "buttonNorth", variants = "Gamepad")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 97u, name = "buttonEast", variants = "Gamepad")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 106u, name = "leftStickPress", variants = "Gamepad")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 107u, name = "rightStickPress", variants = "Gamepad")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 102u, name = "leftShoulder", variants = "Gamepad")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 103u, name = "rightShoulder", variants = "Gamepad")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 108u, name = "start", variants = "Gamepad")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 109u, name = "select", variants = "Gamepad")]
        public fixed uint buttons[7];
        public static global::UnityEngine.InputSystem.Utilities.FourCC kFormat;
        public global::UnityEngine.InputSystem.Utilities.FourCC format { get => default; }
        public global::UnityEngine.InputSystem.Android.LowLevel.AndroidGameControllerState WithAxis(global::UnityEngine.InputSystem.Android.LowLevel.AndroidAxis axis, float value) { return default; }
        public global::UnityEngine.InputSystem.Android.LowLevel.AndroidGameControllerState WithButton(global::UnityEngine.InputSystem.Android.LowLevel.AndroidKeyCode code, bool value = true) { return default; }
        public unsafe partial class Variants
        {
            public const string DPadAxes = "DpadAxes";
            public const string DPadButtons = "DpadButtons";
            public const string Gamepad = "Gamepad";
            public const string Joystick = "Joystick";
            public Variants() { }
        }
    }
}
