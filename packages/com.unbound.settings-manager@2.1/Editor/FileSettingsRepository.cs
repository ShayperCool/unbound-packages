// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using System.IO;
using UnityEngine;

namespace UnityEditor.SettingsManagement
{
    /// <summary>
    /// JSON file-backed <see cref="ISettingsRepository"/> with lazy initialization, dirty-hash save avoidance,
    /// and automatic persistence on assembly reload and Editor quit.
    /// </summary>
    [Serializable]
    public class FileSettingsRepository : ISettingsRepository
    {
        protected const string k_PackageSettingsDirectory = "ProjectSettings/Packages";
        protected const string k_UserProjectSettingsDirectory = "UserSettings/Packages";

        [SerializeField]
        SettingsDictionary m_Dictionary = new SettingsDictionary();

        readonly string m_Path;
        readonly string m_Name;
        bool m_Initialized;
        Hash128 m_LastSerializedHash;

        public virtual SettingsScope scope => SettingsScope.Project;
        public string path => m_Path;
        public string name => m_Name;

        public FileSettingsRepository(string path)
        {
            m_Path = path;
            m_Name = string.IsNullOrEmpty(path) ? string.Empty : Path.GetFileNameWithoutExtension(path);
            m_Initialized = false;

            AssemblyReloadEvents.beforeAssemblyReload += Save;
            EditorApplication.quitting += Save;
        }

        void Init()
        {
            if (m_Initialized)
                return;

            m_Initialized = true;

            if (TryLoadSavedJson(out string json))
            {
                m_LastSerializedHash = Hash128.Compute(json);
                EditorJsonUtility.FromJsonOverwrite(json, this);
            }

            if (m_Dictionary == null)
                m_Dictionary = new SettingsDictionary();
        }

        public bool TryLoadSavedJson(out string json)
        {
            if (string.IsNullOrEmpty(m_Path) || !File.Exists(m_Path))
            {
                json = string.Empty;
                return false;
            }

            json = File.ReadAllText(m_Path);
            return true;
        }

        public void Save()
        {
            Init();

            bool exists = !string.IsNullOrEmpty(m_Path) && File.Exists(m_Path);
            if (!exists)
            {
                string directory = string.IsNullOrEmpty(m_Path) ? null : Path.GetDirectoryName(m_Path);
                if (string.IsNullOrEmpty(directory))
                {
                    Debug.LogError($"Cannot save settings to invalid path \"{m_Path}\".");
                    return;
                }

                Directory.CreateDirectory(directory);
            }

            string json = EditorJsonUtility.ToJson(this, true);
            Hash128 jsonHash = Hash128.Compute(json);

            if (exists &&
                jsonHash == m_LastSerializedHash &&
                TryLoadSavedJson(out string existingJson) &&
                string.Equals(existingJson, json, StringComparison.Ordinal))
            {
                return;
            }

            if (exists && !AssetDatabase.IsOpenForEdit(m_Path))
            {
                if (!AssetDatabase.MakeEditable(m_Path))
                {
                    Debug.LogWarning($"Could not save settings to \"{m_Path}\" because the file is not open for edit.");
                    return;
                }
            }

            try
            {
                File.WriteAllText(m_Path, json);
                m_LastSerializedHash = jsonHash;
            }
            catch (UnauthorizedAccessException ex)
            {
                Debug.LogWarning($"Could not save settings to \"{m_Path}\": {ex.Message}");
            }
        }

        public void Set<T>(string key, T value)
        {
            if (string.IsNullOrEmpty(key))
                throw new ArgumentNullException(nameof(key));

            Init();
            m_Dictionary.Set(key, value);
        }

        public T Get<T>(string key, T fallback = default(T))
        {
            if (string.IsNullOrEmpty(key))
                throw new ArgumentNullException(nameof(key));

            Init();
            return m_Dictionary.Get(key, fallback);
        }

        public bool ContainsKey<T>(string key)
        {
            Init();
            return m_Dictionary.ContainsKey<T>(key);
        }

        public void Remove<T>(string key)
        {
            Init();
            m_Dictionary.Remove<T>(key);
        }
    }
}
