using System;
using System.Collections.Generic;
using System.Globalization;

namespace Unity.Services.Core.Configuration.Editor
{
    public class ConfigurationBuilder
    {
        private readonly Dictionary<string, ConfigurationEntry> _entries = new Dictionary<string, ConfigurationEntry>(StringComparer.Ordinal);

        internal ConfigurationBuilder()
        {
        }

        public ConfigurationBuilder SetBool(string key, bool value, bool isReadOnly = false)
        {
            return SetString(key, value ? "True" : "False", isReadOnly);
        }

        public ConfigurationBuilder SetInt(string key, int value, bool isReadOnly = false)
        {
            return SetString(key, value.ToString(CultureInfo.InvariantCulture), isReadOnly);
        }

        public ConfigurationBuilder SetFloat(string key, float value, bool isReadOnly = false)
        {
            return SetString(key, value.ToString(CultureInfo.InvariantCulture), isReadOnly);
        }

        public ConfigurationBuilder SetString(string key, string value, bool isReadOnly = false)
        {
            if (string.IsNullOrEmpty(key))
            {
                throw new ArgumentException("Configuration key cannot be null or empty.", nameof(key));
            }

            if (_entries.TryGetValue(key, out var existing))
            {
                if (existing.IsReadOnly)
                {
                    return this;
                }
            }

            _entries[key] = new ConfigurationEntry(value, isReadOnly);
            return this;
        }

        public bool TryGetBool(string key, out bool value)
        {
            if (TryGetString(key, out string raw) && bool.TryParse(raw, out value))
            {
                return true;
            }
            value = default;
            return false;
        }

        public bool TryGetInt(string key, out int value)
        {
            if (TryGetString(key, out string raw) &&
                int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
            {
                return true;
            }
            value = default;
            return false;
        }

        public bool TryGetFloat(string key, out float value)
        {
            if (TryGetString(key, out string raw) &&
                float.TryParse(raw, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out value))
            {
                return true;
            }
            value = default;
            return false;
        }

        public bool TryGetString(string key, out string value)
        {
            if (key != null && _entries.TryGetValue(key, out var entry))
            {
                value = entry.Value;
                return true;
            }
            value = default;
            return false;
        }

        internal SerializableProjectConfiguration BuildSerializable()
        {
            var keys = new string[_entries.Count];
            var values = new ConfigurationEntry[_entries.Count];
            int idx = 0;
            foreach (var kv in _entries)
            {
                keys[idx] = kv.Key;
                values[idx] = kv.Value;
                idx++;
            }
            return new SerializableProjectConfiguration { Keys = keys, Values = values };
        }
    }
}
