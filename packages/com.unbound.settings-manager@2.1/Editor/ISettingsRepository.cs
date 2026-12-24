// MIT License - Copyright (c) 2026 Unbound Engine Contributors

namespace UnityEditor.SettingsManagement
{
    /// <summary>
    /// Contract for a settings persistence repository.
    /// </summary>
    public interface ISettingsRepository
    {
        SettingsScope scope { get; }
        string name { get; }
        string path { get; }

        void Save();
        void Set<T>(string key, T value);
        T Get<T>(string key, T fallback = default(T));
        bool ContainsKey<T>(string key);
        void Remove<T>(string key);
    }
}
