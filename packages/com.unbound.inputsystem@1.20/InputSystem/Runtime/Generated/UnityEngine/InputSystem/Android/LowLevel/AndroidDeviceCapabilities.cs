// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.Android.LowLevel
{
    [global::System.Serializable]
    internal partial struct AndroidDeviceCapabilities
    {
        public string deviceDescriptor;
        public int productId;
        public int vendorId;
        public bool isVirtual;
        public global::UnityEngine.InputSystem.Android.LowLevel.AndroidAxis[] motionAxes;
        public global::UnityEngine.InputSystem.Android.LowLevel.AndroidInputSource inputSources;
        public int vibratorCount;
    }
}
