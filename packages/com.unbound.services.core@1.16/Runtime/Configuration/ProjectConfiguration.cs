using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Unity.Services.Core.Configuration.Internal;
using UnityEngine;

namespace Unity.Services.Core.Configuration
{
    internal sealed class ProjectConfiguration : IProjectConfiguration
    {
        private readonly Dictionary<string, ConfigurationEntry> _entries;

        public ProjectConfiguration(Dictionary<string, ConfigurationEntry> entries)
        {
            _entries = entries ?? new Dictionary<string, ConfigurationEntry>(StringComparer.Ordinal);
        }

        public static ProjectConfiguration Create(InitializationOptions options)
        {
            var entries = new Dictionary<string, ConfigurationEntry>(16, StringComparer.Ordinal);

            // Optional build-time config file: check StreamingAssets first, then Resources fallback.
            string buildConfigJson = TryLoadBuildTimeConfigJson();
            if (!string.IsNullOrEmpty(buildConfigJson))
            {
                try
                {
                    var serializable = JsonUtility.FromJson<SerializableProjectConfiguration>(buildConfigJson);
                    if (serializable.Keys != null && serializable.Values != null)
                    {
                        int len = Math.Min(serializable.Keys.Length, serializable.Values.Length);
                        for (int i = 0; i < len; i++)
                        {
                            string key = serializable.Keys[i];
                            var val = serializable.Values[i];
                            if (!string.IsNullOrEmpty(key) && val != null)
                            {
                                entries[key] = val;
                            }
                        }
                    }
                }
                catch (Exception)
                {
                    // Ignore malformed optional configuration file.
                }
            }

            if (options != null)
            {
                options.ForEachEntry((key, val) =>
                {
                    if (string.IsNullOrEmpty(key))
                    {
                        return;
                    }
                    if (entries.TryGetValue(key, out var existing))
                    {
                        existing.TrySetValue(val);
                    }
                    else
                    {
                        entries[key] = new ConfigurationEntry(val, isReadOnly: false);
                    }
                });
            }

            return new ProjectConfiguration(entries);
        }

        private static string TryLoadBuildTimeConfigJson()
        {
            try
            {
                string streamingPath = Application.streamingAssetsPath;
                if (!string.IsNullOrEmpty(streamingPath) && !streamingPath.Contains("://"))
                {
                    string configPath = Path.Combine(streamingPath, "UnityServicesProjectConfiguration.json");
                    if (File.Exists(configPath))
                    {
                        return File.ReadAllText(configPath);
                    }
                }
            }
            catch (Exception)
            {
                // Ignore inaccessible StreamingAssets paths on sandboxed platforms.
            }

            try
            {
                var textAsset = Resources.Load<TextAsset>("UnityServicesProjectConfiguration");
                if (textAsset != null && !string.IsNullOrEmpty(textAsset.text))
                {
                    return textAsset.text;
                }
            }
            catch (Exception)
            {
                // Ignore if Resources lookup is unavailable.
            }

            return null;
        }

        public bool GetBool(string key, bool defaultValue = false)
        {
            string raw = GetString(key, null);
            if (raw != null && bool.TryParse(raw, out bool parsed))
            {
                return parsed;
            }
            return defaultValue;
        }

        public int GetInt(string key, int defaultValue = 0)
        {
            string raw = GetString(key, null);
            if (raw != null && int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
            {
                return parsed;
            }
            return defaultValue;
        }

        public float GetFloat(string key, float defaultValue = 0)
        {
            string raw = GetString(key, null);
            if (raw != null && float.TryParse(raw, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out float parsed))
            {
                return parsed;
            }
            return defaultValue;
        }

        public string GetString(string key, string defaultValue = null)
        {
            if (key != null && _entries.TryGetValue(key, out var entry))
            {
                return entry.Value ?? defaultValue;
            }
            return defaultValue;
        }
    }

    internal sealed class CloudProjectId : ICloudProjectId
    {
        public string GetCloudProjectId() => Application.cloudProjectId;
    }

    internal sealed class ExternalUserId : IExternalUserId
    {
        public string UserId => UnityServices.ExternalUserId;

        public event Action<string> UserIdChanged
        {
            add => UnityServices.ExternalUserIdChanged += value;
            remove => UnityServices.ExternalUserIdChanged -= value;
        }
    }
}
