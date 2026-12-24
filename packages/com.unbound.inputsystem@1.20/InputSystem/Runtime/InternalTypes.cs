// Clean-room internal types required by layouts, low-level interfaces, and serialization.
using System;
using System.Runtime.InteropServices;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem
{
    public unsafe partial class InputAction
    {
        [Flags]
        internal enum ActionFlags
        {
            WantsInitialStateCheck = 1 << 0,
        }
    }

    public unsafe partial struct InputBinding
    {
        [Flags]
        internal enum Flags
        {
            None = 0,
            Composite = 1 << 2,
            PartOfComposite = 1 << 3,
        }
    }

    public unsafe partial struct InputControlScheme
    {
        public unsafe partial struct DeviceRequirement
        {
            [Flags]
            internal enum Flags
            {
                None = 0,
                Optional = 1 << 0,
                Or = 1 << 1,
            }
        }
    }

    public unsafe partial class InputDevice
    {
        [Flags]
        internal enum DeviceFlags
        {
            UpdateBeforeRender = 1 << 0,
            HasStateCallbacks = 1 << 1,
            HasControlsWithDefaultState = 1 << 2,
            HasDontResetControls = 1 << 10,
            HasEventMerger = 1 << 13,
            HasEventPreProcessor = 1 << 14,
            Remote = 1 << 3,
            Native = 1 << 4,
            DisabledInFrontend = 1 << 5,
            DisabledInRuntime = 1 << 7,
            DisabledWhileInBackground = 1 << 8,
            Added = 1 << 9,
            CanRunInBackgroundHasBeenQueried = 1 << 11,
            CanRunInBackground = 1 << 12,
        }
    }
}

namespace UnityEngine.InputSystem.LowLevel
{
    internal interface IEventMerger
    {
        bool MergeForward(InputEventPtr currentEventPtr, InputEventPtr nextEventPtr);
    }

    internal interface IEventPreProcessor
    {
        bool PreProcessEvent(InputEventPtr currentEventPtr);
    }

    internal interface ICustomDeviceReset
    {
        void Reset();
    }

    internal enum InputEventHandledPolicy
    {
        Default = 0,
    }

    [StructLayout(LayoutKind.Explicit, Size = 36)]
    internal struct PointerState : IInputStateTypeInfo
    {
        public static FourCC Format => new FourCC('P', 'T', 'R');
        public FourCC format => Format;
        [FieldOffset(0)] public uint pointerId;
        [FieldOffset(4)] public Vector2 position;
        [FieldOffset(12)] public Vector2 delta;
        [FieldOffset(20)] public float pressure;
        [FieldOffset(24)] public Vector2 radius;
        [FieldOffset(32)] public ushort buttons;
        [FieldOffset(34)] public ushort displayIndex;
    }

    [StructLayout(LayoutKind.Explicit, Size = 616)]
    internal unsafe struct TouchscreenState : IInputStateTypeInfo
    {
        public const int MaxTouches = 10;
        public static FourCC Format => new FourCC('T', 'S', 'C', 'R');
        public FourCC format => Format;
        [FieldOffset(0)] public fixed byte primaryTouchData[56];
        [FieldOffset(56)] public fixed byte touchData[56 * MaxTouches];
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct JoystickState : IInputStateTypeInfo
    {
        public static FourCC Format => new FourCC('J', 'O', 'Y');
        public FourCC format => Format;
        public int buttons;
        public Vector2 stick;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct AccelerometerState : IInputStateTypeInfo
    {
        public static FourCC Format => new FourCC('A', 'C', 'C', 'L');
        public FourCC format => Format;
        public Vector3 acceleration;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct AttitudeState : IInputStateTypeInfo
    {
        public static FourCC Format => new FourCC('A', 'T', 'T', 'D');
        public FourCC format => Format;
        public Quaternion attitude;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct LinearAccelerationState : IInputStateTypeInfo
    {
        public static FourCC Format => new FourCC('L', 'A', 'A', 'C');
        public FourCC format => Format;
        public Vector3 acceleration;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct GravityState : IInputStateTypeInfo
    {
        public static FourCC Format => new FourCC('G', 'R', 'A', 'V');
        public FourCC format => Format;
        public Vector3 gravity;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct GyroscopeState : IInputStateTypeInfo
    {
        public static FourCC Format => new FourCC('G', 'Y', 'R', 'O');
        public FourCC format => Format;
        public Vector3 angularVelocity;
    }
}

namespace UnityEngine.InputSystem.Android.LowLevel
{
    internal enum AndroidInputSource { Unknown = 0 }
    internal enum AndroidSensorType { None = 0 }
    internal unsafe struct AndroidSensorState : global::UnityEngine.InputSystem.LowLevel.IInputStateTypeInfo
    {
        public FourCC format => new FourCC('A', 'S', 'N', 'S');
        public fixed float data[16];
    }
}

namespace UnityEngine.InputSystem.DualShock.LowLevel
{
    [StructLayout(LayoutKind.Explicit, Size = 32)]
    internal struct DualShock3HIDInputReport : global::UnityEngine.InputSystem.LowLevel.IInputStateTypeInfo
    {
        public FourCC format => new FourCC('H', 'I', 'D');
    }

    [StructLayout(LayoutKind.Explicit, Size = 32)]
    internal struct DualShock4HIDInputReport : global::UnityEngine.InputSystem.LowLevel.IInputStateTypeInfo
    {
        public FourCC format => new FourCC('H', 'I', 'D');
    }
}

namespace UnityEngine.InputSystem.Switch.LowLevel
{
    [StructLayout(LayoutKind.Explicit, Size = 32)]
    internal struct SwitchProControllerHIDInputState : global::UnityEngine.InputSystem.LowLevel.IInputStateTypeInfo
    {
        public FourCC format => new FourCC('H', 'I', 'D');
    }
}

namespace UnityEngine.InputSystem.OSX.LowLevel
{
    [StructLayout(LayoutKind.Explicit, Size = 32)]
    internal struct NimbusPlusHIDInputReport : global::UnityEngine.InputSystem.LowLevel.IInputStateTypeInfo
    {
        public FourCC format => new FourCC('H', 'I', 'D');
    }
}

namespace UnityEngine.InputSystem.Linux
{
    internal enum JoystickFeatureType { Axis = 1, Button = 3, Hat = 4 }
}

namespace UnityEngine.InputSystem.WebGL.LowLevel
{
    [StructLayout(LayoutKind.Explicit, Size = 32)]
    internal struct WebGLGamepadState : global::UnityEngine.InputSystem.LowLevel.IInputStateTypeInfo
    {
        public FourCC format => new FourCC('W', 'G', 'P', 'D');
    }
}

namespace UnityEngine.InputSystem.iOS.LowLevel
{
    [StructLayout(LayoutKind.Explicit, Size = 32)]
    internal struct iOSGameControllerState : global::UnityEngine.InputSystem.LowLevel.IInputStateTypeInfo
    {
        public FourCC format => new FourCC('I', 'G', 'P', 'D');
    }

    [StructLayout(LayoutKind.Explicit, Size = 32)]
    internal struct iOSGameControllerStateSwappedFaceButtons : global::UnityEngine.InputSystem.LowLevel.IInputStateTypeInfo
    {
        public FourCC format => new FourCC('I', 'G', 'P', 'S');
    }

    [StructLayout(LayoutKind.Explicit, Size = 4)]
    internal struct iOSStepCounterState : global::UnityEngine.InputSystem.LowLevel.IInputStateTypeInfo
    {
        public FourCC format => new FourCC('I', 'S', 'T', 'P');
        [FieldOffset(0)] public int stepCounter;
    }
}

namespace UnityEngine.InputSystem.XInput
{
    public unsafe partial class XInputController
    {
        internal enum DeviceType { Gamepad = 0 }
    }
}

#if UNITY_EDITOR
namespace UnityEngine.InputSystem.Editor
{
    internal enum InputSystemComponent { None = 0 }
    internal enum SelectionType { None = 0 }

    internal partial class InputActionsEditorSessionAnalytic
    {
        internal partial struct Data
        {
            internal enum Kind { None = 0 }
        }
    }

    internal partial class InputBuildAnalytic
    {
        internal partial struct InputBuildAnalyticData
        {
            internal enum UpdateMode { ProcessEventsInDynamicUpdate = 1 }
            internal enum BackgroundBehavior { ResetAndDisableNonBackgroundDevices = 0 }
            internal enum EditorInputBehaviorInPlayMode { PointersAndKeyboardsRespectGameViewFocus = 0 }
            internal enum InputActionPropertyDrawerMode { Compact = 0 }
        }
    }

    internal partial class OnScreenStickEditorAnalytic
    {
        internal partial struct Data
        {
            internal enum OnScreenStickBehaviour { RelativePositionWithStaticOrigin = 0 }
        }
    }

    internal partial class VirtualMouseInputEditorAnalytic
    {
        internal partial struct Data
        {
            internal enum CursorMode { SoftwareCursor = 0 }
        }
    }
}
#endif
