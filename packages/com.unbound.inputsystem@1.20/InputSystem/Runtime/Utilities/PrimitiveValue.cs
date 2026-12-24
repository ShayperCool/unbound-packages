// Clean-room Unbound Input System implementation.
using System;
using System.Globalization;
using System.Runtime.InteropServices;

namespace UnityEngine.InputSystem.Utilities
{
    [StructLayout(LayoutKind.Explicit)]
    public unsafe partial struct PrimitiveValue : IConvertible, IEquatable<PrimitiveValue>
    {
        [FieldOffset(0)] private TypeCode m_Type;
        [FieldOffset(4)] private bool m_BoolValue;
        [FieldOffset(4)] private char m_CharValue;
        [FieldOffset(4)] private byte m_ByteValue;
        [FieldOffset(4)] private sbyte m_SByteValue;
        [FieldOffset(4)] private short m_ShortValue;
        [FieldOffset(4)] private ushort m_UShortValue;
        [FieldOffset(4)] private int m_IntValue;
        [FieldOffset(4)] private uint m_UIntValue;
        [FieldOffset(4)] private long m_LongValue;
        [FieldOffset(4)] private ulong m_ULongValue;
        [FieldOffset(4)] private float m_FloatValue;
        [FieldOffset(4)] private double m_DoubleValue;

        public TypeCode type => m_Type;
        public bool isEmpty => m_Type == TypeCode.Empty;

        public PrimitiveValue(bool value) : this() { m_Type = TypeCode.Boolean; m_BoolValue = value; }
        public PrimitiveValue(char value) : this() { m_Type = TypeCode.Char; m_CharValue = value; }
        public PrimitiveValue(byte value) : this() { m_Type = TypeCode.Byte; m_ByteValue = value; }
        public PrimitiveValue(sbyte value) : this() { m_Type = TypeCode.SByte; m_SByteValue = value; }
        public PrimitiveValue(short value) : this() { m_Type = TypeCode.Int16; m_ShortValue = value; }
        public PrimitiveValue(ushort value) : this() { m_Type = TypeCode.UInt16; m_UShortValue = value; }
        public PrimitiveValue(int value) : this() { m_Type = TypeCode.Int32; m_IntValue = value; }
        public PrimitiveValue(uint value) : this() { m_Type = TypeCode.UInt32; m_UIntValue = value; }
        public PrimitiveValue(long value) : this() { m_Type = TypeCode.Int64; m_LongValue = value; }
        public PrimitiveValue(ulong value) : this() { m_Type = TypeCode.UInt64; m_ULongValue = value; }
        public PrimitiveValue(float value) : this() { m_Type = TypeCode.Single; m_FloatValue = value; }
        public PrimitiveValue(double value) : this() { m_Type = TypeCode.Double; m_DoubleValue = value; }

        public static PrimitiveValue FromBoolean(bool value) => new PrimitiveValue(value);
        public static PrimitiveValue FromChar(char value) => new PrimitiveValue(value);
        public static PrimitiveValue FromByte(byte value) => new PrimitiveValue(value);
        public static PrimitiveValue FromSByte(sbyte value) => new PrimitiveValue(value);
        public static PrimitiveValue FromInt16(short value) => new PrimitiveValue(value);
        public static PrimitiveValue FromUInt16(ushort value) => new PrimitiveValue(value);
        public static PrimitiveValue FromInt32(int value) => new PrimitiveValue(value);
        public static PrimitiveValue FromUInt32(uint value) => new PrimitiveValue(value);
        public static PrimitiveValue FromInt64(long value) => new PrimitiveValue(value);
        public static PrimitiveValue FromUInt64(ulong value) => new PrimitiveValue(value);
        public static PrimitiveValue FromSingle(float value) => new PrimitiveValue(value);
        public static PrimitiveValue FromDouble(double value) => new PrimitiveValue(value);

        public static PrimitiveValue From<TValue>(TValue value) where TValue : struct
        {
            return FromObject(value);
        }

        public static PrimitiveValue FromObject(object value)
        {
            if (value == null)
                return default;
            if (value is string s)
                return FromString(s);
            if (value is bool b) return new PrimitiveValue(b);
            if (value is char c) return new PrimitiveValue(c);
            if (value is byte by) return new PrimitiveValue(by);
            if (value is sbyte sb) return new PrimitiveValue(sb);
            if (value is short sh) return new PrimitiveValue(sh);
            if (value is ushort us) return new PrimitiveValue(us);
            if (value is int i) return new PrimitiveValue(i);
            if (value is uint ui) return new PrimitiveValue(ui);
            if (value is long l) return new PrimitiveValue(l);
            if (value is ulong ul) return new PrimitiveValue(ul);
            if (value is float f) return new PrimitiveValue(f);
            if (value is double d) return new PrimitiveValue(d);
            if (value is Enum)
                return new PrimitiveValue(Convert.ToInt32(value, CultureInfo.InvariantCulture));
            throw new ArgumentException($"Cannot convert value of type '{value.GetType()}' to PrimitiveValue.", nameof(value));
        }

        public static PrimitiveValue FromString(string value)
        {
            if (string.IsNullOrEmpty(value))
                return default;
            var trimmed = value.Trim();
            if (string.Equals(trimmed, "true", StringComparison.OrdinalIgnoreCase))
                return new PrimitiveValue(true);
            if (string.Equals(trimmed, "false", StringComparison.OrdinalIgnoreCase))
                return new PrimitiveValue(false);
            if (trimmed.StartsWith("0x", StringComparison.OrdinalIgnoreCase) &&
                long.TryParse(trimmed.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out long hexVal))
                return new PrimitiveValue(hexVal);
            if (trimmed.IndexOf('.') >= 0 || trimmed.IndexOf('e') >= 0 || trimmed.IndexOf('E') >= 0 || trimmed.EndsWith("f", StringComparison.OrdinalIgnoreCase))
            {
                var numStr = trimmed.EndsWith("f", StringComparison.OrdinalIgnoreCase) ? trimmed.Substring(0, trimmed.Length - 1) : trimmed;
                if (double.TryParse(numStr, NumberStyles.Float, CultureInfo.InvariantCulture, out double dVal))
                    return new PrimitiveValue(dVal);
            }
            if (long.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out long lVal))
            {
                if (lVal >= int.MinValue && lVal <= int.MaxValue)
                    return new PrimitiveValue((int)lVal);
                return new PrimitiveValue(lVal);
            }
            if (double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out double dVal2))
                return new PrimitiveValue(dVal2);
            return default;
        }

        public PrimitiveValue ConvertTo(TypeCode type)
        {
            switch (type)
            {
                case TypeCode.Empty: return default;
                case TypeCode.Boolean: return new PrimitiveValue(ToBoolean());
                case TypeCode.Char: return new PrimitiveValue(ToChar());
                case TypeCode.Byte: return new PrimitiveValue(ToByte());
                case TypeCode.SByte: return new PrimitiveValue(ToSByte());
                case TypeCode.Int16: return new PrimitiveValue(ToInt16());
                case TypeCode.UInt16: return new PrimitiveValue(ToUInt16());
                case TypeCode.Int32: return new PrimitiveValue(ToInt32());
                case TypeCode.UInt32: return new PrimitiveValue(ToUInt32());
                case TypeCode.Int64: return new PrimitiveValue(ToInt64());
                case TypeCode.UInt64: return new PrimitiveValue(ToUInt64());
                case TypeCode.Single: return new PrimitiveValue(ToSingle());
                case TypeCode.Double: return new PrimitiveValue(ToDouble());
                default: throw new ArgumentException($"Unsupported conversion to {type}.", nameof(type));
            }
        }

        public TypeCode GetTypeCode() => m_Type;

        public bool ToBoolean(IFormatProvider provider = null)
        {
            switch (m_Type)
            {
                case TypeCode.Boolean: return m_BoolValue;
                case TypeCode.Char: return m_CharValue != 0;
                case TypeCode.Byte: return m_ByteValue != 0;
                case TypeCode.SByte: return m_SByteValue != 0;
                case TypeCode.Int16: return m_ShortValue != 0;
                case TypeCode.UInt16: return m_UShortValue != 0;
                case TypeCode.Int32: return m_IntValue != 0;
                case TypeCode.UInt32: return m_UIntValue != 0;
                case TypeCode.Int64: return m_LongValue != 0;
                case TypeCode.UInt64: return m_ULongValue != 0;
                case TypeCode.Single: return !Mathf.Approximately(m_FloatValue, 0f);
                case TypeCode.Double: return Math.Abs(m_DoubleValue) > double.Epsilon;
                default: return false;
            }
        }

        public char ToChar(IFormatProvider provider = null) => m_Type == TypeCode.Char ? m_CharValue : (char)ToInt32(provider);
        public byte ToByte(IFormatProvider provider = null) => (byte)ToInt64(provider);
        public sbyte ToSByte(IFormatProvider provider = null) => (sbyte)ToInt64(provider);
        public short ToInt16(IFormatProvider provider = null) => (short)ToInt64(provider);
        public ushort ToUInt16(IFormatProvider provider = null) => (ushort)ToInt64(provider);
        public int ToInt32(IFormatProvider provider = null) => (int)ToInt64(provider);
        public uint ToUInt32(IFormatProvider provider = null) => (uint)ToUInt64(provider);

        public long ToInt64(IFormatProvider provider = null)
        {
            switch (m_Type)
            {
                case TypeCode.Boolean: return m_BoolValue ? 1L : 0L;
                case TypeCode.Char: return m_CharValue;
                case TypeCode.Byte: return m_ByteValue;
                case TypeCode.SByte: return m_SByteValue;
                case TypeCode.Int16: return m_ShortValue;
                case TypeCode.UInt16: return m_UShortValue;
                case TypeCode.Int32: return m_IntValue;
                case TypeCode.UInt32: return m_UIntValue;
                case TypeCode.Int64: return m_LongValue;
                case TypeCode.UInt64: return (long)m_ULongValue;
                case TypeCode.Single: return (long)m_FloatValue;
                case TypeCode.Double: return (long)m_DoubleValue;
                default: return 0L;
            }
        }

        public ulong ToUInt64(IFormatProvider provider = null)
        {
            switch (m_Type)
            {
                case TypeCode.Boolean: return m_BoolValue ? 1UL : 0UL;
                case TypeCode.Char: return m_CharValue;
                case TypeCode.Byte: return m_ByteValue;
                case TypeCode.SByte: return (ulong)m_SByteValue;
                case TypeCode.Int16: return (ulong)m_ShortValue;
                case TypeCode.UInt16: return m_UShortValue;
                case TypeCode.Int32: return (ulong)m_IntValue;
                case TypeCode.UInt32: return m_UIntValue;
                case TypeCode.Int64: return (ulong)m_LongValue;
                case TypeCode.UInt64: return m_ULongValue;
                case TypeCode.Single: return (ulong)m_FloatValue;
                case TypeCode.Double: return (ulong)m_DoubleValue;
                default: return 0UL;
            }
        }

        public float ToSingle(IFormatProvider provider = null) => (float)ToDouble(provider);

        public double ToDouble(IFormatProvider provider = null)
        {
            switch (m_Type)
            {
                case TypeCode.Boolean: return m_BoolValue ? 1.0 : 0.0;
                case TypeCode.Char: return m_CharValue;
                case TypeCode.Byte: return m_ByteValue;
                case TypeCode.SByte: return m_SByteValue;
                case TypeCode.Int16: return m_ShortValue;
                case TypeCode.UInt16: return m_UShortValue;
                case TypeCode.Int32: return m_IntValue;
                case TypeCode.UInt32: return m_UIntValue;
                case TypeCode.Int64: return m_LongValue;
                case TypeCode.UInt64: return m_ULongValue;
                case TypeCode.Single: return m_FloatValue;
                case TypeCode.Double: return m_DoubleValue;
                default: return 0.0;
            }
        }

        public decimal ToDecimal(IFormatProvider provider = null) => (decimal)ToDouble(provider);
        public DateTime ToDateTime(IFormatProvider provider = null) => throw new NotSupportedException();

        public object ToObject()
        {
            switch (m_Type)
            {
                case TypeCode.Boolean: return m_BoolValue;
                case TypeCode.Char: return m_CharValue;
                case TypeCode.Byte: return m_ByteValue;
                case TypeCode.SByte: return m_SByteValue;
                case TypeCode.Int16: return m_ShortValue;
                case TypeCode.UInt16: return m_UShortValue;
                case TypeCode.Int32: return m_IntValue;
                case TypeCode.UInt32: return m_UIntValue;
                case TypeCode.Int64: return m_LongValue;
                case TypeCode.UInt64: return m_ULongValue;
                case TypeCode.Single: return m_FloatValue;
                case TypeCode.Double: return m_DoubleValue;
                default: return null;
            }
        }

        public object ToType(Type conversionType, IFormatProvider provider)
        {
            if (conversionType == null)
                throw new ArgumentNullException(nameof(conversionType));
            if (conversionType.IsEnum)
                return Enum.ToObject(conversionType, ToInt32(provider));
            return Convert.ChangeType(ToObject(), conversionType, provider ?? CultureInfo.InvariantCulture);
        }

        public override string ToString() => ToString(CultureInfo.InvariantCulture);

        public string ToString(IFormatProvider provider)
        {
            provider ??= CultureInfo.InvariantCulture;
            switch (m_Type)
            {
                case TypeCode.Boolean: return m_BoolValue ? "true" : "false";
                case TypeCode.Char: return $"'{m_CharValue}'";
                case TypeCode.Byte: return m_ByteValue.ToString(provider);
                case TypeCode.SByte: return m_SByteValue.ToString(provider);
                case TypeCode.Int16: return m_ShortValue.ToString(provider);
                case TypeCode.UInt16: return m_UShortValue.ToString(provider);
                case TypeCode.Int32: return m_IntValue.ToString(provider);
                case TypeCode.UInt32: return m_UIntValue.ToString(provider);
                case TypeCode.Int64: return m_LongValue.ToString(provider);
                case TypeCode.UInt64: return m_ULongValue.ToString(provider);
                case TypeCode.Single: return m_FloatValue.ToString(provider);
                case TypeCode.Double: return m_DoubleValue.ToString(provider);
                default: return string.Empty;
            }
        }

        public bool Equals(PrimitiveValue other)
        {
            if (m_Type != other.m_Type)
                return false;
            return m_ULongValue == other.m_ULongValue;
        }

        public override bool Equals(object obj) => obj is PrimitiveValue other && Equals(other);
        public override int GetHashCode() => ((int)m_Type * 397) ^ m_ULongValue.GetHashCode();

        public static bool operator ==(PrimitiveValue left, PrimitiveValue right) => left.Equals(right);
        public static bool operator !=(PrimitiveValue left, PrimitiveValue right) => !left.Equals(right);

        public static implicit operator PrimitiveValue(bool value) => new PrimitiveValue(value);
        public static implicit operator PrimitiveValue(char value) => new PrimitiveValue(value);
        public static implicit operator PrimitiveValue(byte value) => new PrimitiveValue(value);
        public static implicit operator PrimitiveValue(sbyte value) => new PrimitiveValue(value);
        public static implicit operator PrimitiveValue(short value) => new PrimitiveValue(value);
        public static implicit operator PrimitiveValue(ushort value) => new PrimitiveValue(value);
        public static implicit operator PrimitiveValue(int value) => new PrimitiveValue(value);
        public static implicit operator PrimitiveValue(uint value) => new PrimitiveValue(value);
        public static implicit operator PrimitiveValue(long value) => new PrimitiveValue(value);
        public static implicit operator PrimitiveValue(ulong value) => new PrimitiveValue(value);
        public static implicit operator PrimitiveValue(float value) => new PrimitiveValue(value);
        public static implicit operator PrimitiveValue(double value) => new PrimitiveValue(value);
    }
}
