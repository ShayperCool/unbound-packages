// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.LowLevel
{
    [global::System.Serializable]
    internal partial class InputStateBuffers
    {
        public uint sizePerBuffer;
        public uint totalSize;
        [global::System.Serializable]
        internal partial struct DoubleBuffers
        {
            public int deviceCount;
        }
    }
}
