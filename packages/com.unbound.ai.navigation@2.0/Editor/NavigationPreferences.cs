// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System.Collections.Generic;
using UnityEditor;

namespace Unity.AI.Navigation.Editor
{
    internal class NavigationPreferencesProvider : SettingsProvider
    {
        const string k_SettingsPath = "Preferences/AI Navigation";

        public NavigationPreferencesProvider(string path, SettingsScope scope, IEnumerable<string> keywords = null)
            : base(path, scope, keywords)
        {
        }

        [SettingsProvider]
        internal static SettingsProvider CreateNavigationPreferencesProvider()
        {
            return new NavigationPreferencesProvider(
                k_SettingsPath,
                SettingsScope.User,
                new[] { "AI", "Navigation", "NavMesh", "HeightMesh", "Opacity" });
        }

        public override void OnGUI(string searchContext)
        {
            EditorGUILayout.LabelField("AI Navigation Preferences", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Configure scene visualization defaults for AI Navigation components.", MessageType.Info);
        }
    }
}
