using System;
using Unity.Collections;
using UnityEngine;

namespace Unity.Netcode
{
    public struct BufferSerializerWriter : IReaderWriter
    {
        private FastBufferWriter m_Writer;

        public bool IsReader => false;
        public bool IsWriter => true;

        public BufferSerializerWriter(FastBufferWriter writer)
        {
            m_Writer = writer;
        }

        public FastBufferReader GetFastBufferReader() => throw new InvalidOperationException("Cannot get FastBufferReader from BufferSerializerWriter.");
        public FastBufferWriter GetFastBufferWriter() => m_Writer;
        public bool PreCheck(int amount) => m_Writer.TryBeginWrite(amount);

        public void SerializeNetworkSerializable<T>(ref T value) where T : INetworkSerializable, new() => m_Writer.WriteNetworkSerializable(in value);

        public void SerializeValuePreChecked(ref byte value) => m_Writer.WriteByte(value);
        public void SerializeValuePreChecked(ref string s, bool oneByteChars = false) => m_Writer.WriteValue(s, oneByteChars);
        public void SerializeValuePreChecked(ref Color value) => m_Writer.WriteValue(in value);
        public void SerializeValuePreChecked(ref Color32 value) => m_Writer.WriteValue(in value);
        public void SerializeValuePreChecked(ref Color32[] value) => m_Writer.WriteValue(value);
        public void SerializeValuePreChecked(ref Color[] value) => m_Writer.WriteValue(value);
        public void SerializeValuePreChecked(ref Pose value) => m_Writer.WriteValue(in value);
        public void SerializeValuePreChecked(ref Pose[] value) => m_Writer.WriteValue(value);
        public void SerializeValuePreChecked(ref Quaternion value) => m_Writer.WriteValue(in value);
        public void SerializeValuePreChecked(ref Quaternion[] value) => m_Writer.WriteValue(value);
        public void SerializeValuePreChecked(ref Ray value) => m_Writer.WriteValue(in value);
        public void SerializeValuePreChecked(ref Ray2D value) => m_Writer.WriteValue(in value);
        public void SerializeValuePreChecked(ref Ray2D[] value) => m_Writer.WriteValue(value);
        public void SerializeValuePreChecked(ref Ray[] value) => m_Writer.WriteValue(value);
        public void SerializeValuePreChecked(ref Vector2 value) => m_Writer.WriteValue(in value);
        public void SerializeValuePreChecked(ref Vector2Int value) => m_Writer.WriteValue(in value);
        public void SerializeValuePreChecked(ref Vector2Int[] value) => m_Writer.WriteValue(value);
        public void SerializeValuePreChecked(ref Vector2[] value) => m_Writer.WriteValue(value);
        public void SerializeValuePreChecked(ref Vector3 value) => m_Writer.WriteValue(in value);
        public void SerializeValuePreChecked(ref Vector3Int value) => m_Writer.WriteValue(in value);
        public void SerializeValuePreChecked(ref Vector3Int[] value) => m_Writer.WriteValue(value);
        public void SerializeValuePreChecked(ref Vector3[] value) => m_Writer.WriteValue(value);
        public void SerializeValuePreChecked(ref Vector4 value) => m_Writer.WriteValue(in value);
        public void SerializeValuePreChecked(ref Vector4[] value) => m_Writer.WriteValue(value);
        public void SerializeValuePreChecked<T>(ref T value, FastBufferWriter.ForEnums unused = default) where T : unmanaged, Enum => m_Writer.WriteValue(in value, unused);
        public void SerializeValuePreChecked<T>(ref T value, FastBufferWriter.ForFixedStrings unused = default) where T : unmanaged, INativeList<byte>, IUTF8Bytes => m_Writer.WriteValue(in value, unused);
        public void SerializeValuePreChecked<T>(ref T value, FastBufferWriter.ForPrimitives unused = default) where T : unmanaged, IComparable, IConvertible, IComparable<T>, IEquatable<T> => m_Writer.WriteValue(in value, unused);
        public void SerializeValuePreChecked<T>(ref T value, FastBufferWriter.ForStructs unused = default) where T : unmanaged, INetworkSerializeByMemcpy => m_Writer.WriteValue(in value, unused);
        public void SerializeValuePreChecked<T>(ref T[] value, FastBufferWriter.ForEnums unused = default) where T : unmanaged, Enum => m_Writer.WriteValue(value, unused);
        public void SerializeValuePreChecked<T>(ref T[] value, FastBufferWriter.ForPrimitives unused = default) where T : unmanaged, IComparable, IConvertible, IComparable<T>, IEquatable<T> => m_Writer.WriteValue(value, unused);
        public void SerializeValuePreChecked<T>(ref T[] value, FastBufferWriter.ForStructs unused = default) where T : unmanaged, INetworkSerializeByMemcpy => m_Writer.WriteValue(value, unused);
        public void SerializeValuePreChecked<T>(ref NativeArray<T> value, Allocator allocator, FastBufferWriter.ForGeneric unused = default) where T : unmanaged => m_Writer.WriteValue(value, unused);

        public void SerializeValue(ref byte value) => m_Writer.WriteByteSafe(value);
        public void SerializeValue(ref string s, bool oneByteChars = false) => m_Writer.WriteValueSafe(s, oneByteChars);
        public void SerializeValue(ref Color value) => m_Writer.WriteValueSafe(in value);
        public void SerializeValue(ref Color32 value) => m_Writer.WriteValueSafe(in value);
        public void SerializeValue(ref Color32[] value) => m_Writer.WriteValueSafe(value);
        public void SerializeValue(ref Color[] value) => m_Writer.WriteValueSafe(value);
        public void SerializeValue(ref Pose value) => m_Writer.WriteValueSafe(in value);
        public void SerializeValue(ref Pose[] value) => m_Writer.WriteValueSafe(value);
        public void SerializeValue(ref Quaternion value) => m_Writer.WriteValueSafe(in value);
        public void SerializeValue(ref Quaternion[] value) => m_Writer.WriteValueSafe(value);
        public void SerializeValue(ref Ray value) => m_Writer.WriteValueSafe(in value);
        public void SerializeValue(ref Ray2D value) => m_Writer.WriteValueSafe(in value);
        public void SerializeValue(ref Ray2D[] value) => m_Writer.WriteValueSafe(value);
        public void SerializeValue(ref Ray[] value) => m_Writer.WriteValueSafe(value);
        public void SerializeValue(ref Vector2 value) => m_Writer.WriteValueSafe(in value);
        public void SerializeValue(ref Vector2Int value) => m_Writer.WriteValueSafe(in value);
        public void SerializeValue(ref Vector2Int[] value) => m_Writer.WriteValueSafe(value);
        public void SerializeValue(ref Vector2[] value) => m_Writer.WriteValueSafe(value);
        public void SerializeValue(ref Vector3 value) => m_Writer.WriteValueSafe(in value);
        public void SerializeValue(ref Vector3Int value) => m_Writer.WriteValueSafe(in value);
        public void SerializeValue(ref Vector3Int[] value) => m_Writer.WriteValueSafe(value);
        public void SerializeValue(ref Vector3[] value) => m_Writer.WriteValueSafe(value);
        public void SerializeValue(ref Vector4 value) => m_Writer.WriteValueSafe(in value);
        public void SerializeValue(ref Vector4[] value) => m_Writer.WriteValueSafe(value);
        public void SerializeValue<T>(ref T value, FastBufferWriter.ForEnums unused = default) where T : unmanaged, Enum => m_Writer.WriteValueSafe(in value, unused);
        public void SerializeValue<T>(ref T value, FastBufferWriter.ForFixedStrings unused = default) where T : unmanaged, INativeList<byte>, IUTF8Bytes => m_Writer.WriteValueSafe(in value, unused);
        public void SerializeValue<T>(ref T value, FastBufferWriter.ForNetworkSerializable unused = default) where T : INetworkSerializable, new() => m_Writer.WriteValueSafe(in value, unused);
        public void SerializeValue<T>(ref T value, FastBufferWriter.ForPrimitives unused = default) where T : unmanaged, IComparable, IConvertible, IComparable<T>, IEquatable<T> => m_Writer.WriteValueSafe(in value, unused);
        public void SerializeValue<T>(ref T value, FastBufferWriter.ForStructs unused = default) where T : unmanaged, INetworkSerializeByMemcpy => m_Writer.WriteValueSafe(in value, unused);
        public void SerializeValue<T>(ref T[] value, FastBufferWriter.ForEnums unused = default) where T : unmanaged, Enum => m_Writer.WriteValueSafe(value, unused);
        public void SerializeValue<T>(ref T[] value, FastBufferWriter.ForNetworkSerializable unused = default) where T : INetworkSerializable, new() => m_Writer.WriteValueSafe(value, unused);
        public void SerializeValue<T>(ref T[] value, FastBufferWriter.ForPrimitives unused = default) where T : unmanaged, IComparable, IConvertible, IComparable<T>, IEquatable<T> => m_Writer.WriteValueSafe(value, unused);
        public void SerializeValue<T>(ref T[] value, FastBufferWriter.ForStructs unused = default) where T : unmanaged, INetworkSerializeByMemcpy => m_Writer.WriteValueSafe(value, unused);
        public void SerializeValue<T>(ref NativeArray<T> value, Allocator allocator) where T : unmanaged, INativeList<byte>, IUTF8Bytes => m_Writer.WriteValueSafe(in value);
        public void SerializeValue<T>(ref NativeArray<T> value, Allocator allocator, FastBufferWriter.ForGeneric unused = default) where T : unmanaged => m_Writer.WriteValueSafe(value, unused);
    }

    public struct BufferSerializerReader : IReaderWriter
    {
        private FastBufferReader m_Reader;

        public bool IsReader => true;
        public bool IsWriter => false;

        public BufferSerializerReader(FastBufferReader reader)
        {
            m_Reader = reader;
        }

        public FastBufferReader GetFastBufferReader() => m_Reader;
        public FastBufferWriter GetFastBufferWriter() => throw new InvalidOperationException("Cannot get FastBufferWriter from BufferSerializerReader.");
        public bool PreCheck(int amount) => m_Reader.TryBeginRead(amount);

        public void SerializeNetworkSerializable<T>(ref T value) where T : INetworkSerializable, new() => m_Reader.ReadNetworkSerializable(out value);

        public void SerializeValuePreChecked(ref byte value) => m_Reader.ReadByte(out value);
        public void SerializeValuePreChecked(ref string s, bool oneByteChars = false) => m_Reader.ReadValue(out s, oneByteChars);
        public void SerializeValuePreChecked(ref Color value) => m_Reader.ReadValue(out value);
        public void SerializeValuePreChecked(ref Color32 value) => m_Reader.ReadValue(out value);
        public void SerializeValuePreChecked(ref Color32[] value) => m_Reader.ReadValue(out value);
        public void SerializeValuePreChecked(ref Color[] value) => m_Reader.ReadValue(out value);
        public void SerializeValuePreChecked(ref Pose value) => m_Reader.ReadValue(out value);
        public void SerializeValuePreChecked(ref Pose[] value) => m_Reader.ReadValue(out value);
        public void SerializeValuePreChecked(ref Quaternion value) => m_Reader.ReadValue(out value);
        public void SerializeValuePreChecked(ref Quaternion[] value) => m_Reader.ReadValue(out value);
        public void SerializeValuePreChecked(ref Ray value) => m_Reader.ReadValue(out value);
        public void SerializeValuePreChecked(ref Ray2D value) => m_Reader.ReadValue(out value);
        public void SerializeValuePreChecked(ref Ray2D[] value) => m_Reader.ReadValue(out value);
        public void SerializeValuePreChecked(ref Ray[] value) => m_Reader.ReadValue(out value);
        public void SerializeValuePreChecked(ref Vector2 value) => m_Reader.ReadValue(out value);
        public void SerializeValuePreChecked(ref Vector2Int value) => m_Reader.ReadValue(out value);
        public void SerializeValuePreChecked(ref Vector2Int[] value) => m_Reader.ReadValue(out value);
        public void SerializeValuePreChecked(ref Vector2[] value) => m_Reader.ReadValue(out value);
        public void SerializeValuePreChecked(ref Vector3 value) => m_Reader.ReadValue(out value);
        public void SerializeValuePreChecked(ref Vector3Int value) => m_Reader.ReadValue(out value);
        public void SerializeValuePreChecked(ref Vector3Int[] value) => m_Reader.ReadValue(out value);
        public void SerializeValuePreChecked(ref Vector3[] value) => m_Reader.ReadValue(out value);
        public void SerializeValuePreChecked(ref Vector4 value) => m_Reader.ReadValue(out value);
        public void SerializeValuePreChecked(ref Vector4[] value) => m_Reader.ReadValue(out value);
        public void SerializeValuePreChecked<T>(ref T value, FastBufferWriter.ForEnums unused = default) where T : unmanaged, Enum => m_Reader.ReadValue(out value, unused);
        public void SerializeValuePreChecked<T>(ref T value, FastBufferWriter.ForFixedStrings unused = default) where T : unmanaged, INativeList<byte>, IUTF8Bytes => m_Reader.ReadValue(out value, unused);
        public void SerializeValuePreChecked<T>(ref T value, FastBufferWriter.ForPrimitives unused = default) where T : unmanaged, IComparable, IConvertible, IComparable<T>, IEquatable<T> => m_Reader.ReadValue(out value, unused);
        public void SerializeValuePreChecked<T>(ref T value, FastBufferWriter.ForStructs unused = default) where T : unmanaged, INetworkSerializeByMemcpy => m_Reader.ReadValue(out value, unused);
        public void SerializeValuePreChecked<T>(ref T[] value, FastBufferWriter.ForEnums unused = default) where T : unmanaged, Enum => m_Reader.ReadValue(out value, unused);
        public void SerializeValuePreChecked<T>(ref T[] value, FastBufferWriter.ForPrimitives unused = default) where T : unmanaged, IComparable, IConvertible, IComparable<T>, IEquatable<T> => m_Reader.ReadValue(out value, unused);
        public void SerializeValuePreChecked<T>(ref T[] value, FastBufferWriter.ForStructs unused = default) where T : unmanaged, INetworkSerializeByMemcpy => m_Reader.ReadValue(out value, unused);
        public void SerializeValuePreChecked<T>(ref NativeArray<T> value, Allocator allocator, FastBufferWriter.ForGeneric unused = default) where T : unmanaged => m_Reader.ReadValue(out value, allocator, unused);

        public void SerializeValue(ref byte value) => m_Reader.ReadByteSafe(out value);
        public void SerializeValue(ref string s, bool oneByteChars = false) => m_Reader.ReadValueSafe(out s, oneByteChars);
        public void SerializeValue(ref Color value) => m_Reader.ReadValueSafe(out value);
        public void SerializeValue(ref Color32 value) => m_Reader.ReadValueSafe(out value);
        public void SerializeValue(ref Color32[] value) => m_Reader.ReadValueSafe(out value);
        public void SerializeValue(ref Color[] value) => m_Reader.ReadValueSafe(out value);
        public void SerializeValue(ref Pose value) => m_Reader.ReadValueSafe(out value);
        public void SerializeValue(ref Pose[] value) => m_Reader.ReadValueSafe(out value);
        public void SerializeValue(ref Quaternion value) => m_Reader.ReadValueSafe(out value);
        public void SerializeValue(ref Quaternion[] value) => m_Reader.ReadValueSafe(out value);
        public void SerializeValue(ref Ray value) => m_Reader.ReadValueSafe(out value);
        public void SerializeValue(ref Ray2D value) => m_Reader.ReadValueSafe(out value);
        public void SerializeValue(ref Ray2D[] value) => m_Reader.ReadValueSafe(out value);
        public void SerializeValue(ref Ray[] value) => m_Reader.ReadValueSafe(out value);
        public void SerializeValue(ref Vector2 value) => m_Reader.ReadValueSafe(out value);
        public void SerializeValue(ref Vector2Int value) => m_Reader.ReadValueSafe(out value);
        public void SerializeValue(ref Vector2Int[] value) => m_Reader.ReadValueSafe(out value);
        public void SerializeValue(ref Vector2[] value) => m_Reader.ReadValueSafe(out value);
        public void SerializeValue(ref Vector3 value) => m_Reader.ReadValueSafe(out value);
        public void SerializeValue(ref Vector3Int value) => m_Reader.ReadValueSafe(out value);
        public void SerializeValue(ref Vector3Int[] value) => m_Reader.ReadValueSafe(out value);
        public void SerializeValue(ref Vector3[] value) => m_Reader.ReadValueSafe(out value);
        public void SerializeValue(ref Vector4 value) => m_Reader.ReadValueSafe(out value);
        public void SerializeValue(ref Vector4[] value) => m_Reader.ReadValueSafe(out value);
        public void SerializeValue<T>(ref T value, FastBufferWriter.ForEnums unused = default) where T : unmanaged, Enum => m_Reader.ReadValueSafe(out value, unused);
        public void SerializeValue<T>(ref T value, FastBufferWriter.ForFixedStrings unused = default) where T : unmanaged, INativeList<byte>, IUTF8Bytes => m_Reader.ReadValueSafe(out value, unused);
        public void SerializeValue<T>(ref T value, FastBufferWriter.ForNetworkSerializable unused = default) where T : INetworkSerializable, new() => m_Reader.ReadValueSafe(out value, unused);
        public void SerializeValue<T>(ref T value, FastBufferWriter.ForPrimitives unused = default) where T : unmanaged, IComparable, IConvertible, IComparable<T>, IEquatable<T> => m_Reader.ReadValueSafe(out value, unused);
        public void SerializeValue<T>(ref T value, FastBufferWriter.ForStructs unused = default) where T : unmanaged, INetworkSerializeByMemcpy => m_Reader.ReadValueSafe(out value, unused);
        public void SerializeValue<T>(ref T[] value, FastBufferWriter.ForEnums unused = default) where T : unmanaged, Enum => m_Reader.ReadValueSafe(out value, unused);
        public void SerializeValue<T>(ref T[] value, FastBufferWriter.ForNetworkSerializable unused = default) where T : INetworkSerializable, new() => m_Reader.ReadValueSafe(out value, unused);
        public void SerializeValue<T>(ref T[] value, FastBufferWriter.ForPrimitives unused = default) where T : unmanaged, IComparable, IConvertible, IComparable<T>, IEquatable<T> => m_Reader.ReadValueSafe(out value, unused);
        public void SerializeValue<T>(ref T[] value, FastBufferWriter.ForStructs unused = default) where T : unmanaged, INetworkSerializeByMemcpy => m_Reader.ReadValueSafe(out value, unused);
        public void SerializeValue<T>(ref NativeArray<T> value, Allocator allocator) where T : unmanaged, INativeList<byte>, IUTF8Bytes => m_Reader.ReadValueSafe(out value, allocator);
        public void SerializeValue<T>(ref NativeArray<T> value, Allocator allocator, FastBufferWriter.ForGeneric unused = default) where T : unmanaged => m_Reader.ReadValueSafe(out value, allocator, unused);
    }

    public ref struct BufferSerializer<TReaderWriter> where TReaderWriter : IReaderWriter
    {
        private TReaderWriter m_Implementation;

        public bool IsReader => m_Implementation.IsReader;
        public bool IsWriter => m_Implementation.IsWriter;

        internal BufferSerializer(ref TReaderWriter implementation)
        {
            m_Implementation = implementation;
        }

        public FastBufferReader GetFastBufferReader() => m_Implementation.GetFastBufferReader();
        public FastBufferWriter GetFastBufferWriter() => m_Implementation.GetFastBufferWriter();
        public bool PreCheck(int amount) => m_Implementation.PreCheck(amount);

        public void SerializeNetworkSerializable<T>(ref T value) where T : INetworkSerializable, new() => m_Implementation.SerializeNetworkSerializable(ref value);

        public void SerializeValuePreChecked(ref byte value) => m_Implementation.SerializeValuePreChecked(ref value);
        public void SerializeValuePreChecked(ref string s, bool oneByteChars = false) => m_Implementation.SerializeValuePreChecked(ref s, oneByteChars);
        public void SerializeValuePreChecked(ref Color value) => m_Implementation.SerializeValuePreChecked(ref value);
        public void SerializeValuePreChecked(ref Color32 value) => m_Implementation.SerializeValuePreChecked(ref value);
        public void SerializeValuePreChecked(ref Color32[] value) => m_Implementation.SerializeValuePreChecked(ref value);
        public void SerializeValuePreChecked(ref Color[] value) => m_Implementation.SerializeValuePreChecked(ref value);
        public void SerializeValuePreChecked(ref Pose value) => m_Implementation.SerializeValuePreChecked(ref value);
        public void SerializeValuePreChecked(ref Pose[] value) => m_Implementation.SerializeValuePreChecked(ref value);
        public void SerializeValuePreChecked(ref Quaternion value) => m_Implementation.SerializeValuePreChecked(ref value);
        public void SerializeValuePreChecked(ref Quaternion[] value) => m_Implementation.SerializeValuePreChecked(ref value);
        public void SerializeValuePreChecked(ref Ray value) => m_Implementation.SerializeValuePreChecked(ref value);
        public void SerializeValuePreChecked(ref Ray2D value) => m_Implementation.SerializeValuePreChecked(ref value);
        public void SerializeValuePreChecked(ref Ray2D[] value) => m_Implementation.SerializeValuePreChecked(ref value);
        public void SerializeValuePreChecked(ref Ray[] value) => m_Implementation.SerializeValuePreChecked(ref value);
        public void SerializeValuePreChecked(ref Vector2 value) => m_Implementation.SerializeValuePreChecked(ref value);
        public void SerializeValuePreChecked(ref Vector2Int value) => m_Implementation.SerializeValuePreChecked(ref value);
        public void SerializeValuePreChecked(ref Vector2Int[] value) => m_Implementation.SerializeValuePreChecked(ref value);
        public void SerializeValuePreChecked(ref Vector2[] value) => m_Implementation.SerializeValuePreChecked(ref value);
        public void SerializeValuePreChecked(ref Vector3 value) => m_Implementation.SerializeValuePreChecked(ref value);
        public void SerializeValuePreChecked(ref Vector3Int value) => m_Implementation.SerializeValuePreChecked(ref value);
        public void SerializeValuePreChecked(ref Vector3Int[] value) => m_Implementation.SerializeValuePreChecked(ref value);
        public void SerializeValuePreChecked(ref Vector3[] value) => m_Implementation.SerializeValuePreChecked(ref value);
        public void SerializeValuePreChecked(ref Vector4 value) => m_Implementation.SerializeValuePreChecked(ref value);
        public void SerializeValuePreChecked(ref Vector4[] value) => m_Implementation.SerializeValuePreChecked(ref value);
        public void SerializeValuePreChecked<T>(ref T value, FastBufferWriter.ForEnums unused = default) where T : unmanaged, Enum => m_Implementation.SerializeValuePreChecked(ref value, unused);
        public void SerializeValuePreChecked<T>(ref T value, FastBufferWriter.ForFixedStrings unused = default) where T : unmanaged, INativeList<byte>, IUTF8Bytes => m_Implementation.SerializeValuePreChecked(ref value, unused);
        public void SerializeValuePreChecked<T>(ref T value, FastBufferWriter.ForPrimitives unused = default) where T : unmanaged, IComparable, IConvertible, IComparable<T>, IEquatable<T> => m_Implementation.SerializeValuePreChecked(ref value, unused);
        public void SerializeValuePreChecked<T>(ref T value, FastBufferWriter.ForStructs unused = default) where T : unmanaged, INetworkSerializeByMemcpy => m_Implementation.SerializeValuePreChecked(ref value, unused);
        public void SerializeValuePreChecked<T>(ref T[] value, FastBufferWriter.ForEnums unused = default) where T : unmanaged, Enum => m_Implementation.SerializeValuePreChecked(ref value, unused);
        public void SerializeValuePreChecked<T>(ref T[] value, FastBufferWriter.ForPrimitives unused = default) where T : unmanaged, IComparable, IConvertible, IComparable<T>, IEquatable<T> => m_Implementation.SerializeValuePreChecked(ref value, unused);
        public void SerializeValuePreChecked<T>(ref T[] value, FastBufferWriter.ForStructs unused = default) where T : unmanaged, INetworkSerializeByMemcpy => m_Implementation.SerializeValuePreChecked(ref value, unused);
        public void SerializeValuePreChecked<T>(ref NativeArray<T> value, Allocator allocator, FastBufferWriter.ForGeneric unused = default) where T : unmanaged => m_Implementation.SerializeValuePreChecked(ref value, allocator, unused);

        public void SerializeValue(ref byte value) => m_Implementation.SerializeValue(ref value);
        public void SerializeValue(ref string s, bool oneByteChars = false) => m_Implementation.SerializeValue(ref s, oneByteChars);
        public void SerializeValue(ref Color value) => m_Implementation.SerializeValue(ref value);
        public void SerializeValue(ref Color32 value) => m_Implementation.SerializeValue(ref value);
        public void SerializeValue(ref Color32[] value) => m_Implementation.SerializeValue(ref value);
        public void SerializeValue(ref Color[] value) => m_Implementation.SerializeValue(ref value);
        public void SerializeValue(ref Pose value) => m_Implementation.SerializeValue(ref value);
        public void SerializeValue(ref Pose[] value) => m_Implementation.SerializeValue(ref value);
        public void SerializeValue(ref Quaternion value) => m_Implementation.SerializeValue(ref value);
        public void SerializeValue(ref Quaternion[] value) => m_Implementation.SerializeValue(ref value);
        public void SerializeValue(ref Ray value) => m_Implementation.SerializeValue(ref value);
        public void SerializeValue(ref Ray2D value) => m_Implementation.SerializeValue(ref value);
        public void SerializeValue(ref Ray2D[] value) => m_Implementation.SerializeValue(ref value);
        public void SerializeValue(ref Ray[] value) => m_Implementation.SerializeValue(ref value);
        public void SerializeValue(ref Vector2 value) => m_Implementation.SerializeValue(ref value);
        public void SerializeValue(ref Vector2Int value) => m_Implementation.SerializeValue(ref value);
        public void SerializeValue(ref Vector2Int[] value) => m_Implementation.SerializeValue(ref value);
        public void SerializeValue(ref Vector2[] value) => m_Implementation.SerializeValue(ref value);
        public void SerializeValue(ref Vector3 value) => m_Implementation.SerializeValue(ref value);
        public void SerializeValue(ref Vector3Int value) => m_Implementation.SerializeValue(ref value);
        public void SerializeValue(ref Vector3Int[] value) => m_Implementation.SerializeValue(ref value);
        public void SerializeValue(ref Vector3[] value) => m_Implementation.SerializeValue(ref value);
        public void SerializeValue(ref Vector4 value) => m_Implementation.SerializeValue(ref value);
        public void SerializeValue(ref Vector4[] value) => m_Implementation.SerializeValue(ref value);
        public void SerializeValue<T>(ref T value, FastBufferWriter.ForEnums unused = default) where T : unmanaged, Enum => m_Implementation.SerializeValue(ref value, unused);
        public void SerializeValue<T>(ref T value, FastBufferWriter.ForFixedStrings unused = default) where T : unmanaged, INativeList<byte>, IUTF8Bytes => m_Implementation.SerializeValue(ref value, unused);
        public void SerializeValue<T>(ref T value, FastBufferWriter.ForNetworkSerializable unused = default) where T : INetworkSerializable, new() => m_Implementation.SerializeValue(ref value, unused);
        public void SerializeValue<T>(ref T value, FastBufferWriter.ForPrimitives unused = default) where T : unmanaged, IComparable, IConvertible, IComparable<T>, IEquatable<T> => m_Implementation.SerializeValue(ref value, unused);
        public void SerializeValue<T>(ref T value, FastBufferWriter.ForStructs unused = default) where T : unmanaged, INetworkSerializeByMemcpy => m_Implementation.SerializeValue(ref value, unused);
        public void SerializeValue<T>(ref T[] value, FastBufferWriter.ForEnums unused = default) where T : unmanaged, Enum => m_Implementation.SerializeValue(ref value, unused);
        public void SerializeValue<T>(ref T[] value, FastBufferWriter.ForNetworkSerializable unused = default) where T : INetworkSerializable, new() => m_Implementation.SerializeValue(ref value, unused);
        public void SerializeValue<T>(ref T[] value, FastBufferWriter.ForPrimitives unused = default) where T : unmanaged, IComparable, IConvertible, IComparable<T>, IEquatable<T> => m_Implementation.SerializeValue(ref value, unused);
        public void SerializeValue<T>(ref T[] value, FastBufferWriter.ForStructs unused = default) where T : unmanaged, INetworkSerializeByMemcpy => m_Implementation.SerializeValue(ref value, unused);
        public void SerializeValue<T>(ref NativeArray<T> value, Allocator allocator) where T : unmanaged, INativeList<byte>, IUTF8Bytes => m_Implementation.SerializeValue(ref value, allocator);
        public void SerializeValue<T>(ref NativeArray<T> value, Allocator allocator, FastBufferWriter.ForGeneric unused = default) where T : unmanaged => m_Implementation.SerializeValue(ref value, allocator, unused);
    }
}
