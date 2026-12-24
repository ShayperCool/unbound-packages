// Clean-room Unbound Input System implementation.
using System.Runtime.InteropServices;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem.LowLevel
{
    [System.Flags]
    internal enum TouchFlags : byte
    {
        IndirectTouch = 1 << 0,
        PrimaryTouch = 1 << 3,
        TapPress = 1 << 4,
        TapRelease = 1 << 5,
        OrphanedPrimaryTouch = 1 << 6,
        BeganInSameFrame = 1 << 7,
    }

    [StructLayout(LayoutKind.Explicit, Size = 56)]
    public unsafe partial struct TouchState : IInputStateTypeInfo
    {
        public static FourCC Format => new FourCC('T', 'O', 'U', 'C');
        public FourCC format => Format;

        [FieldOffset(0)] public int touchId;
        [FieldOffset(4)] public Vector2 position;
        [FieldOffset(12)] public Vector2 delta;
        [FieldOffset(20)] public float pressure;
        [FieldOffset(24)] public Vector2 radius;
        [FieldOffset(32)] public byte phaseId;
        [FieldOffset(33)] public byte tapCount;
        [FieldOffset(34)] public byte displayIndex;
        [FieldOffset(35)] public byte flags;
        [FieldOffset(36)] internal uint updateStepCount;
        [FieldOffset(40)] public double startTime;
        [FieldOffset(48)] public Vector2 startPosition;

        public TouchPhase phase
        {
            get => (TouchPhase)phaseId;
            set => phaseId = (byte)value;
        }

        public bool isNoneEndedOrCanceled =>
            phase == TouchPhase.None || phase == TouchPhase.Ended || phase == TouchPhase.Canceled;

        public bool isInProgress =>
            phase == TouchPhase.Began || phase == TouchPhase.Moved || phase == TouchPhase.Stationary;

        public bool isPrimaryTouch
        {
            get => (flags & (byte)TouchFlags.PrimaryTouch) != 0;
            set
            {
                if (value) flags |= (byte)TouchFlags.PrimaryTouch;
                else flags &= (byte)~TouchFlags.PrimaryTouch;
            }
        }

        public bool isTap
        {
            get => (flags & (byte)TouchFlags.TapRelease) != 0;
            set
            {
                if (value) flags |= (byte)TouchFlags.TapRelease;
                else flags &= (byte)~TouchFlags.TapRelease;
            }
        }

        public bool isIndirectTouch
        {
            get => (flags & (byte)TouchFlags.IndirectTouch) != 0;
            set
            {
                if (value) flags |= (byte)TouchFlags.IndirectTouch;
                else flags &= (byte)~TouchFlags.IndirectTouch;
            }
        }

        public override string ToString() => $"{{id={touchId} phase={phase} pos={position} delta={delta}}}";
    }
}
