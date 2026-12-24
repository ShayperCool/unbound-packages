// MIT License - Copyright (c) 2026 Unbound Engine Contributors

namespace UnityEditor.SettingsManagement
{
    /// <summary>
    /// User-scoped settings repository backed directly by <see cref="EditorPrefs"/>.
    /// </summary>
    public class UserSettingsRepository : ISettingsRepository
    {
        public SettingsScope scope => SettingsScope.User;
        public string name => "EditorPrefs";
        public string path => string.Empty;

        public UserSettingsRepository()
        {
        }

        static string FormatKey<T>(string key)
        {
            return typeof(T).FullName + "::" + key;
        }

        public void Save()
        {
            // EditorPrefs mutations are persisted immediately on Set/Remove.
        }

        public void Set<T>(string key, T value)
        {
            string prefKey = FormatKey<T>(key);
            if (typeof(T) == typeof(string))
                EditorPrefs.SetString(prefKey, (string)(object)value);
            else if (typeof(T) == typeof(bool))
                EditorPrefs.SetBool(prefKey, (bool)(object)value);
            else if (typeof(T) == typeof(float))
                EditorPrefs.SetFloat(prefKey, (float)(object)value);
            else if (typeof(T) == typeof(int))
                EditorPrefs.SetInt(prefKey, (int)(object)value);
            else
                EditorPrefs.SetString(prefKey, ValueWrapper<T>.Serialize(value));
        }

        public T Get<T>(string key, T fallback = default(T))
        {
            string prefKey = FormatKey<T>(key);
            if (!EditorPrefs.HasKey(prefKey))
                return fallback;

            if (typeof(T) == typeof(string))
                return (T)(object)EditorPrefs.GetString(prefKey, (string)(object)fallback);
            if (typeof(T) == typeof(bool))
                return (T)(object)EditorPrefs.GetBool(prefKey, (bool)(object)fallback);
            if (typeof(T) == typeof(float))
                return (T)(object)EditorPrefs.GetFloat(prefKey, (float)(object)fallback);
            if (typeof(T) == typeof(int))
                return (T)(object)EditorPrefs.GetInt(prefKey, (int)(object)fallback);

            try
            {
                return ValueWrapper<T>.Deserialize(EditorPrefs.GetString(prefKey));
            }
            catch
            {
                return fallback;
            }
        }

        public bool ContainsKey<T>(string key)
        {
            return EditorPrefs.HasKey(FormatKey<T>(key));
        }

        public void Remove<T>(string key)
        {
            EditorPrefs.DeleteKey(FormatKey<T>(key));
        }
    }
}
