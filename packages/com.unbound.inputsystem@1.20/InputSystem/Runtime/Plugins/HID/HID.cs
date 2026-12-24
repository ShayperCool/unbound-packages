// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.HID
{
    public unsafe partial class HID : global::UnityEngine.InputSystem.InputDevice
    {
        public static global::UnityEngine.InputSystem.Utilities.FourCC QueryHIDParsedReportDescriptorDeviceCommandType { get => default; }
        public static global::UnityEngine.InputSystem.Utilities.FourCC QueryHIDReportDescriptorDeviceCommandType { get => default; }
        public static global::UnityEngine.InputSystem.Utilities.FourCC QueryHIDReportDescriptorSizeDeviceCommandType { get => default; }
        public global::UnityEngine.InputSystem.HID.HID.HIDDeviceDescriptor hidDescriptor { get => default; }
        public HID() { }
        public static string UsagePageToString(global::UnityEngine.InputSystem.HID.HID.UsagePage usagePage) { return default; }
        public static string UsageToString(global::UnityEngine.InputSystem.HID.HID.UsagePage usagePage, int usage) { return default; }
        public enum Button
        {
            Undefined = 0,
            Primary = 1,
            Secondary = 2,
            Tertiary = 3,
        }
        public enum GenericDesktop
        {
            Undefined = 0,
            Pointer = 1,
            Mouse = 2,
            Joystick = 4,
            Gamepad = 5,
            Keyboard = 6,
            Keypad = 7,
            MultiAxisController = 8,
            TabletPCControls = 9,
            AssistiveControl = 10,
            X = 48,
            Y = 49,
            Z = 50,
            Rx = 51,
            Ry = 52,
            Rz = 53,
            Slider = 54,
            Dial = 55,
            Wheel = 56,
            HatSwitch = 57,
            CountedBuffer = 58,
            ByteCount = 59,
            MotionWakeup = 60,
            Start = 61,
            Select = 62,
            Vx = 64,
            Vy = 65,
            Vz = 66,
            Vbrx = 67,
            Vbry = 68,
            Vbrz = 69,
            Vno = 70,
            FeatureNotification = 71,
            ResolutionMultiplier = 72,
            SystemControl = 128,
            SystemPowerDown = 129,
            SystemSleep = 130,
            SystemWakeUp = 131,
            SystemContextMenu = 132,
            SystemMainMenu = 133,
            SystemAppMenu = 134,
            SystemMenuHelp = 135,
            SystemMenuExit = 136,
            SystemMenuSelect = 137,
            SystemMenuRight = 138,
            SystemMenuLeft = 139,
            SystemMenuUp = 140,
            SystemMenuDown = 141,
            SystemColdRestart = 142,
            SystemWarmRestart = 143,
            DpadUp = 144,
            DpadDown = 145,
            DpadRight = 146,
            DpadLeft = 147,
            SystemDock = 160,
            SystemUndock = 161,
            SystemSetup = 162,
            SystemBreak = 163,
            SystemDebuggerBreak = 164,
            ApplicationBreak = 165,
            ApplicationDebuggerBreak = 166,
            SystemSpeakerMute = 167,
            SystemHibernate = 168,
            SystemDisplayInvert = 176,
            SystemDisplayInternal = 177,
            SystemDisplayExternal = 178,
            SystemDisplayBoth = 179,
            SystemDisplayDual = 180,
            SystemDisplayToggleIntExt = 181,
            SystemDisplaySwapPrimarySecondary = 182,
            SystemDisplayLCDAutoScale = 183,
        }
        [global::System.Serializable]
        public unsafe partial struct HIDCollectionDescriptor
        {
            public int childCount;
            public int firstChild;
            public int parent;
            public global::UnityEngine.InputSystem.HID.HID.HIDCollectionType type;
            public int usage;
            public global::UnityEngine.InputSystem.HID.HID.UsagePage usagePage;
        }
        public enum HIDCollectionType
        {
            Physical = 0,
            Application = 1,
            Logical = 2,
            Report = 3,
            NamedArray = 4,
            UsageSwitch = 5,
            UsageModifier = 6,
        }
        [global::System.Serializable]
        public unsafe partial struct HIDDeviceDescriptor
        {
            public global::UnityEngine.InputSystem.HID.HID.HIDCollectionDescriptor[] collections;
            public global::UnityEngine.InputSystem.HID.HID.HIDElementDescriptor[] elements;
            public int featureReportSize;
            public int inputReportSize;
            public int outputReportSize;
            public int productId;
            public int usage;
            public global::UnityEngine.InputSystem.HID.HID.UsagePage usagePage;
            public int vendorId;
            public static global::UnityEngine.InputSystem.HID.HID.HIDDeviceDescriptor FromJson(string json) { return default; }
            public string ToJson() { return default; }
        }
        public unsafe partial struct HIDDeviceDescriptorBuilder
        {
            public int usage;
            public global::UnityEngine.InputSystem.HID.HID.UsagePage usagePage;
            public HIDDeviceDescriptorBuilder(global::UnityEngine.InputSystem.HID.HID.GenericDesktop usage) : this() { }
            public HIDDeviceDescriptorBuilder(global::UnityEngine.InputSystem.HID.HID.UsagePage usagePage, int usage) : this() { }
            public global::UnityEngine.InputSystem.HID.HID.HIDDeviceDescriptorBuilder AddElement(global::UnityEngine.InputSystem.HID.HID.GenericDesktop usage, int sizeInBits) { return default; }
            public global::UnityEngine.InputSystem.HID.HID.HIDDeviceDescriptorBuilder AddElement(global::UnityEngine.InputSystem.HID.HID.UsagePage usagePage, int usage, int sizeInBits) { return default; }
            public global::UnityEngine.InputSystem.HID.HID.HIDDeviceDescriptor Finish() { return default; }
            public global::UnityEngine.InputSystem.HID.HID.HIDDeviceDescriptorBuilder StartReport(global::UnityEngine.InputSystem.HID.HID.HIDReportType reportType, int reportId = 1) { return default; }
            public global::UnityEngine.InputSystem.HID.HID.HIDDeviceDescriptorBuilder WithLogicalMinMax(int min, int max) { return default; }
            public global::UnityEngine.InputSystem.HID.HID.HIDDeviceDescriptorBuilder WithPhysicalMinMax(int min, int max) { return default; }
        }
        [global::System.Serializable]
        public unsafe partial struct HIDElementDescriptor
        {
            public int collectionIndex;
            public global::UnityEngine.InputSystem.HID.HID.HIDElementFlags flags;
            public int logicalMax;
            public int logicalMin;
            public int physicalMax;
            public int physicalMin;
            public int reportId;
            public int reportOffsetInBits;
            public int reportSizeInBits;
            public global::UnityEngine.InputSystem.HID.HID.HIDReportType reportType;
            public int unit;
            public int unitExponent;
            public int usage;
            [global::System.NonSerialized]
            public int? usageMax;
            [global::System.NonSerialized]
            public int? usageMin;
            public global::UnityEngine.InputSystem.HID.HID.UsagePage usagePage;
            public bool hasNullState { get => default; }
            public bool hasPreferredState { get => default; }
            public bool isArray { get => default; }
            public bool isConstant { get => default; }
            public bool isNonLinear { get => default; }
            public bool isRelative { get => default; }
            public bool isWrapping { get => default; }
            public bool Is(global::UnityEngine.InputSystem.HID.HID.UsagePage usagePage, int usage) { return default; }
        }
        [global::System.Flags]
        public enum HIDElementFlags
        {
            Constant = 1,
            Variable = 2,
            Relative = 4,
            Wrap = 8,
            NonLinear = 16,
            NoPreferred = 32,
            NullState = 64,
            Volatile = 128,
            BufferedBytes = 256,
        }
        [global::System.Serializable]
        internal partial class HIDLayoutBuilder
        {
            public string displayName;
            public global::UnityEngine.InputSystem.HID.HID.HIDDeviceDescriptor hidDescriptor;
            public string parentLayout;
        }
        public enum HIDReportType
        {
            Unknown = 0,
            Input = 1,
            Output = 2,
            Feature = 3,
        }
        public enum Simulation
        {
            Undefined = 0,
            FlightSimulationDevice = 1,
            AutomobileSimulationDevice = 2,
            TankSimulationDevice = 3,
            SpaceshipSimulationDevice = 4,
            SubmarineSimulationDevice = 5,
            SailingSimulationDevice = 6,
            MotorcycleSimulationDevice = 7,
            SportsSimulationDevice = 8,
            AirplaneSimulationDevice = 9,
            HelicopterSimulationDevice = 10,
            MagicCarpetSimulationDevice = 11,
            BicylcleSimulationDevice = 12,
            FlightControlStick = 32,
            FlightStick = 33,
            CyclicControl = 34,
            CyclicTrim = 35,
            FlightYoke = 36,
            TrackControl = 37,
            Aileron = 176,
            AileronTrim = 177,
            AntiTorqueControl = 178,
            AutopilotEnable = 179,
            ChaffRelease = 180,
            CollectiveControl = 181,
            DiveBreak = 182,
            ElectronicCountermeasures = 183,
            Elevator = 184,
            ElevatorTrim = 185,
            Rudder = 186,
            Throttle = 187,
            FlightCommunications = 188,
            FlareRelease = 189,
            LandingGear = 190,
            ToeBreak = 191,
            Trigger = 192,
            WeaponsArm = 193,
            WeaponsSelect = 194,
            WingFlaps = 195,
            Accelerator = 196,
            Brake = 197,
            Clutch = 198,
            Shifter = 199,
            Steering = 200,
            TurretDirection = 201,
            BarrelElevation = 202,
            DivePlane = 203,
            Ballast = 204,
            BicycleCrank = 205,
            HandleBars = 206,
            FrontBrake = 207,
            RearBrake = 208,
        }
        public enum UsagePage
        {
            Undefined = 0,
            GenericDesktop = 1,
            Simulation = 2,
            VRControls = 3,
            SportControls = 4,
            GameControls = 5,
            GenericDeviceControls = 6,
            Keyboard = 7,
            LEDs = 8,
            Button = 9,
            Ordinal = 10,
            Telephony = 11,
            Consumer = 12,
            Digitizer = 13,
            PID = 15,
            Unicode = 16,
            AlphanumericDisplay = 20,
            MedicalInstruments = 64,
            Monitor = 128,
            Power = 132,
            BarCodeScanner = 140,
            MagneticStripeReader = 142,
            Camera = 144,
            Arcade = 145,
            VendorDefined = 65280,
        }
    }
}
