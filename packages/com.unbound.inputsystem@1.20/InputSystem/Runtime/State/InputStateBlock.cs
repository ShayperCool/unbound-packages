// Clean-room Unbound Input System implementation.
using System;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem.LowLevel
{
    public unsafe partial struct InputStateBlock
    {
        public const uint AutomaticOffset = 0xFFFFFFFEu;
        public const uint InvalidOffset = 0xFFFFFFFFu;

        public static readonly FourCC FormatInvalid = new FourCC(0);
        public static readonly FourCC FormatBit = new FourCC('B', 'I', 'T');
        public static readonly FourCC FormatSBit = new FourCC('S', 'B', 'I', 'T');
        public static readonly FourCC FormatByte = new FourCC('B', 'Y', 'T', 'E');
        public static readonly FourCC FormatSByte = new FourCC('S', 'B', 'Y', 'T');
        public static readonly FourCC FormatShort = new FourCC('S', 'H', 'R', 'T');
        public static readonly FourCC FormatUShort = new FourCC('U', 'S', 'H', 'T');
        public static readonly FourCC FormatInt = new FourCC('I', 'N', 'T');
        public static readonly FourCC FormatUInt = new FourCC('U', 'I', 'N', 'T');
        public static readonly FourCC FormatLong = new FourCC('L', 'N', 'G');
        public static readonly FourCC FormatULong = new FourCC('U', 'L', 'N', 'G');
        public static readonly FourCC FormatFloat = new FourCC('F', 'L', 'T');
        public static readonly FourCC FormatDouble = new FourCC('D', 'B', 'L');
        public static readonly FourCC FormatVector2 = new FourCC('V', 'E', 'C', '2');
        public static readonly FourCC FormatVector3 = new FourCC('V', 'E', 'C', '3');
        public static readonly FourCC FormatQuaternion = new FourCC('Q', 'U', 'A', 'T');
        public static readonly FourCC FormatVector2Short = new FourCC('V', 'C', '2', 'S');
        public static readonly FourCC FormatVector3Short = new FourCC('V', 'C', '3', 'S');
        public static readonly FourCC FormatVector2Byte = new FourCC('V', 'C', '2', 'B');
        public static readonly FourCC FormatVector3Byte = new FourCC('V', 'C', '3', 'B');
        public static readonly FourCC FormatPose = new FourCC('P', 'o', 's', 'e');
        internal static readonly FourCC FormatBitDelta = new FourCC('B', 'I', 'T', 'M');

        public FourCC format { get; set; }
        public uint byteOffset { get; set; }
        public uint bitOffset { get; set; }
        public uint sizeInBits { get; set; }

        internal uint alignedSizeInBytes => (sizeInBits + 7u) >> 3;
        internal uint effectiveByteOffset => byteOffset + (bitOffset >> 3);
        internal uint effectiveBitOffset => bitOffset & 7u;

        public static int GetSizeOfPrimitiveFormatInBits(FourCC type)
        {
            if (type == FormatBit || type == FormatSBit) return 1;
            if (type == FormatByte || type == FormatSByte) return 8;
            if (type == FormatShort || type == FormatUShort || type == FormatVector2Byte) return 16;
            if (type == FormatVector3Byte) return 24;
            if (type == FormatInt || type == FormatUInt || type == FormatFloat || type == FormatVector2Short) return 32;
            if (type == FormatVector3Short) return 48;
            if (type == FormatLong || type == FormatULong || type == FormatDouble || type == FormatVector2) return 64;
            if (type == FormatVector3) return 96;
            if (type == FormatQuaternion) return 128;
            if (type == FormatPose) return 480;
            return -1;
        }

        public static FourCC GetPrimitiveFormatFromType(Type type)
        {
            if (type == typeof(bool)) return FormatBit;
            if (type == typeof(byte)) return FormatByte;
            if (type == typeof(sbyte)) return FormatSByte;
            if (type == typeof(short)) return FormatShort;
            if (type == typeof(ushort)) return FormatUShort;
            if (type == typeof(int)) return FormatInt;
            if (type == typeof(uint)) return FormatUInt;
            if (type == typeof(long)) return FormatLong;
            if (type == typeof(ulong)) return FormatULong;
            if (type == typeof(float)) return FormatFloat;
            if (type == typeof(double)) return FormatDouble;
            if (type == typeof(Vector2)) return FormatVector2;
            if (type == typeof(Vector3)) return FormatVector3;
            if (type == typeof(Quaternion)) return FormatQuaternion;
            return FormatInvalid;
        }

        internal static uint ReadUIntBits(byte* ptr, uint bitOffset, uint sizeInBits)
        {
            if (sizeInBits == 1)
                return (uint)((ptr[bitOffset >> 3] >> (int)(bitOffset & 7u)) & 1);

            uint value = 0;
            for (uint i = 0; i < sizeInBits && i < 32; i++)
            {
                uint b = bitOffset + i;
                uint bit = (uint)((ptr[b >> 3] >> (int)(b & 7u)) & 1);
                value |= bit << (int)i;
            }
            return value;
        }

        internal static void WriteUIntBits(byte* ptr, uint bitOffset, uint sizeInBits, uint value)
        {
            if (sizeInBits == 1)
            {
                uint byteIdx = bitOffset >> 3;
                byte mask = (byte)(1 << (int)(bitOffset & 7u));
                if ((value & 1u) != 0)
                    ptr[byteIdx] |= mask;
                else
                    ptr[byteIdx] &= (byte)~mask;
                return;
            }

            for (uint i = 0; i < sizeInBits && i < 32; i++)
            {
                uint b = bitOffset + i;
                uint byteIdx = b >> 3;
                byte mask = (byte)(1 << (int)(b & 7u));
                if (((value >> (int)i) & 1u) != 0)
                    ptr[byteIdx] |= mask;
                else
                    ptr[byteIdx] &= (byte)~mask;
            }
        }

        public int ReadInt(void* statePtr)
        {
            if (statePtr == null || sizeInBits == 0)
                return 0;
            byte* p = (byte*)statePtr + byteOffset;
            if (format == FormatBit)
                return (int)ReadUIntBits(p, bitOffset, sizeInBits > 0 ? sizeInBits : 1u);
            if (format == FormatSBit)
            {
                uint bits = sizeInBits > 0 ? sizeInBits : 2u;
                uint raw = ReadUIntBits(p, bitOffset, bits);
                uint signBit = 1u << (int)(bits - 1);
                if ((raw & signBit) != 0)
                    raw |= ~((1u << (int)bits) - 1u);
                return (int)raw;
            }
            if (format == FormatByte) return *p;
            if (format == FormatSByte) return *(sbyte*)p;
            if (format == FormatShort) return *(short*)p;
            if (format == FormatUShort) return *(ushort*)p;
            if (format == FormatInt) return *(int*)p;
            if (format == FormatUInt) return (int)*(uint*)p;
            if (format == FormatFloat) return (int)*(float*)p;
            if (format == FormatDouble) return (int)*(double*)p;
            return 0;
        }

        public void WriteInt(void* statePtr, int value)
        {
            if (statePtr == null || sizeInBits == 0)
                return;
            byte* p = (byte*)statePtr + byteOffset;
            if (format == FormatBit || format == FormatSBit)
            {
                WriteUIntBits(p, bitOffset, sizeInBits > 0 ? sizeInBits : 1u, (uint)value);
                return;
            }
            if (format == FormatByte) { *p = (byte)value; return; }
            if (format == FormatSByte) { *(sbyte*)p = (sbyte)value; return; }
            if (format == FormatShort) { *(short*)p = (short)value; return; }
            if (format == FormatUShort) { *(ushort*)p = (ushort)value; return; }
            if (format == FormatInt) { *(int*)p = value; return; }
            if (format == FormatUInt) { *(uint*)p = (uint)value; return; }
            if (format == FormatFloat) { *(float*)p = value; return; }
            if (format == FormatDouble) { *(double*)p = value; return; }
        }

        public float ReadFloat(void* statePtr)
        {
            if (statePtr == null || sizeInBits == 0)
                return 0f;
            byte* p = (byte*)statePtr + byteOffset;
            if (format == FormatFloat) return *(float*)p;
            if (format == FormatBit)
            {
                uint bits = sizeInBits > 0 ? sizeInBits : 1u;
                uint raw = ReadUIntBits(p, bitOffset, bits);
                if (bits == 1) return raw != 0 ? 1f : 0f;
                if (bits >= 32) return raw / (float)uint.MaxValue;
                return raw / (float)((1u << (int)bits) - 1u);
            }
            if (format == FormatSBit)
            {
                uint bits = sizeInBits > 0 ? sizeInBits : 2u;
                int raw = ReadInt(statePtr);
                if (bits <= 1)
                    return raw != 0 ? -1f : 0f;
                float max = (1 << (int)(bits - 1)) - 1;
                return Mathf.Clamp(raw / max, -1f, 1f);
            }
            if (format == FormatByte) return *p / 255f;
            if (format == FormatSByte) return Mathf.Max(-1f, *(sbyte*)p / 127f);
            if (format == FormatShort) return Mathf.Max(-1f, *(short*)p / 32767f);
            if (format == FormatUShort) return *(ushort*)p / 65535f;
            if (format == FormatInt) return *(int*)p;
            if (format == FormatUInt) return *(uint*)p;
            if (format == FormatDouble) return (float)*(double*)p;
            return 0f;
        }

        public void WriteFloat(void* statePtr, float value)
        {
            if (statePtr == null || sizeInBits == 0)
                return;
            byte* p = (byte*)statePtr + byteOffset;
            if (format == FormatFloat) { *(float*)p = value; return; }
            if (format == FormatBit)
            {
                uint bits = sizeInBits > 0 ? sizeInBits : 1u;
                if (bits == 1)
                    WriteUIntBits(p, bitOffset, 1u, value > 0.5f ? 1u : 0u);
                else if (bits >= 32)
                    WriteUIntBits(p, bitOffset, 32u, (uint)Math.Round(Mathf.Clamp01(value) * (double)uint.MaxValue));
                else
                    WriteUIntBits(p, bitOffset, bits, (uint)Mathf.RoundToInt(Mathf.Clamp01(value) * ((1u << (int)bits) - 1u)));
                return;
            }
            if (format == FormatSBit)
            {
                uint bits = sizeInBits > 0 ? sizeInBits : 2u;
                if (bits <= 1)
                {
                    WriteUIntBits(p, bitOffset, 1u, value < -0.5f ? 1u : 0u);
                    return;
                }
                int max = (1 << (int)(bits - 1)) - 1;
                int min = -(1 << (int)(bits - 1));
                int raw = Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp(value, -1f, 1f) * max), min, max);
                WriteUIntBits(p, bitOffset, bits, (uint)raw);
                return;
            }
            if (format == FormatByte) { *p = (byte)Mathf.RoundToInt(Mathf.Clamp01(value) * 255f); return; }
            if (format == FormatSByte) { *(sbyte*)p = (sbyte)Mathf.RoundToInt(Mathf.Clamp(value, -1f, 1f) * 127f); return; }
            if (format == FormatShort) { *(short*)p = (short)Mathf.RoundToInt(Mathf.Clamp(value, -1f, 1f) * 32767f); return; }
            if (format == FormatUShort) { *(ushort*)p = (ushort)Mathf.RoundToInt(Mathf.Clamp01(value) * 65535f); return; }
            if (format == FormatInt) { *(int*)p = (int)value; return; }
            if (format == FormatUInt) { *(uint*)p = (uint)value; return; }
            if (format == FormatDouble) { *(double*)p = value; return; }
        }

        public double ReadDouble(void* statePtr)
        {
            if (statePtr == null || sizeInBits == 0)
                return 0.0;
            byte* p = (byte*)statePtr + byteOffset;
            if (format == FormatDouble) return *(double*)p;
            return ReadFloat(statePtr);
        }

        public void WriteDouble(void* statePtr, double value)
        {
            if (statePtr == null || sizeInBits == 0)
                return;
            byte* p = (byte*)statePtr + byteOffset;
            if (format == FormatDouble) { *(double*)p = value; return; }
            WriteFloat(statePtr, (float)value);
        }

        public void Write(void* statePtr, PrimitiveValue value)
        {
            if (statePtr == null || sizeInBits == 0)
                return;
            if (format == FormatFloat) WriteFloat(statePtr, value.ToSingle());
            else if (format == FormatDouble) WriteDouble(statePtr, value.ToDouble());
            else WriteInt(statePtr, value.ToInt32());
        }

        public void CopyToFrom(void* toStatePtr, void* fromStatePtr)
        {
            if (toStatePtr == null || fromStatePtr == null || sizeInBits == 0)
                return;
            uint effByte = effectiveByteOffset;
            uint effBit = effectiveBitOffset;
            if (effBit == 0 && (sizeInBits & 7u) == 0)
            {
                UnsafeUtility.MemCpy((byte*)toStatePtr + effByte, (byte*)fromStatePtr + effByte, sizeInBits >> 3);
            }
            else if (sizeInBits <= 32)
            {
                uint val = ReadUIntBits((byte*)fromStatePtr + effByte, effBit, sizeInBits);
                WriteUIntBits((byte*)toStatePtr + effByte, effBit, sizeInBits, val);
            }
            else
            {
                byte* dst = (byte*)toStatePtr + effByte;
                byte* src = (byte*)fromStatePtr + effByte;
                for (uint i = 0; i < sizeInBits; i++)
                {
                    uint b = effBit + i;
                    uint bit = (uint)((src[b >> 3] >> (int)(b & 7u)) & 1);
                    byte mask = (byte)(1 << (int)(b & 7u));
                    if (bit != 0) dst[b >> 3] |= mask;
                    else dst[b >> 3] &= (byte)~mask;
                }
            }
        }
    }
}
