// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Unity.Services.Analytics.Internal
{
    internal sealed class BufferX : IBuffer, IBufferDebug
    {
        private const int InitialCapacityBytes = 64 * 1024;
        private const int MaxCapacityBytes = 64 * 1024;
        private const int MaxEventsPerBatch = 1024;

        private static readonly byte[] s_PrefixBytes = Encoding.UTF8.GetBytes("{\"eventList\":[");
        private static readonly byte[] s_SuffixBytes = Encoding.UTF8.GetBytes("]}");
        private static readonly byte[] s_TrueBytes = Encoding.UTF8.GetBytes("true");
        private static readonly byte[] s_FalseBytes = Encoding.UTF8.GetBytes("false");
        private static readonly byte[] s_NullBytes = Encoding.UTF8.GetBytes("null");
        private static readonly byte[] s_HexDigits = Encoding.UTF8.GetBytes("0123456789abcdef");

        private byte[] _buffer;
        private int _length;
        private int _eventCount;
        private bool _hasCurrentEventParam;
        private bool _recordOverflowed;

        public event Action<string, int> EventRecorded;

        public BufferX()
        {
            _buffer = new byte[InitialCapacityBytes];
            _length = 0;
            _eventCount = 0;
        }

        public int Length => _length;

        public int EventCount => _eventCount;

        public int BufferedEventCount => _eventCount;

        public int BufferedByteCount => _length;

        public void PushEvent(Event evt, string sessionId, string userId, long timestampUnixMs)
        {
            if (evt == null)
            {
                return;
            }

            int startLength = BeginEventRecord(evt.EventName, 1, sessionId, userId, timestampUnixMs);
            if (startLength < 0)
            {
                return;
            }

            _hasCurrentEventParam = false;
            evt.SerializeParameters(this);

            if (!FinishEventRecord(startLength, evt.EventName))
            {
                return;
            }
        }

        public void PushParameterlessEvent(string eventName, string sessionId, string userId, long timestampUnixMs)
        {
            int startLength = BeginEventRecord(eventName, 1, sessionId, userId, timestampUnixMs);
            if (startLength < 0)
            {
                return;
            }

            _hasCurrentEventParam = false;
            FinishEventRecord(startLength, eventName);
        }

        public void PushStandardEvent(
            string eventName,
            IDictionary<string, object> eventParameters,
            int eventVersion,
            string packageName,
            string sessionId,
            string userId,
            long timestampUnixMs)
        {
            if (eventName == null)
            {
                return;
            }

            int startLength = BeginEventRecord(eventName, eventVersion, sessionId, userId, timestampUnixMs);
            if (startLength < 0)
            {
                return;
            }

            _hasCurrentEventParam = false;
            if (!string.IsNullOrEmpty(packageName))
            {
                WriteStringField("packageName", packageName);
            }

            if (eventParameters != null)
            {
                foreach (KeyValuePair<string, object> kv in eventParameters)
                {
                    if (kv.Key == null)
                    {
                        continue;
                    }

                    WriteBoxedParameter(kv.Key, kv.Value);
                }
            }

            FinishEventRecord(startLength, eventName);
        }

        public int DrainTo(ref byte[] destination)
        {
            if (_eventCount == 0 || _length == 0)
            {
                ClearBuffer();
                return 0;
            }

            int totalSize = _length + s_SuffixBytes.Length;
            if (destination == null || destination.Length < totalSize)
            {
                destination = new byte[Math.Max(totalSize, InitialCapacityBytes)];
            }

            Buffer.BlockCopy(_buffer, 0, destination, 0, _length);
            Buffer.BlockCopy(s_SuffixBytes, 0, destination, _length, s_SuffixBytes.Length);
            ClearBuffer();
            return totalSize;
        }

        public void ClearBuffer()
        {
            _length = 0;
            _eventCount = 0;
        }

        internal void WriteParameter(string key, in ParameterValue value)
        {
            if (_recordOverflowed || _length >= MaxCapacityBytes)
            {
                _recordOverflowed = true;
                return;
            }

            if (_hasCurrentEventParam)
            {
                WriteByte((byte)',');
            }
            else
            {
                _hasCurrentEventParam = true;
            }

            WriteJsonString(key);
            WriteByte((byte)':');

            switch (value.Kind)
            {
                case ParameterKind.String:
                    WriteJsonStringOrNull(value.StringValue);
                    break;
                case ParameterKind.Bool:
                    WriteBytes(value.LongValue != 0L ? s_TrueBytes : s_FalseBytes);
                    break;
                case ParameterKind.Int:
                case ParameterKind.Long:
                    WriteInt64(value.LongValue);
                    break;
                case ParameterKind.Float:
                    WriteDouble((float)value.DoubleValue);
                    break;
                case ParameterKind.Double:
                    WriteDouble(value.DoubleValue);
                    break;
                default:
                    WriteBytes(s_NullBytes);
                    break;
            }
        }

        internal void WriteProductBundle(
            string fieldName,
            TransactionRealCurrency realCurrency,
            List<TransactionItem> items,
            List<TransactionVirtualCurrency> virtualCurrencies)
        {
            if (_recordOverflowed || _length >= MaxCapacityBytes)
            {
                _recordOverflowed = true;
                return;
            }

            if (_hasCurrentEventParam)
            {
                WriteByte((byte)',');
            }
            else
            {
                _hasCurrentEventParam = true;
            }

            WriteJsonString(fieldName);
            WriteByte((byte)':');
            WriteByte((byte)'{');

            bool wroteSub = false;
            if (realCurrency != null)
            {
                WriteJsonString("realCurrency");
                WriteByte((byte)':');
                WriteByte((byte)'{');
                WriteJsonString("realCurrencyType");
                WriteByte((byte)':');
                WriteJsonStringOrNull(realCurrency.RealCurrencyType);
                WriteByte((byte)',');
                WriteJsonString("realCurrencyAmount");
                WriteByte((byte)':');
                WriteInt64(realCurrency.RealCurrencyAmount);
                WriteByte((byte)'}');
                wroteSub = true;
            }

            if (items != null && items.Count > 0)
            {
                if (wroteSub)
                {
                    WriteByte((byte)',');
                }

                WriteJsonString("items");
                WriteByte((byte)':');
                WriteByte((byte)'[');
                for (int i = 0; i < items.Count; i++)
                {
                    TransactionItem item = items[i];
                    if (i > 0)
                    {
                        WriteByte((byte)',');
                    }

                    if (item == null)
                    {
                        WriteBytes(s_NullBytes);
                        continue;
                    }

                    WriteByte((byte)'{');
                    WriteJsonString("itemName");
                    WriteByte((byte)':');
                    WriteJsonStringOrNull(item.ItemName);
                    WriteByte((byte)',');
                    WriteJsonString("itemType");
                    WriteByte((byte)':');
                    WriteJsonStringOrNull(item.ItemType);
                    WriteByte((byte)',');
                    WriteJsonString("itemAmount");
                    WriteByte((byte)':');
                    WriteInt64(item.ItemAmount);
                    WriteByte((byte)'}');
                }
                WriteByte((byte)']');
                wroteSub = true;
            }

            if (virtualCurrencies != null && virtualCurrencies.Count > 0)
            {
                if (wroteSub)
                {
                    WriteByte((byte)',');
                }

                WriteJsonString("virtualCurrencies");
                WriteByte((byte)':');
                WriteByte((byte)'[');
                for (int i = 0; i < virtualCurrencies.Count; i++)
                {
                    TransactionVirtualCurrency vc = virtualCurrencies[i];
                    if (i > 0)
                    {
                        WriteByte((byte)',');
                    }

                    if (vc == null)
                    {
                        WriteBytes(s_NullBytes);
                        continue;
                    }

                    WriteByte((byte)'{');
                    WriteJsonString("virtualCurrencyName");
                    WriteByte((byte)':');
                    WriteJsonStringOrNull(vc.VirtualCurrencyName);
                    WriteByte((byte)',');
                    WriteJsonString("virtualCurrencyType");
                    WriteByte((byte)':');
                    WriteJsonString(TransactionEvent.FormatVirtualCurrencyType(vc.VirtualCurrencyType));
                    WriteByte((byte)',');
                    WriteJsonString("virtualCurrencyAmount");
                    WriteByte((byte)':');
                    WriteInt64(vc.VirtualCurrencyAmount);
                    WriteByte((byte)'}');
                }
                WriteByte((byte)']');
            }

            WriteByte((byte)'}');
        }

        private int BeginEventRecord(
            string eventName,
            int eventVersion,
            string sessionId,
            string userId,
            long timestampUnixMs)
        {
            if (_eventCount >= MaxEventsPerBatch || _length >= MaxCapacityBytes - 512)
            {
                // Keep offline memory strictly bounded by recycling the ring buffer when full.
                ClearBuffer();
            }

            _recordOverflowed = false;
            int startLength = _length;
            if (_eventCount == 0)
            {
                WriteBytes(s_PrefixBytes);
            }
            else
            {
                WriteByte((byte)',');
            }

            WriteByte((byte)'{');
            WriteJsonString("eventName");
            WriteByte((byte)':');
            WriteJsonStringOrNull(eventName);
            WriteByte((byte)',');
            WriteJsonString("eventVersion");
            WriteByte((byte)':');
            WriteInt64(eventVersion);
            WriteByte((byte)',');
            WriteJsonString("eventTimestamp");
            WriteByte((byte)':');
            WriteInt64(timestampUnixMs);
            WriteByte((byte)',');
            WriteJsonString("userID");
            WriteByte((byte)':');
            WriteJsonStringOrNull(userId);
            WriteByte((byte)',');
            WriteJsonString("sessionID");
            WriteByte((byte)':');
            WriteJsonStringOrNull(sessionId);
            WriteByte((byte)',');
            WriteJsonString("eventParams");
            WriteByte((byte)':');
            WriteByte((byte)'{');
            return startLength;
        }

        private bool FinishEventRecord(int startLength, string eventName)
        {
            if (_recordOverflowed || _length + 2 + s_SuffixBytes.Length > MaxCapacityBytes)
            {
                // Roll back truncated or overflowed record to preserve valid JSON framing.
                _length = startLength;
                _recordOverflowed = false;
                return false;
            }

            WriteByte((byte)'}');
            WriteByte((byte)'}');
            if (_recordOverflowed)
            {
                _length = startLength;
                _recordOverflowed = false;
                return false;
            }

            _eventCount++;

            Action<string, int> listeners = EventRecorded;
            if (listeners != null)
            {
                listeners.Invoke(eventName ?? string.Empty, _eventCount);
            }

            return true;
        }

        private void WriteStringField(string key, string value)
        {
            if (_hasCurrentEventParam)
            {
                WriteByte((byte)',');
            }
            else
            {
                _hasCurrentEventParam = true;
            }

            WriteJsonString(key);
            WriteByte((byte)':');
            WriteJsonStringOrNull(value);
        }

        private void WriteBoxedParameter(string key, object value)
        {
            if (value == null)
            {
                WriteStringField(key, null);
                return;
            }

            switch (value)
            {
                case string s:
                    WriteStringField(key, s);
                    break;
                case bool b:
                {
                    ParameterValue pv = ParameterValue.FromBool(b);
                    WriteParameter(key, in pv);
                    break;
                }
                case int i:
                {
                    ParameterValue pv = ParameterValue.FromInt(i);
                    WriteParameter(key, in pv);
                    break;
                }
                case long l:
                {
                    ParameterValue pv = ParameterValue.FromLong(l);
                    WriteParameter(key, in pv);
                    break;
                }
                case float f:
                {
                    ParameterValue pv = ParameterValue.FromFloat(f);
                    WriteParameter(key, in pv);
                    break;
                }
                case double d:
                {
                    ParameterValue pv = ParameterValue.FromDouble(d);
                    WriteParameter(key, in pv);
                    break;
                }
                default:
                    WriteStringField(key, value.ToString());
                    break;
            }
        }

        private bool EnsureCapacity(int additional)
        {
            if (_recordOverflowed)
            {
                return false;
            }

            int needed = _length + additional;
            if (needed <= _buffer.Length)
            {
                return true;
            }

            if (needed > MaxCapacityBytes)
            {
                _recordOverflowed = true;
                return false;
            }

            int newSize = _buffer.Length * 2;
            while (newSize < needed)
            {
                newSize *= 2;
            }

            if (newSize > MaxCapacityBytes)
            {
                newSize = MaxCapacityBytes;
            }

            Array.Resize(ref _buffer, newSize);
            return true;
        }

        private void WriteByte(byte b)
        {
            if (!EnsureCapacity(1))
            {
                return;
            }

            _buffer[_length++] = b;
        }

        private void WriteBytes(byte[] data)
        {
            int count = data.Length;
            if (!EnsureCapacity(count))
            {
                return;
            }

            Buffer.BlockCopy(data, 0, _buffer, _length, count);
            _length += count;
        }

        private void WriteJsonStringOrNull(string value)
        {
            if (value == null)
            {
                WriteBytes(s_NullBytes);
                return;
            }

            WriteJsonString(value);
        }

        private void WriteJsonString(string value)
        {
            WriteByte((byte)'"');
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (c >= 0x20 && c < 0x7F && c != '"' && c != '\\')
                {
                    WriteByte((byte)c);
                    continue;
                }

                switch (c)
                {
                    case '"':
                        WriteByte((byte)'\\');
                        WriteByte((byte)'"');
                        break;
                    case '\\':
                        WriteByte((byte)'\\');
                        WriteByte((byte)'\\');
                        break;
                    case '\b':
                        WriteByte((byte)'\\');
                        WriteByte((byte)'b');
                        break;
                    case '\f':
                        WriteByte((byte)'\\');
                        WriteByte((byte)'f');
                        break;
                    case '\n':
                        WriteByte((byte)'\\');
                        WriteByte((byte)'n');
                        break;
                    case '\r':
                        WriteByte((byte)'\\');
                        WriteByte((byte)'r');
                        break;
                    case '\t':
                        WriteByte((byte)'\\');
                        WriteByte((byte)'t');
                        break;
                    default:
                        if (c < 0x20)
                        {
                            WriteByte((byte)'\\');
                            WriteByte((byte)'u');
                            WriteByte((byte)'0');
                            WriteByte((byte)'0');
                            WriteByte(s_HexDigits[(c >> 4) & 0xF]);
                            WriteByte(s_HexDigits[c & 0xF]);
                        }
                        else if (c < 0x800)
                        {
                            WriteByte((byte)(0xC0 | (c >> 6)));
                            WriteByte((byte)(0x80 | (c & 0x3F)));
                        }
                        else if (char.IsHighSurrogate(c) && i + 1 < value.Length && char.IsLowSurrogate(value[i + 1]))
                        {
                            int cp = char.ConvertToUtf32(c, value[++i]);
                            WriteByte((byte)(0xF0 | (cp >> 18)));
                            WriteByte((byte)(0x80 | ((cp >> 12) & 0x3F)));
                            WriteByte((byte)(0x80 | ((cp >> 6) & 0x3F)));
                            WriteByte((byte)(0x80 | (cp & 0x3F)));
                        }
                        else
                        {
                            WriteByte((byte)(0xE0 | (c >> 12)));
                            WriteByte((byte)(0x80 | ((c >> 6) & 0x3F)));
                            WriteByte((byte)(0x80 | (c & 0x3F)));
                        }
                        break;
                }
            }
            WriteByte((byte)'"');
        }

        private void WriteInt64(long value)
        {
            Span<byte> digits = stackalloc byte[24];
            int pos = 0;

            ulong mag;
            if (value < 0)
            {
                WriteByte((byte)'-');
                mag = unchecked((ulong)(-(value + 1))) + 1UL;
            }
            else
            {
                mag = (ulong)value;
            }

            do
            {
                digits[pos++] = (byte)('0' + (mag % 10UL));
                mag /= 10UL;
            }
            while (mag != 0UL);

            if (!EnsureCapacity(pos))
            {
                return;
            }

            for (int i = pos - 1; i >= 0; i--)
            {
                _buffer[_length++] = digits[i];
            }
        }

        private void WriteDouble(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                WriteByte((byte)'0');
                return;
            }

            Span<char> chars = stackalloc char[32];
            if (!value.TryFormat(chars, out int written, "G", CultureInfo.InvariantCulture))
            {
                WriteByte((byte)'0');
                return;
            }

            if (!EnsureCapacity(written))
            {
                return;
            }

            for (int i = 0; i < written; i++)
            {
                _buffer[_length++] = (byte)chars[i];
            }
        }
    }
}
