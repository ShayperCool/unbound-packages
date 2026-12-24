// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.XR
{
#if UNITY_INPUT_SYSTEM_ENABLE_XR
    [global::System.Serializable]
    public unsafe partial class XRDeviceDescriptor
    {
        public global::UnityEngine.XR.InputDeviceCharacteristics characteristics;
        public int deviceId;
        public string deviceName;
        public global::System.Collections.Generic.List<global::UnityEngine.InputSystem.XR.XRFeatureDescriptor> inputFeatures;
        public string manufacturer;
        public string serialNumber;
        public XRDeviceDescriptor() { }
        public static global::UnityEngine.InputSystem.XR.XRDeviceDescriptor FromJson(string json) { return default; }
        public string ToJson() { return default; }
    }
#endif
}
