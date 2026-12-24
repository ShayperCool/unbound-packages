using System;
using System.Collections.Generic;
using System.Globalization;

namespace Unity.Services.Core
{
    public class InitializationOptions
    {
        internal enum ValueKind : byte
        {
            None = 0,
            Bool = 1,
            Int = 2,
            Float = 3,
            String = 4,
            Object = 5
        }

        internal struct OptionValue
        {
            public ValueKind Kind;
            public int IntValue;
            public float FloatValue;
            public object ObjValue;

            public static OptionValue FromBool(bool v) => new OptionValue { Kind = ValueKind.Bool, IntValue = v ? 1 : 0 };
            public static OptionValue FromInt(int v) => new OptionValue { Kind = ValueKind.Int, IntValue = v };
            public static OptionValue FromFloat(float v) => new OptionValue { Kind = ValueKind.Float, FloatValue = v };
            public static OptionValue FromString(string v) => new OptionValue { Kind = ValueKind.String, ObjValue = v };

            public static OptionValue FromObject(object v)
            {
                if (v is bool b) return FromBool(b);
                if (v is int i) return FromInt(i);
                if (v is float f) return FromFloat(f);
                if (v is string s) return FromString(s);
                return new OptionValue { Kind = ValueKind.Object, ObjValue = v };
            }

            public string ToInvariantString()
            {
                switch (Kind)
                {
                    case ValueKind.Bool: return IntValue != 0 ? "True" : "False";
                    case ValueKind.Int: return IntValue.ToString(CultureInfo.InvariantCulture);
                    case ValueKind.Float: return FloatValue.ToString(CultureInfo.InvariantCulture);
                    case ValueKind.String: return (string)ObjValue;
                    case ValueKind.Object: return ObjValue != null ? Convert.ToString(ObjValue, CultureInfo.InvariantCulture) : null;
                    default: return null;
                }
            }

            public object ToBoxedObject()
            {
                switch (Kind)
                {
                    case ValueKind.Bool: return IntValue != 0;
                    case ValueKind.Int: return IntValue;
                    case ValueKind.Float: return FloatValue;
                    case ValueKind.String: return ObjValue;
                    case ValueKind.Object: return ObjValue;
                    default: return null;
                }
            }
        }

        private struct Slot
        {
            public string Key;
            public OptionValue Value;
        }

        // Inline storage for the common <= 4 option case (zero extra heap allocations);
        // transparently spills to a Dictionary for O(1) scaling beyond 4 options.
        private Slot _s0;
        private Slot _s1;
        private Slot _s2;
        private Slot _s3;
        private int _inlineCount;
        private Dictionary<string, OptionValue> _overflow;

        public InitializationOptions()
        {
        }

        internal InitializationOptions(IDictionary<string, object> values)
        {
            if (values == null)
            {
                return;
            }
            foreach (var kv in values)
            {
                if (kv.Key != null)
                {
                    SetInternal(kv.Key, OptionValue.FromObject(kv.Value));
                }
            }
        }

        internal InitializationOptions(InitializationOptions source)
        {
            if (source == null)
            {
                return;
            }
            if (source._overflow != null)
            {
                _overflow = new Dictionary<string, OptionValue>(source._overflow, StringComparer.Ordinal);
            }
            else
            {
                _inlineCount = source._inlineCount;
                _s0 = source._s0;
                _s1 = source._s1;
                _s2 = source._s2;
                _s3 = source._s3;
            }
        }

        public InitializationOptions SetOption(string key, bool value)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            SetInternal(key, OptionValue.FromBool(value));
            return this;
        }

        public InitializationOptions SetOption(string key, int value)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            SetInternal(key, OptionValue.FromInt(value));
            return this;
        }

        public InitializationOptions SetOption(string key, float value)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            SetInternal(key, OptionValue.FromFloat(value));
            return this;
        }

        public InitializationOptions SetOption(string key, string value)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            SetInternal(key, OptionValue.FromString(value));
            return this;
        }

        public bool TryGetOption(string key, out bool option)
        {
            if (key != null && TryGetInternal(key, out var val) && val.Kind == ValueKind.Bool)
            {
                option = val.IntValue != 0;
                return true;
            }
            option = default;
            return false;
        }

        public bool TryGetOption(string key, out int option)
        {
            if (key != null && TryGetInternal(key, out var val) && val.Kind == ValueKind.Int)
            {
                option = val.IntValue;
                return true;
            }
            option = default;
            return false;
        }

        public bool TryGetOption(string key, out float option)
        {
            if (key != null && TryGetInternal(key, out var val) && val.Kind == ValueKind.Float)
            {
                option = val.FloatValue;
                return true;
            }
            option = default;
            return false;
        }

        public bool TryGetOption(string key, out string option)
        {
            if (key != null && TryGetInternal(key, out var val) && val.Kind == ValueKind.String)
            {
                option = (string)val.ObjValue;
                return true;
            }
            option = default;
            return false;
        }

        internal bool TryGetOption<T>(string key, out T option)
        {
            if (key != null && TryGetInternal(key, out var val))
            {
                var boxed = val.ToBoxedObject();
                if (boxed is T typed)
                {
                    option = typed;
                    return true;
                }
            }
            option = default;
            return false;
        }

        internal void CopyEntriesTo(Dictionary<string, string> destination)
        {
            if (_overflow != null)
            {
                foreach (var kv in _overflow)
                {
                    destination[kv.Key] = kv.Value.ToInvariantString();
                }
                return;
            }

            if (_inlineCount > 0) destination[_s0.Key] = _s0.Value.ToInvariantString();
            if (_inlineCount > 1) destination[_s1.Key] = _s1.Value.ToInvariantString();
            if (_inlineCount > 2) destination[_s2.Key] = _s2.Value.ToInvariantString();
            if (_inlineCount > 3) destination[_s3.Key] = _s3.Value.ToInvariantString();
        }

        internal void ForEachEntry(Action<string, string> visitor)
        {
            if (_overflow != null)
            {
                foreach (var kv in _overflow)
                {
                    visitor(kv.Key, kv.Value.ToInvariantString());
                }
                return;
            }

            if (_inlineCount > 0) visitor(_s0.Key, _s0.Value.ToInvariantString());
            if (_inlineCount > 1) visitor(_s1.Key, _s1.Value.ToInvariantString());
            if (_inlineCount > 2) visitor(_s2.Key, _s2.Value.ToInvariantString());
            if (_inlineCount > 3) visitor(_s3.Key, _s3.Value.ToInvariantString());
        }

        private void SetInternal(string key, OptionValue value)
        {
            if (_overflow != null)
            {
                _overflow[key] = value;
                return;
            }

            if (_inlineCount > 0 && string.Equals(_s0.Key, key, StringComparison.Ordinal))
            {
                _s0.Value = value;
                return;
            }
            if (_inlineCount > 1 && string.Equals(_s1.Key, key, StringComparison.Ordinal))
            {
                _s1.Value = value;
                return;
            }
            if (_inlineCount > 2 && string.Equals(_s2.Key, key, StringComparison.Ordinal))
            {
                _s2.Value = value;
                return;
            }
            if (_inlineCount > 3 && string.Equals(_s3.Key, key, StringComparison.Ordinal))
            {
                _s3.Value = value;
                return;
            }

            switch (_inlineCount)
            {
                case 0:
                    _s0 = new Slot { Key = key, Value = value };
                    _inlineCount = 1;
                    return;
                case 1:
                    _s1 = new Slot { Key = key, Value = value };
                    _inlineCount = 2;
                    return;
                case 2:
                    _s2 = new Slot { Key = key, Value = value };
                    _inlineCount = 3;
                    return;
                case 3:
                    _s3 = new Slot { Key = key, Value = value };
                    _inlineCount = 4;
                    return;
                default:
                    _overflow = new Dictionary<string, OptionValue>(8, StringComparer.Ordinal)
                    {
                        [_s0.Key] = _s0.Value,
                        [_s1.Key] = _s1.Value,
                        [_s2.Key] = _s2.Value,
                        [_s3.Key] = _s3.Value,
                        [key] = value
                    };
                    _s0 = default;
                    _s1 = default;
                    _s2 = default;
                    _s3 = default;
                    _inlineCount = 0;
                    return;
            }
        }

        private bool TryGetInternal(string key, out OptionValue value)
        {
            if (_overflow != null)
            {
                return _overflow.TryGetValue(key, out value);
            }

            if (_inlineCount > 0 && string.Equals(_s0.Key, key, StringComparison.Ordinal))
            {
                value = _s0.Value;
                return true;
            }
            if (_inlineCount > 1 && string.Equals(_s1.Key, key, StringComparison.Ordinal))
            {
                value = _s1.Value;
                return true;
            }
            if (_inlineCount > 2 && string.Equals(_s2.Key, key, StringComparison.Ordinal))
            {
                value = _s2.Value;
                return true;
            }
            if (_inlineCount > 3 && string.Equals(_s3.Key, key, StringComparison.Ordinal))
            {
                value = _s3.Value;
                return true;
            }

            value = default;
            return false;
        }
    }
}
