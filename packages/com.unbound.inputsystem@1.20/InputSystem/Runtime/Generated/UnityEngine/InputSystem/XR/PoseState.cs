// Clean-room Unbound Input System implementation.
using System.Runtime.InteropServices;
using UnityEngine.InputSystem.Utilities;
#if UNITY_INPUT_SYSTEM_ENABLE_XR
using UnityEngine.XR;
#endif

namespace UnityEngine.InputSystem.XR
{
    [StructLayout(LayoutKind.Explicit, Size = 60)]
    public unsafe partial struct PoseState : LowLevel.IInputStateTypeInfo
    {
        public static FourCC Format => new FourCC('P', 'o', 's', 'e');
        public FourCC format => Format;

        [FieldOffset(0)] public bool isTracked;
#if UNITY_INPUT_SYSTEM_ENABLE_XR
        [FieldOffset(4)] public InputTrackingState trackingState;
#else
        [FieldOffset(4)] public uint trackingState;
#endif
        [FieldOffset(8)] public Vector3 position;
        [FieldOffset(20)] public Quaternion rotation;
        [FieldOffset(36)] public Vector3 velocity;
        [FieldOffset(48)] public Vector3 angularVelocity;

#if UNITY_INPUT_SYSTEM_ENABLE_XR
        public PoseState(bool isTracked, InputTrackingState trackingState, Vector3 position, Quaternion rotation, Vector3 velocity, Vector3 angularVelocity)
        {
            this.isTracked = isTracked;
            this.trackingState = trackingState;
            this.position = position;
            this.rotation = rotation;
            this.velocity = velocity;
            this.angularVelocity = angularVelocity;
        }
#endif
    }
}
