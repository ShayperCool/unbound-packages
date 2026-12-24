// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.DualShock.LowLevel
{
    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Explicit, Size = 9)]
    public unsafe partial struct DualSenseHIDInputReport : global::UnityEngine.InputSystem.LowLevel.IInputStateTypeInfo
    {
        public static global::UnityEngine.InputSystem.Utilities.FourCC Format;
        [global::System.Runtime.InteropServices.FieldOffset(6)]
        [global::UnityEngine.InputSystem.Layouts.InputControl(defaultState = 8, format = "BIT", layout = "Dpad", name = "dpad", sizeInBits = 4u)]
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 0u, format = "BIT", layout = "DiscreteButton", name = "dpad/up", parameters = "minValue=7,maxValue=1,nullValue=8,wrapAtValue=7", sizeInBits = 4u)]
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 0u, format = "BIT", layout = "DiscreteButton", name = "dpad/right", parameters = "minValue=1,maxValue=3", sizeInBits = 4u)]
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 0u, format = "BIT", layout = "DiscreteButton", name = "dpad/down", parameters = "minValue=3,maxValue=5", sizeInBits = 4u)]
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 0u, format = "BIT", layout = "DiscreteButton", name = "dpad/left", parameters = "minValue=5, maxValue=7", sizeInBits = 4u)]
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 4u, displayName = "Square", name = "buttonWest")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 5u, displayName = "Cross", name = "buttonSouth")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 6u, displayName = "Circle", name = "buttonEast")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 7u, displayName = "Triangle", name = "buttonNorth")]
        public byte buttons0;
        [global::System.Runtime.InteropServices.FieldOffset(7)]
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 0u, name = "leftShoulder")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 1u, name = "rightShoulder")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 2u, layout = "Button", name = "leftTriggerButton")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 3u, layout = "Button", name = "rightTriggerButton")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 4u, displayName = "Share", name = "select")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 5u, displayName = "Options", name = "start")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 6u, name = "leftStickPress")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 7u, name = "rightStickPress")]
        public byte buttons1;
        [global::System.Runtime.InteropServices.FieldOffset(8)]
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 0u, displayName = "System", layout = "Button", name = "systemButton")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 1u, displayName = "Touchpad Press", layout = "Button", name = "touchpadButton")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(bit = 2u, displayName = "Mic Mute", layout = "Button", name = "micButton")]
        public byte buttons2;
        [global::System.Runtime.InteropServices.FieldOffset(0)]
        [global::UnityEngine.InputSystem.Layouts.InputControl(format = "VC2B", layout = "Stick", name = "leftStick")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(format = "BYTE", name = "leftStick/x", offset = 0u, parameters = "normalize,normalizeMin=0,normalizeMax=1,normalizeZero=0.5")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(format = "BYTE", name = "leftStick/left", offset = 0u, parameters = "normalize,normalizeMin=0,normalizeMax=1,normalizeZero=0.5,clamp=1,clampMin=0,clampMax=0.5,invert")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(format = "BYTE", name = "leftStick/right", offset = 0u, parameters = "normalize,normalizeMin=0,normalizeMax=1,normalizeZero=0.5,clamp=1,clampMin=0.5,clampMax=1")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(format = "BYTE", name = "leftStick/y", offset = 1u, parameters = "invert,normalize,normalizeMin=0,normalizeMax=1,normalizeZero=0.5")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(format = "BYTE", name = "leftStick/up", offset = 1u, parameters = "normalize,normalizeMin=0,normalizeMax=1,normalizeZero=0.5,clamp=1,clampMin=0,clampMax=0.5,invert")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(format = "BYTE", name = "leftStick/down", offset = 1u, parameters = "normalize,normalizeMin=0,normalizeMax=1,normalizeZero=0.5,clamp=1,clampMin=0.5,clampMax=1,invert=false")]
        public byte leftStickX;
        [global::System.Runtime.InteropServices.FieldOffset(1)]
        public byte leftStickY;
        [global::System.Runtime.InteropServices.FieldOffset(4)]
        [global::UnityEngine.InputSystem.Layouts.InputControl(format = "BYTE", name = "leftTrigger")]
        public byte leftTrigger;
        [global::System.Runtime.InteropServices.FieldOffset(2)]
        [global::UnityEngine.InputSystem.Layouts.InputControl(format = "VC2B", layout = "Stick", name = "rightStick")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(format = "BYTE", name = "rightStick/x", offset = 0u, parameters = "normalize,normalizeMin=0,normalizeMax=1,normalizeZero=0.5")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(format = "BYTE", name = "rightStick/left", offset = 0u, parameters = "normalize,normalizeMin=0,normalizeMax=1,normalizeZero=0.5,clamp=1,clampMin=0,clampMax=0.5,invert")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(format = "BYTE", name = "rightStick/right", offset = 0u, parameters = "normalize,normalizeMin=0,normalizeMax=1,normalizeZero=0.5,clamp=1,clampMin=0.5,clampMax=1")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(format = "BYTE", name = "rightStick/y", offset = 1u, parameters = "invert,normalize,normalizeMin=0,normalizeMax=1,normalizeZero=0.5")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(format = "BYTE", name = "rightStick/up", offset = 1u, parameters = "normalize,normalizeMin=0,normalizeMax=1,normalizeZero=0.5,clamp=1,clampMin=0,clampMax=0.5,invert")]
        [global::UnityEngine.InputSystem.Layouts.InputControl(format = "BYTE", name = "rightStick/down", offset = 1u, parameters = "normalize,normalizeMin=0,normalizeMax=1,normalizeZero=0.5,clamp=1,clampMin=0.5,clampMax=1,invert=false")]
        public byte rightStickX;
        [global::System.Runtime.InteropServices.FieldOffset(3)]
        public byte rightStickY;
        [global::System.Runtime.InteropServices.FieldOffset(5)]
        [global::UnityEngine.InputSystem.Layouts.InputControl(format = "BYTE", name = "rightTrigger")]
        public byte rightTrigger;
        public global::UnityEngine.InputSystem.Utilities.FourCC format { get => default; }
    }
}
