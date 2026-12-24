// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Collections.Generic;
using Unity.Services.Analytics.Internal;

namespace Unity.Services.Analytics
{
    internal enum ParameterKind : byte
    {
        String = 0,
        Bool = 1,
        Int = 2,
        Long = 3,
        Float = 4,
        Double = 5,
    }

    internal readonly struct ParameterValue
    {
        public readonly ParameterKind Kind;
        public readonly string StringValue;
        public readonly long LongValue;
        public readonly double DoubleValue;

        private ParameterValue(ParameterKind kind, string stringValue, long longValue, double doubleValue)
        {
            Kind = kind;
            StringValue = stringValue;
            LongValue = longValue;
            DoubleValue = doubleValue;
        }

        public static ParameterValue FromString(string value) =>
            new ParameterValue(ParameterKind.String, value, 0L, 0.0);

        public static ParameterValue FromBool(bool value) =>
            new ParameterValue(ParameterKind.Bool, null, value ? 1L : 0L, 0.0);

        public static ParameterValue FromInt(int value) =>
            new ParameterValue(ParameterKind.Int, null, value, 0.0);

        public static ParameterValue FromLong(long value) =>
            new ParameterValue(ParameterKind.Long, null, value, 0.0);

        public static ParameterValue FromFloat(float value) =>
            new ParameterValue(ParameterKind.Float, null, 0L, value);

        public static ParameterValue FromDouble(double value) =>
            new ParameterValue(ParameterKind.Double, null, 0L, value);

        public object ToBoxedObject()
        {
            switch (Kind)
            {
                case ParameterKind.String:
                    return StringValue;
                case ParameterKind.Bool:
                    return LongValue != 0L;
                case ParameterKind.Int:
                    return (int)LongValue;
                case ParameterKind.Long:
                    return LongValue;
                case ParameterKind.Float:
                    return (float)DoubleValue;
                case ParameterKind.Double:
                    return DoubleValue;
                default:
                    return null;
            }
        }
    }

    public abstract class Event
    {
        internal readonly string EventName;
        internal readonly Dictionary<string, ParameterValue> Parameters;

        protected Event(string name)
        {
            EventName = name;
            Parameters = new Dictionary<string, ParameterValue>(8);
        }

        protected void SetParameter(string name, bool value)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }

            Parameters[name] = ParameterValue.FromBool(value);
        }

        protected void SetParameter(string name, int value)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }

            Parameters[name] = ParameterValue.FromInt(value);
        }

        protected void SetParameter(string name, long value)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }

            Parameters[name] = ParameterValue.FromLong(value);
        }

        protected void SetParameter(string name, float value)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }

            Parameters[name] = ParameterValue.FromFloat(value);
        }

        protected void SetParameter(string name, double value)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }

            Parameters[name] = ParameterValue.FromDouble(value);
        }

        protected void SetParameter(string name, string value)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }

            Parameters[name] = ParameterValue.FromString(value);
        }

        protected bool ParameterHasBeenSet(string name)
        {
            return name != null && Parameters.ContainsKey(name);
        }

        public virtual void Validate()
        {
        }

        public virtual void Reset()
        {
            Parameters.Clear();
        }

        internal virtual void SerializeParameters(BufferX writer)
        {
            foreach (KeyValuePair<string, ParameterValue> entry in Parameters)
            {
                ParameterValue val = entry.Value;
                writer.WriteParameter(entry.Key, in val);
            }
        }
    }
}
