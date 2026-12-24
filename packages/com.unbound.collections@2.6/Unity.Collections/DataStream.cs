using System;
using System.Runtime.CompilerServices;
using Unity.Collections.LowLevel.Unsafe;

namespace Unity.Collections
{
    public unsafe struct StreamCompressionModel
    {
        private const int BucketCount = 16;

        internal fixed uint BucketOffsets[BucketCount];
        internal fixed byte BucketSizes[BucketCount];

        private static StreamCompressionModel CreateDefault()
        {
            var m = default(StreamCompressionModel);
            // Compact 16-bucket variable-bit encoding covering full 32-bit uint range
            byte* sizes = stackalloc byte[BucketCount] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 10, 12, 16, 20, 24, 28, 32 };
            uint offset = 0;
            for (int i = 0; i < BucketCount; i++)
            {
                m.BucketSizes[i] = sizes[i];
                m.BucketOffsets[i] = offset;
                if (sizes[i] < 32)
                    offset += 1u << sizes[i];
            }
            return m;
        }

        public static StreamCompressionModel Default => CreateDefault();

        public readonly int CalculateBucket(uint value)
        {
            if (value == 0) return 0;
            int bits = 32 - BitMath.LeadingZeroCount(value);
            if (bits <= 8) return bits;
            if (bits <= 10) return 9;
            if (bits <= 12) return 10;
            if (bits <= 16) return 11;
            if (bits <= 20) return 12;
            if (bits <= 24) return 13;
            if (bits <= 28) return 14;
            return 15;
        }

        public readonly int GetCompressedSizeInBits(uint value)
        {
            int bucket = CalculateBucket(value);
            return 4 + BucketSizes[bucket];
        }

        internal readonly int GetBucketBitSize(int bucket) => BucketSizes[bucket];
    }

    public unsafe struct DataStreamWriter
    {
        [NativeDisableUnsafePtrRestriction]
        internal byte* m_Buffer;
        internal int m_Length;
        internal int m_Capacity;
        internal ulong m_BitBuffer;
        internal int m_BitIndex;
        internal int m_FailedWrites;
        public IntPtr m_SendHandleData;

        public static bool IsLittleEndian => BitConverter.IsLittleEndian;
        public bool IsCreated => m_Buffer != null;
        public bool HasFailedWrites => m_FailedWrites > 0;
        public int Capacity => m_Capacity;
        public int Length => m_Length + ((m_BitIndex + 7) >> 3);
        public int LengthInBits => m_Length * 8 + m_BitIndex;

        public DataStreamWriter(int length, AllocatorManager.AllocatorHandle allocator)
        {
            m_Buffer = (byte*)AllocatorManager.Allocate(allocator, 1, 1, length);
            m_Length = 0;
            m_Capacity = length;
            m_BitBuffer = 0;
            m_BitIndex = 0;
            m_FailedWrites = 0;
            m_SendHandleData = IntPtr.Zero;
        }

        public DataStreamWriter(NativeArray<byte> data)
        {
            m_Buffer = (byte*)data.GetUnsafePtr();
            m_Length = 0;
            m_Capacity = data.Length;
            m_BitBuffer = 0;
            m_BitIndex = 0;
            m_FailedWrites = 0;
            m_SendHandleData = IntPtr.Zero;
        }

        public DataStreamWriter(byte* data, int length)
        {
            m_Buffer = data;
            m_Length = 0;
            m_Capacity = length;
            m_BitBuffer = 0;
            m_BitIndex = 0;
            m_FailedWrites = 0;
            m_SendHandleData = IntPtr.Zero;
        }

        public NativeArray<byte> AsNativeArray()
        {
            Flush();
            return CollectionHelper.ConvertExistingDataToNativeArray<byte>(m_Buffer, Length, AllocatorManager.None);
        }

        public void Clear()
        {
            m_Length = 0;
            m_BitBuffer = 0;
            m_BitIndex = 0;
            m_FailedWrites = 0;
        }

        public void Flush()
        {
            while (m_BitIndex > 0)
            {
                if (m_Length < m_Capacity)
                    m_Buffer[m_Length++] = (byte)(m_BitBuffer & 0xFFuL);
                else
                    m_FailedWrites++;
                m_BitBuffer >>= 8;
                m_BitIndex = Math.Max(0, m_BitIndex - 8);
            }
        }

        private void FlushFullBytes()
        {
            while (m_BitIndex >= 8)
            {
                if (m_Length < m_Capacity)
                    m_Buffer[m_Length++] = (byte)(m_BitBuffer & 0xFFuL);
                else
                    m_FailedWrites++;
                m_BitBuffer >>= 8;
                m_BitIndex -= 8;
            }
        }

        public bool WriteRawBits(uint value, int numbits)
        {
            if (numbits <= 0) return true;
            if ((long)LengthInBits + numbits > (long)m_Capacity * 8L)
            {
                m_FailedWrites++;
                return false;
            }
            ulong mask = numbits >= 32 ? 0xFFFFFFFFuL : ((1uL << numbits) - 1uL);
            m_BitBuffer |= ((ulong)value & mask) << m_BitIndex;
            m_BitIndex += numbits;
            FlushFullBytes();
            return true;
        }

        internal bool WriteBytesInternal(byte* data, int bytes)
        {
            Flush();
            if (bytes < 0 || (long)m_Length + bytes > m_Capacity)
            {
                m_FailedWrites++;
                return false;
            }
            if (bytes > 0)
                UnsafeUtility.MemCpy(m_Buffer + m_Length, data, bytes);
            m_Length += bytes;
            return true;
        }

        public bool WriteBytes(NativeArray<byte> value) => WriteBytesInternal((byte*)value.GetUnsafeReadOnlyPtr(), value.Length);

        public bool WriteBytes(Span<byte> value)
        {
            fixed (byte* p = value)
                return WriteBytesInternal(p, value.Length);
        }

        public bool WriteByte(byte value) => WriteBytesInternal(&value, 1);
        public bool WriteShort(short value) => WriteBytesInternal((byte*)&value, 2);
        public bool WriteUShort(ushort value) => WriteBytesInternal((byte*)&value, 2);
        public bool WriteInt(int value) => WriteBytesInternal((byte*)&value, 4);
        public bool WriteUInt(uint value) => WriteBytesInternal((byte*)&value, 4);
        public bool WriteLong(long value) => WriteBytesInternal((byte*)&value, 8);
        public bool WriteULong(ulong value) => WriteBytesInternal((byte*)&value, 8);
        public bool WriteFloat(float value) => WriteBytesInternal((byte*)&value, 4);
        public bool WriteDouble(double value) => WriteBytesInternal((byte*)&value, 8);

        public bool WriteShortNetworkByteOrder(short value) => WriteShort(IsLittleEndian ? BitMath.Swap16(value) : value);
        public bool WriteUShortNetworkByteOrder(ushort value) => WriteUShort(IsLittleEndian ? BitMath.Swap16(value) : value);
        public bool WriteIntNetworkByteOrder(int value) => WriteInt(IsLittleEndian ? BitMath.Swap32(value) : value);
        public bool WriteUIntNetworkByteOrder(uint value) => WriteUInt(IsLittleEndian ? BitMath.Swap32(value) : value);

        private bool WriteFixedStringBytes(byte* ptr, ushort len)
        {
            Flush();
            if ((long)m_Length + 2L + len > m_Capacity)
            {
                m_FailedWrites++;
                return false;
            }
            if (!WriteUShort(len)) return false;
            return WriteBytesInternal(ptr, len);
        }

        public bool WriteFixedString32(FixedString32Bytes str) => WriteFixedStringBytes(str.GetUnsafePtr(), (ushort)str.Length);
        public bool WriteFixedString64(FixedString64Bytes str) => WriteFixedStringBytes(str.GetUnsafePtr(), (ushort)str.Length);
        public bool WriteFixedString128(FixedString128Bytes str) => WriteFixedStringBytes(str.GetUnsafePtr(), (ushort)str.Length);
        public bool WriteFixedString512(FixedString512Bytes str) => WriteFixedStringBytes(str.GetUnsafePtr(), (ushort)str.Length);
        public bool WriteFixedString4096(FixedString4096Bytes str) => WriteFixedStringBytes(str.GetUnsafePtr(), (ushort)str.Length);

        public bool WritePackedUInt(uint value, in StreamCompressionModel model)
        {
            int bucket = model.CalculateBucket(value);
            int bits = model.GetBucketBitSize(bucket);
            if ((long)LengthInBits + 4L + bits > (long)m_Capacity * 8L)
            {
                m_FailedWrites++;
                return false;
            }
            if (!WriteRawBits((uint)bucket, 4)) return false;
            return bits == 0 || WriteRawBits(value, bits);
        }

        public bool WritePackedInt(int value, in StreamCompressionModel model)
        {
            uint zigzag = (uint)((value << 1) ^ (value >> 31));
            return WritePackedUInt(zigzag, in model);
        }

        public bool WritePackedULong(ulong value, in StreamCompressionModel model)
        {
            uint lo = (uint)value;
            uint hi = (uint)(value >> 32);
            long totalBits = (long)model.GetCompressedSizeInBits(lo) + model.GetCompressedSizeInBits(hi);
            if ((long)LengthInBits + totalBits > (long)m_Capacity * 8L)
            {
                m_FailedWrites++;
                return false;
            }
            if (!WritePackedUInt(lo, in model)) return false;
            return WritePackedUInt(hi, in model);
        }

        public bool WritePackedLong(long value, in StreamCompressionModel model)
        {
            ulong zigzag = (ulong)((value << 1) ^ (value >> 63));
            return WritePackedULong(zigzag, in model);
        }

        public bool WritePackedFloat(float value, in StreamCompressionModel model)
            => WritePackedUInt(*(uint*)&value, in model);

        public bool WritePackedDouble(double value, in StreamCompressionModel model)
            => WritePackedULong(*(ulong*)&value, in model);

        public bool WritePackedUIntDelta(uint value, uint baseline, in StreamCompressionModel model)
            => WritePackedInt((int)(value - baseline), in model);

        public bool WritePackedIntDelta(int value, int baseline, in StreamCompressionModel model)
            => WritePackedInt(value - baseline, in model);

        public bool WritePackedULongDelta(ulong value, ulong baseline, in StreamCompressionModel model)
            => WritePackedLong((long)(value - baseline), in model);

        public bool WritePackedLongDelta(long value, long baseline, in StreamCompressionModel model)
            => WritePackedLong(value - baseline, in model);

        public bool WritePackedFloatDelta(float value, float baseline, in StreamCompressionModel model)
        {
            uint a = *(uint*)&value;
            uint b = *(uint*)&baseline;
            return WritePackedUInt(a ^ b, in model);
        }

        public bool WritePackedDoubleDelta(double value, double baseline, in StreamCompressionModel model)
        {
            ulong a = *(ulong*)&value;
            ulong b = *(ulong*)&baseline;
            return WritePackedULong(a ^ b, in model);
        }

        private bool WritePackedFixedStringDeltaCore(byte* ptr, int len, byte* basePtr, int baseLen, in StreamCompressionModel model)
        {
            if (!WritePackedIntDelta(len, baseLen, in model)) return false;
            for (int i = 0; i < len; i++)
            {
                byte baseB = i < baseLen ? basePtr[i] : (byte)0;
                if (!WritePackedIntDelta(ptr[i], baseB, in model)) return false;
            }
            return true;
        }

        public bool WritePackedFixedString32Delta(FixedString32Bytes str, FixedString32Bytes baseline, in StreamCompressionModel model)
            => WritePackedFixedStringDeltaCore(str.GetUnsafePtr(), str.Length, baseline.GetUnsafePtr(), baseline.Length, in model);
        public bool WritePackedFixedString64Delta(FixedString64Bytes str, FixedString64Bytes baseline, in StreamCompressionModel model)
            => WritePackedFixedStringDeltaCore(str.GetUnsafePtr(), str.Length, baseline.GetUnsafePtr(), baseline.Length, in model);
        public bool WritePackedFixedString128Delta(FixedString128Bytes str, FixedString128Bytes baseline, in StreamCompressionModel model)
            => WritePackedFixedStringDeltaCore(str.GetUnsafePtr(), str.Length, baseline.GetUnsafePtr(), baseline.Length, in model);
        public bool WritePackedFixedString512Delta(FixedString512Bytes str, FixedString512Bytes baseline, in StreamCompressionModel model)
            => WritePackedFixedStringDeltaCore(str.GetUnsafePtr(), str.Length, baseline.GetUnsafePtr(), baseline.Length, in model);
        public bool WritePackedFixedString4096Delta(FixedString4096Bytes str, FixedString4096Bytes baseline, in StreamCompressionModel model)
            => WritePackedFixedStringDeltaCore(str.GetUnsafePtr(), str.Length, baseline.GetUnsafePtr(), baseline.Length, in model);
    }

    public unsafe struct DataStreamReader
    {
        [NativeDisableUnsafePtrRestriction]
        internal byte* m_BufferPtr;
        internal int m_Length;
        internal int m_ReadByteIndex;
        internal ulong m_BitBuffer;
        internal int m_BitIndex;
        internal int m_FailedReads;

        public static bool IsLittleEndian => BitConverter.IsLittleEndian;
        public bool IsCreated => m_BufferPtr != null;
        public bool HasFailedReads => m_FailedReads > 0;
        public int Length => m_Length;

        public DataStreamReader(NativeArray<byte> array)
        {
            m_BufferPtr = (byte*)array.GetUnsafeReadOnlyPtr();
            m_Length = array.Length;
            m_ReadByteIndex = 0;
            m_BitBuffer = 0;
            m_BitIndex = 0;
            m_FailedReads = 0;
        }

        public int GetBytesRead() => m_ReadByteIndex - (m_BitIndex >> 3);
        public int GetBitsRead() => m_ReadByteIndex * 8 - m_BitIndex;

        public void SeekSet(int pos)
        {
            m_ReadByteIndex = pos < 0 ? 0 : (pos > m_Length ? m_Length : pos);
            m_BitBuffer = 0;
            m_BitIndex = 0;
        }

        public void Flush()
        {
            int unusedFullBytes = m_BitIndex >> 3;
            m_ReadByteIndex -= unusedFullBytes;
            m_BitBuffer = 0;
            m_BitIndex = 0;
        }

        public uint ReadRawBits(int numbits)
        {
            if (numbits <= 0) return 0u;
            while (m_BitIndex < numbits)
            {
                if (m_ReadByteIndex < m_Length)
                {
                    m_BitBuffer |= (ulong)m_BufferPtr[m_ReadByteIndex++] << m_BitIndex;
                    m_BitIndex += 8;
                }
                else
                {
                    m_FailedReads++;
                    return 0u;
                }
            }
            ulong mask = numbits >= 32 ? 0xFFFFFFFFuL : ((1uL << numbits) - 1uL);
            uint val = (uint)(m_BitBuffer & mask);
            m_BitBuffer >>= numbits;
            m_BitIndex -= numbits;
            return val;
        }

        internal void ReadBytesInternal(byte* dst, int length)
        {
            Flush();
            if (m_ReadByteIndex + length > m_Length)
            {
                m_FailedReads++;
                if (length > 0) UnsafeUtility.MemClear(dst, length);
                return;
            }
            if (length > 0)
                UnsafeUtility.MemCpy(dst, m_BufferPtr + m_ReadByteIndex, length);
            m_ReadByteIndex += length;
        }

        public void ReadBytes(NativeArray<byte> array) => ReadBytesInternal((byte*)array.GetUnsafePtr(), array.Length);

        public void ReadBytes(Span<byte> span)
        {
            fixed (byte* p = span)
                ReadBytesInternal(p, span.Length);
        }

        public byte ReadByte() { byte v = 0; ReadBytesInternal(&v, 1); return v; }
        public short ReadShort() { short v = 0; ReadBytesInternal((byte*)&v, 2); return v; }
        public ushort ReadUShort() { ushort v = 0; ReadBytesInternal((byte*)&v, 2); return v; }
        public int ReadInt() { int v = 0; ReadBytesInternal((byte*)&v, 4); return v; }
        public uint ReadUInt() { uint v = 0; ReadBytesInternal((byte*)&v, 4); return v; }
        public long ReadLong() { long v = 0; ReadBytesInternal((byte*)&v, 8); return v; }
        public ulong ReadULong() { ulong v = 0; ReadBytesInternal((byte*)&v, 8); return v; }
        public float ReadFloat() { float v = 0; ReadBytesInternal((byte*)&v, 4); return v; }
        public double ReadDouble() { double v = 0; ReadBytesInternal((byte*)&v, 8); return v; }

        public short ReadShortNetworkByteOrder() { short v = ReadShort(); return IsLittleEndian ? BitMath.Swap16(v) : v; }
        public ushort ReadUShortNetworkByteOrder() { ushort v = ReadUShort(); return IsLittleEndian ? BitMath.Swap16(v) : v; }
        public int ReadIntNetworkByteOrder() { int v = ReadInt(); return IsLittleEndian ? BitMath.Swap32(v) : v; }
        public uint ReadUIntNetworkByteOrder() { uint v = ReadUInt(); return IsLittleEndian ? BitMath.Swap32(v) : v; }

        internal ushort ReadFixedStringCore(byte* dst, int maxLen, bool nullTerminate)
        {
            int prevFailed = m_FailedReads;
            ushort len = ReadUShort();
            if (m_FailedReads != prevFailed)
                return 0;
            if (len > maxLen || (long)m_ReadByteIndex + len > m_Length)
            {
                m_FailedReads++;
                return 0;
            }
            if (len > 0)
                UnsafeUtility.MemCpy(dst, m_BufferPtr + m_ReadByteIndex, len);
            m_ReadByteIndex += len;
            if (nullTerminate)
                dst[len] = 0;
            return len;
        }

        public ushort ReadFixedString(NativeArray<byte> array) => ReadFixedStringCore((byte*)array.GetUnsafePtr(), array.Length, nullTerminate: false);

        public FixedString32Bytes ReadFixedString32() { var s = default(FixedString32Bytes); s.Length = ReadFixedStringCore(s.GetUnsafePtr(), FixedString32Bytes.UTF8MaxLengthInBytes, nullTerminate: true); return s; }
        public FixedString64Bytes ReadFixedString64() { var s = default(FixedString64Bytes); s.Length = ReadFixedStringCore(s.GetUnsafePtr(), FixedString64Bytes.UTF8MaxLengthInBytes, nullTerminate: true); return s; }
        public FixedString128Bytes ReadFixedString128() { var s = default(FixedString128Bytes); s.Length = ReadFixedStringCore(s.GetUnsafePtr(), FixedString128Bytes.UTF8MaxLengthInBytes, nullTerminate: true); return s; }
        public FixedString512Bytes ReadFixedString512() { var s = default(FixedString512Bytes); s.Length = ReadFixedStringCore(s.GetUnsafePtr(), FixedString512Bytes.UTF8MaxLengthInBytes, nullTerminate: true); return s; }
        public FixedString4096Bytes ReadFixedString4096() { var s = default(FixedString4096Bytes); s.Length = ReadFixedStringCore(s.GetUnsafePtr(), FixedString4096Bytes.UTF8MaxLengthInBytes, nullTerminate: true); return s; }

        public uint ReadPackedUInt(in StreamCompressionModel model)
        {
            int bucket = (int)ReadRawBits(4);
            int bits = model.GetBucketBitSize(bucket);
            return bits == 0 ? 0u : ReadRawBits(bits);
        }

        public int ReadPackedInt(in StreamCompressionModel model)
        {
            uint z = ReadPackedUInt(in model);
            return (int)((z >> 1) ^ (uint)-(int)(z & 1u));
        }

        public ulong ReadPackedULong(in StreamCompressionModel model)
        {
            ulong lo = ReadPackedUInt(in model);
            ulong hi = ReadPackedUInt(in model);
            return lo | (hi << 32);
        }

        public long ReadPackedLong(in StreamCompressionModel model)
        {
            ulong z = ReadPackedULong(in model);
            return (long)((z >> 1) ^ (ulong)-(long)(z & 1uL));
        }

        public float ReadPackedFloat(in StreamCompressionModel model)
        {
            uint bits = ReadPackedUInt(in model);
            return *(float*)&bits;
        }

        public double ReadPackedDouble(in StreamCompressionModel model)
        {
            ulong bits = ReadPackedULong(in model);
            return *(double*)&bits;
        }

        public uint ReadPackedUIntDelta(uint baseline, in StreamCompressionModel model)
            => baseline + (uint)ReadPackedInt(in model);

        public int ReadPackedIntDelta(int baseline, in StreamCompressionModel model)
            => baseline + ReadPackedInt(in model);

        public ulong ReadPackedULongDelta(ulong baseline, in StreamCompressionModel model)
            => baseline + (ulong)ReadPackedLong(in model);

        public long ReadPackedLongDelta(long baseline, in StreamCompressionModel model)
            => baseline + ReadPackedLong(in model);

        public float ReadPackedFloatDelta(float baseline, in StreamCompressionModel model)
        {
            uint b = *(uint*)&baseline;
            uint v = ReadPackedUInt(in model) ^ b;
            return *(float*)&v;
        }

        public double ReadPackedDoubleDelta(double baseline, in StreamCompressionModel model)
        {
            ulong b = *(ulong*)&baseline;
            ulong v = ReadPackedULong(in model) ^ b;
            return *(double*)&v;
        }

        internal ushort ReadPackedFixedStringDeltaCore(byte* dst, int maxLen, byte* baseData, int baseLen, in StreamCompressionModel model, bool nullTerminate)
        {
            int prevFailed = m_FailedReads;
            int len = ReadPackedIntDelta(baseLen, in model);
            if (m_FailedReads != prevFailed)
                return 0;
            if (len < 0 || len > maxLen)
            {
                m_FailedReads++;
                return 0;
            }
            for (int i = 0; i < len; i++)
            {
                byte baseB = i < baseLen ? baseData[i] : (byte)0;
                dst[i] = (byte)ReadPackedIntDelta(baseB, in model);
            }
            if (nullTerminate)
                dst[len] = 0;
            return (ushort)len;
        }

        public ushort ReadPackedFixedStringDelta(NativeArray<byte> data, NativeArray<byte> baseData, in StreamCompressionModel model)
            => ReadPackedFixedStringDeltaCore((byte*)data.GetUnsafePtr(), data.Length, (byte*)baseData.GetUnsafeReadOnlyPtr(), baseData.Length, in model, nullTerminate: false);

        public FixedString32Bytes ReadPackedFixedString32Delta(FixedString32Bytes baseline, in StreamCompressionModel model)
        {
            var s = default(FixedString32Bytes);
            s.Length = ReadPackedFixedStringDeltaCore(s.GetUnsafePtr(), FixedString32Bytes.UTF8MaxLengthInBytes, baseline.GetUnsafePtr(), baseline.Length, in model, nullTerminate: true);
            return s;
        }

        public FixedString64Bytes ReadPackedFixedString64Delta(FixedString64Bytes baseline, in StreamCompressionModel model)
        {
            var s = default(FixedString64Bytes);
            s.Length = ReadPackedFixedStringDeltaCore(s.GetUnsafePtr(), FixedString64Bytes.UTF8MaxLengthInBytes, baseline.GetUnsafePtr(), baseline.Length, in model, nullTerminate: true);
            return s;
        }

        public FixedString128Bytes ReadPackedFixedString128Delta(FixedString128Bytes baseline, in StreamCompressionModel model)
        {
            var s = default(FixedString128Bytes);
            s.Length = ReadPackedFixedStringDeltaCore(s.GetUnsafePtr(), FixedString128Bytes.UTF8MaxLengthInBytes, baseline.GetUnsafePtr(), baseline.Length, in model, nullTerminate: true);
            return s;
        }

        public FixedString512Bytes ReadPackedFixedString512Delta(FixedString512Bytes baseline, in StreamCompressionModel model)
        {
            var s = default(FixedString512Bytes);
            s.Length = ReadPackedFixedStringDeltaCore(s.GetUnsafePtr(), FixedString512Bytes.UTF8MaxLengthInBytes, baseline.GetUnsafePtr(), baseline.Length, in model, nullTerminate: true);
            return s;
        }

        public FixedString4096Bytes ReadPackedFixedString4096Delta(FixedString4096Bytes baseline, in StreamCompressionModel model)
        {
            var s = default(FixedString4096Bytes);
            s.Length = ReadPackedFixedStringDeltaCore(s.GetUnsafePtr(), FixedString4096Bytes.UTF8MaxLengthInBytes, baseline.GetUnsafePtr(), baseline.Length, in model, nullTerminate: true);
            return s;
        }
    }
}

namespace Unity.Collections.LowLevel.Unsafe
{
    public static unsafe class DataStreamExtensions
    {
        public static DataStreamWriter Create(byte* data, int length) => new DataStreamWriter(data, length);

        public static bool WriteBytesUnsafe(this ref DataStreamWriter writer, byte* data, int bytes)
            => writer.WriteBytesInternal(data, bytes);

        public static void ReadBytesUnsafe(this ref DataStreamReader reader, byte* data, int length)
            => reader.ReadBytesInternal(data, length);

        public static ushort ReadFixedStringUnsafe(this ref DataStreamReader reader, byte* data, int maxLength)
            => reader.ReadFixedStringCore(data, maxLength, nullTerminate: false);

        public static ushort ReadPackedFixedStringDeltaUnsafe(this ref DataStreamReader reader, byte* data, int maxLength, byte* baseData, ushort baseLength, StreamCompressionModel model)
            => reader.ReadPackedFixedStringDeltaCore(data, maxLength, baseData, baseLength, in model, nullTerminate: false);

        public static void* GetUnsafeReadOnlyPtr(this ref DataStreamReader reader) => reader.m_BufferPtr;
    }
}
