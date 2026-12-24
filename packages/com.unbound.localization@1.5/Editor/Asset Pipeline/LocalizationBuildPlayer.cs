// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0114, CS0169, CS0618, CS0649
using System;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Localization;
using UnityEngine.Localization.Settings;

namespace UnityEditor.Localization
{
    internal partial class LocalizationBuildPlayer : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            var activeSettings = LocalizationEditorSettings.ActiveLocalizationSettings;
            if (activeSettings == null)
                return;

            var preloaded = PlayerSettings.GetPreloadedAssets();
            if (preloaded != null)
            {
                for (int i = 0; i < preloaded.Length; i++)
                {
                    if (preloaded[i] == activeSettings)
                        return;
                }
            }

            int oldLen = preloaded != null ? preloaded.Length : 0;
            var updated = new UnityEngine.Object[oldLen + 1];
            if (oldLen > 0)
                Array.Copy(preloaded, updated, oldLen);
            updated[oldLen] = activeSettings;
            PlayerSettings.SetPreloadedAssets(updated);
        }
    }
}
