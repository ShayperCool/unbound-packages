// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.Linux
{
    [global::System.Serializable]
    internal partial struct SDLFeatureDescriptor
    {
        public global::UnityEngine.InputSystem.Linux.JoystickFeatureType featureType;
        public int usageHint;
        public int featureSize;
        public int offset;
        public int bit;
        public int min;
        public int max;
    }
}
