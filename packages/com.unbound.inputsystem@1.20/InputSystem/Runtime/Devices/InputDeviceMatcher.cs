// Clean-room Unbound Input System implementation.
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace UnityEngine.InputSystem.Layouts
{
    public unsafe partial struct InputDeviceMatcher : IEquatable<InputDeviceMatcher>
    {
        private KeyValuePair<string, object>[] m_Patterns;

        public bool empty => m_Patterns == null || m_Patterns.Length == 0;

        public IEnumerable<KeyValuePair<string, object>> patterns =>
            m_Patterns ?? Array.Empty<KeyValuePair<string, object>>();

        public InputDeviceMatcher WithInterface(string pattern, bool supportRegex = true) => With("interface", pattern, supportRegex);
        public InputDeviceMatcher WithDeviceClass(string pattern, bool supportRegex = true) => With("deviceClass", pattern, supportRegex);
        public InputDeviceMatcher WithManufacturer(string pattern, bool supportRegex = true) => With("manufacturer", pattern, supportRegex);
        public InputDeviceMatcher WithManufacturerContains(string noRegExPattern) => With("manufacturer", noRegExPattern, false);
        public InputDeviceMatcher WithProduct(string pattern, bool supportRegex = true) => With("product", pattern, supportRegex);
        public InputDeviceMatcher WithVersion(string pattern, bool supportRegex = true) => With("version", pattern, supportRegex);
        public InputDeviceMatcher WithCapability<TValue>(string path, TValue value) => With(path, value, false);

        private InputDeviceMatcher With(string key, object value, bool supportRegex)
        {
            object stored = value;
            if (supportRegex && value is string s && !string.IsNullOrEmpty(s))
            {
                if (s.IndexOfAny(new[] { '^', '$', '.', '*', '+', '?', '[', ']', '(', ')', '|' }) >= 0)
                    stored = new Regex(s, RegexOptions.IgnoreCase);
            }
            var old = m_Patterns;
            var arr = new KeyValuePair<string, object>((old?.Length ?? 0) + 1 > 0 ? key : key, stored);
            var next = new KeyValuePair<string, object>[(old?.Length ?? 0) + 1];
            if (old != null) Array.Copy(old, next, old.Length);
            next[next.Length - 1] = arr;
            return new InputDeviceMatcher { m_Patterns = next };
        }

        public float MatchPercentage(InputDeviceDescription deviceDescription)
        {
            if (empty) return 0f;
            int matched = 0;
            for (int i = 0; i < m_Patterns.Length; i++)
            {
                var kv = m_Patterns[i];
                string target = null;
                switch (kv.Key)
                {
                    case "interface": target = deviceDescription.interfaceName; break;
                    case "deviceClass": target = deviceDescription.deviceClass; break;
                    case "manufacturer": target = deviceDescription.manufacturer; break;
                    case "product": target = deviceDescription.product; break;
                    case "version": target = deviceDescription.version; break;
                }
                if (target == null) return 0f;
                if (kv.Value is Regex rx)
                {
                    if (!rx.IsMatch(target)) return 0f;
                }
                else if (!string.Equals(target, kv.Value?.ToString(), StringComparison.OrdinalIgnoreCase))
                {
                    return 0f;
                }
                matched++;
            }
            return matched / 6f;
        }

        public static InputDeviceMatcher FromDeviceDescription(InputDeviceDescription deviceDescription)
        {
            var m = new InputDeviceMatcher();
            if (!string.IsNullOrEmpty(deviceDescription.interfaceName)) m = m.WithInterface(deviceDescription.interfaceName, false);
            if (!string.IsNullOrEmpty(deviceDescription.deviceClass)) m = m.WithDeviceClass(deviceDescription.deviceClass, false);
            if (!string.IsNullOrEmpty(deviceDescription.manufacturer)) m = m.WithManufacturer(deviceDescription.manufacturer, false);
            if (!string.IsNullOrEmpty(deviceDescription.product)) m = m.WithProduct(deviceDescription.product, false);
            if (!string.IsNullOrEmpty(deviceDescription.version)) m = m.WithVersion(deviceDescription.version, false);
            return m;
        }

        public bool Equals(InputDeviceMatcher other)
        {
            if (m_Patterns == other.m_Patterns) return true;
            if (m_Patterns == null || other.m_Patterns == null || m_Patterns.Length != other.m_Patterns.Length) return false;
            for (int i = 0; i < m_Patterns.Length; i++)
            {
                if (m_Patterns[i].Key != other.m_Patterns[i].Key || !Equals(m_Patterns[i].Value, other.m_Patterns[i].Value))
                    return false;
            }
            return true;
        }

        public override bool Equals(object obj) => obj is InputDeviceMatcher other && Equals(other);
        public override int GetHashCode() => m_Patterns?.Length ?? 0;
        public static bool operator ==(InputDeviceMatcher left, InputDeviceMatcher right) => left.Equals(right);
        public static bool operator !=(InputDeviceMatcher left, InputDeviceMatcher right) => !left.Equals(right);
        public override string ToString() => m_Patterns == null ? "<empty>" : $"{m_Patterns.Length} patterns";

        [Serializable]
        internal partial struct MatcherJson
        {
            public string @interface;
            public string[] interfaces;
            public string deviceClass;
            public string[] deviceClasses;
            public string manufacturer;
            public string manufacturerContains;
            public string[] manufacturers;
            public string product;
            public string[] products;
            public string version;
            public string[] versions;
            public Capability[] capabilities;

            [Serializable]
            internal partial class Capability
            {
                public string path;
                public string value;
            }
        }
    }
}
