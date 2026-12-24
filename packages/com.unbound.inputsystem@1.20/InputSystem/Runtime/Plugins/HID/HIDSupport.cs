// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.HID
{
    public static unsafe partial class HIDSupport
    {
        public static global::UnityEngine.InputSystem.Utilities.ReadOnlyArray<global::UnityEngine.InputSystem.HID.HIDSupport.HIDPageUsage> supportedHIDUsages { get => default; set { } }
        public unsafe partial struct HIDPageUsage
        {
            public global::UnityEngine.InputSystem.HID.HID.UsagePage page;
            public int usage;
            public HIDPageUsage(global::UnityEngine.InputSystem.HID.HID.GenericDesktop usage) : this() { }
            public HIDPageUsage(global::UnityEngine.InputSystem.HID.HID.UsagePage page, int usage) : this() { }
        }
    }
}
