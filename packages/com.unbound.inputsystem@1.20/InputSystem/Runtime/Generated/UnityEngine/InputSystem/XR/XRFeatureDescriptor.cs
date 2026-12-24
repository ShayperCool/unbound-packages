// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.XR
{
    [global::System.Serializable]
    public unsafe partial struct XRFeatureDescriptor
    {
        public uint customSize;
        public global::UnityEngine.InputSystem.XR.FeatureType featureType;
        public string name;
        public global::System.Collections.Generic.List<global::UnityEngine.InputSystem.XR.UsageHint> usageHints;
    }
}
