// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;

namespace UnityEditor.SettingsManagement
{
    /// <summary>
    /// Non-generic interface for strongly-typed cached Editor settings.
    /// </summary>
    public interface IUserSetting
    {
        string key { get; }
        string settingsRepositoryName { get; }
        Type type { get; }
        SettingsScope scope { get; }
        Settings settings { get; }

        object GetValue();
        object GetDefaultValue();
        void SetValue(object value, bool saveProjectSettingsImmediately = false);
        void ApplyModifiedProperties();
        void Reset(bool saveProjectSettingsImmediately = false);
        void Delete(bool saveProjectSettingsImmediately = false);
    }

    /// <summary>
    /// Lazily-initialized, cached, strongly-typed setting backed by a <see cref="Settings"/> coordinator.
    /// </summary>
    public class UserSetting<T> : IUserSetting
    {
        static readonly UserSettingsRepository s_FallbackUserRepository = new UserSettingsRepository();

        readonly Settings m_Settings;
        readonly string m_Key;
        readonly string m_Repository;
        readonly SettingsScope m_Scope;

        T m_Value;
        T m_DefaultValue;
        bool m_Initialized;

        public string key => m_Key;
        public string settingsRepositoryName => m_Repository;
        public Type type => typeof(T);
        public SettingsScope scope => m_Scope;
        public Settings settings => m_Settings;

        public T defaultValue
        {
            get
            {
                Init();
                return ValueWrapper<T>.DeepCopy(m_DefaultValue);
            }
        }

        public T value
        {
            get
            {
                if (!m_Initialized)
                    Init();
                return m_Value;
            }
            set => SetValue(value, false);
        }

        public UserSetting(Settings settings, string key, T value, SettingsScope scope = SettingsScope.Project)
            : this(settings, null, key, value, scope)
        {
        }

        public UserSetting(Settings settings, string repository, string key, T value, SettingsScope scope = SettingsScope.Project)
        {
            m_Settings = settings;
            m_Repository = repository;
            m_Key = key;
            m_Value = value;
            m_DefaultValue = value;
            m_Scope = scope;
            m_Initialized = false;
        }

        void Init()
        {
            if (m_Initialized)
                return;

            if (m_Settings == null && m_Scope == SettingsScope.Project)
            {
                throw new Exception(
                    $"UserSetting \"{m_Key}\" with Project scope cannot be initialized because its Settings instance is null.");
            }

            m_Initialized = true;
            m_DefaultValue = ValueWrapper<T>.DeepCopy(m_Value);

            if (m_Settings != null)
            {
                if (m_Settings.ContainsKey<T>(m_Key, m_Scope))
                    m_Value = m_Settings.Get<T>(m_Key, m_Scope);
                else
                    m_Settings.Set(m_Key, m_Value, m_Scope);
            }
            else
            {
                if (s_FallbackUserRepository.ContainsKey<T>(m_Key))
                    m_Value = s_FallbackUserRepository.Get<T>(m_Key);
                else
                    s_FallbackUserRepository.Set(m_Key, m_Value);
            }
        }

        public object GetValue()
        {
            return value;
        }

        public object GetDefaultValue()
        {
            return defaultValue;
        }

        public void SetValue(T value, bool saveProjectSettingsImmediately = false)
        {
            Init();
            m_Value = value;

            if (m_Settings != null)
            {
                m_Settings.Set(m_Key, m_Value, m_Scope);
                if (saveProjectSettingsImmediately)
                    m_Settings.Save();
            }
            else
            {
                s_FallbackUserRepository.Set(m_Key, m_Value);
            }
        }

        public void SetValue(object value, bool saveProjectSettingsImmediately = false)
        {
            if (value != null && !(value is T))
            {
                throw new ArgumentException(
                    $"Setting \"{m_Key}\" expects a value of type {typeof(T)} (received {value.GetType()}).",
                    nameof(value));
            }

            SetValue((T)value, saveProjectSettingsImmediately);
        }

        public void ApplyModifiedProperties()
        {
            Init();

            if (m_Settings != null)
            {
                m_Settings.Set(m_Key, m_Value, m_Scope);
                m_Settings.Save();
            }
            else
            {
                s_FallbackUserRepository.Set(m_Key, m_Value);
            }
        }

        public void Reset(bool saveProjectSettingsImmediately = false)
        {
            SetValue(defaultValue, saveProjectSettingsImmediately);
        }

        public void Delete(bool saveProjectSettingsImmediately = false)
        {
            if (m_Settings != null)
                m_Settings.DeleteKey<T>(m_Key, m_Scope);
            else if (m_Scope == SettingsScope.User)
                s_FallbackUserRepository.Remove<T>(m_Key);

            m_Value = ValueWrapper<T>.DeepCopy(m_DefaultValue);
            m_Initialized = false;
        }

        public static implicit operator T(UserSetting<T> pref)
        {
            return pref.value;
        }

        public override string ToString()
        {
            return $"{m_Scope} setting. Key: {m_Key}  Value: {value}";
        }
    }
}
