// Clean-room DebugDisplaySettings<T> base class with lazy singleton and lighting/post-process defaults.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.Rendering
{
    public abstract partial class DebugDisplaySettings<T> : IDebugDisplaySettings
        where T : IDebugDisplaySettings, new()
    {
        protected readonly HashSet<IDebugDisplaySettingsData> m_Settings = new HashSet<IDebugDisplaySettingsData>();

        private static readonly Lazy<T> s_Instance = new Lazy<T>(() =>
        {
            var inst = new T();
            inst.Reset();
            return inst;
        });

        public static T Instance => s_Instance.Value;

        public virtual bool AreAnySettingsActive
        {
            get
            {
                foreach (var setting in m_Settings)
                {
                    if (setting != null && setting.AreAnySettingsActive)
                        return true;
                }
                return false;
            }
        }

        public virtual bool IsPostProcessingAllowed
        {
            get
            {
                foreach (var setting in m_Settings)
                {
                    if (setting != null && !setting.IsPostProcessingAllowed)
                        return false;
                }
                return true;
            }
        }

        public virtual bool IsLightingActive
        {
            get
            {
                foreach (var setting in m_Settings)
                {
                    if (setting != null && !setting.IsLightingActive)
                        return false;
                }
                return true;
            }
        }

        protected TData Add<TData>(TData newData) where TData : IDebugDisplaySettingsData
        {
            if (newData != null)
                m_Settings.Add(newData);
            return newData;
        }

        IDebugDisplaySettingsData IDebugDisplaySettings.Add(IDebugDisplaySettingsData newData)
        {
            if (newData != null)
                m_Settings.Add(newData);
            return newData;
        }

        public void ForEach(Action<IDebugDisplaySettingsData> onExecute)
        {
            if (onExecute == null)
                return;
            foreach (var setting in m_Settings)
            {
                if (setting != null)
                    onExecute(setting);
            }
        }

        public virtual void Reset()
        {
            m_Settings.Clear();
        }

        public virtual bool TryGetScreenClearColor(ref Color color)
        {
            foreach (var setting in m_Settings)
            {
                if (setting != null && setting.TryGetScreenClearColor(ref color))
                    return true;
            }
            return false;
        }
    }
}
