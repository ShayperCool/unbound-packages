// Clean-room Unbound Input System implementation.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;

namespace UnityEngine.InputSystem.Utilities
{
    public unsafe partial struct NamedValue : IEquatable<NamedValue>
    {
        public const string Separator = ",";

        public string name { get; set; }
        public PrimitiveValue value { get; set; }
        public TypeCode type => value.type;

        public static NamedValue From<TValue>(string name, TValue value) where TValue : struct
        {
            return new NamedValue { name = name, value = PrimitiveValue.From(value) };
        }

        public NamedValue ConvertTo(TypeCode type)
        {
            return new NamedValue { name = name, value = value.ConvertTo(type) };
        }

        public static NamedValue Parse(string str)
        {
            if (string.IsNullOrWhiteSpace(str))
                return default;
            int eq = str.IndexOf('=');
            if (eq < 0)
                return new NamedValue { name = str.Trim(), value = new PrimitiveValue(true) };
            var n = str.Substring(0, eq).Trim();
            var v = str.Substring(eq + 1).Trim();
            return new NamedValue { name = n, value = PrimitiveValue.FromString(v) };
        }

        public static NamedValue[] ParseMultiple(string parameterString)
        {
            if (string.IsNullOrWhiteSpace(parameterString))
                return Array.Empty<NamedValue>();
            var parts = parameterString.Split(',');
            var list = new List<NamedValue>(parts.Length);
            for (int i = 0; i < parts.Length; i++)
            {
                var p = parts[i].Trim();
                if (p.Length > 0)
                    list.Add(Parse(p));
            }
            return list.ToArray();
        }

        public void ApplyToObject(object instance)
        {
            if (instance == null || string.IsNullOrEmpty(name))
                return;
            var t = instance.GetType();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.IgnoreCase;
            var field = t.GetField(name, flags);
            if (field != null)
            {
                field.SetValue(instance, value.ToType(field.FieldType, CultureInfo.InvariantCulture));
                return;
            }
            var prop = t.GetProperty(name, flags);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(instance, value.ToType(prop.PropertyType, CultureInfo.InvariantCulture));
            }
        }

        public static void ApplyAllToObject<TParameterList>(object instance, TParameterList parameters)
            where TParameterList : IEnumerable<NamedValue>
        {
            if (instance == null || parameters == null)
                return;
            foreach (var p in parameters)
                p.ApplyToObject(instance);
        }

        public override string ToString()
        {
            if (string.IsNullOrEmpty(name))
                return string.Empty;
            if (value.isEmpty)
                return name;
            return $"{name}={value}";
        }

        public bool Equals(NamedValue other)
        {
            return string.Equals(name, other.name, StringComparison.OrdinalIgnoreCase) && value == other.value;
        }

        public override bool Equals(object obj) => obj is NamedValue other && Equals(other);
        public override int GetHashCode() => ((name?.ToLowerInvariant().GetHashCode() ?? 0) * 397) ^ value.GetHashCode();

        public static bool operator ==(NamedValue left, NamedValue right) => left.Equals(right);
        public static bool operator !=(NamedValue left, NamedValue right) => !left.Equals(right);
    }
}
