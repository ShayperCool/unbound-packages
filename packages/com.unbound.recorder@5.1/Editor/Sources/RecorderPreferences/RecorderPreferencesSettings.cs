// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System.IO;
using UnityEngine;

namespace UnityEditor.Recorder
{
    internal class RecorderPreferencesSettings : SettingAsset<RecorderPreferencesSettings>
    {
        [SerializeField]
        private bool m_VerboseMode;

        [SerializeField]
        private bool m_ShowGO;

        protected override string GetFilePath() => Path.Combine("UserSettings", "RecorderPreferences.asset");

        public bool VerboseMode
        {
            get => m_VerboseMode;
            set
            {
                if (m_VerboseMode == value)
                    return;
                m_VerboseMode = value;
                Save();
            }
        }

        public bool ShowRecorderGameObject
        {
            get => m_ShowGO;
            set
            {
                if (m_ShowGO == value)
                    return;
                m_ShowGO = value;
                Save();
                SceneHook.UpdateRecorderGameObjectVisibility();
            }
        }
    }
}
