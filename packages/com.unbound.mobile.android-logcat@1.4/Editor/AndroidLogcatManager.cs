// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using UnityEditor;

namespace Unity.Android.Logcat
{
    internal class AndroidLogcatManager : ScriptableSingleton<AndroidLogcatManager>
    {
        private AndroidLogcatRuntimeBase m_Runtime;

        internal AndroidLogcatRuntimeBase Runtime
        {
            get
            {
                if (m_Runtime == null && AndroidBridge.AndroidExtensionsInstalled)
                {
                    m_Runtime = new AndroidLogcatRuntime();
                    m_Runtime.Initialize();
                }

                return m_Runtime;
            }
        }

        private void OnEnable()
        {
            if (m_Runtime == null && AndroidBridge.AndroidExtensionsInstalled)
            {
                m_Runtime = new AndroidLogcatRuntime();
                m_Runtime.Initialize();
            }
        }

        private void OnDisable()
        {
            if (m_Runtime != null)
            {
                m_Runtime.Shutdown();
                m_Runtime = null;
            }
        }
    }
}
