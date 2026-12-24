// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace Unity.AI.Navigation.Editor
{
    internal class NavigationWindow : EditorWindow
    {
        enum Tab
        {
            Areas = 0,
            Agents = 1,
        }

        Tab m_ActiveTab;

        [MenuItem("Window/AI/Navigation", false, 300)]
        internal static void ShowWindow()
        {
            var window = GetWindow<NavigationWindow>("Navigation");
            window.minSize = new Vector2(300f, 320f);
            window.Show();
        }

        void OnGUI()
        {
            m_ActiveTab = (Tab)GUILayout.Toolbar((int)m_ActiveTab, new[] { "Areas", "Agents" });
            EditorGUILayout.Space();

            if (m_ActiveTab == Tab.Areas)
                DrawAreasTab();
            else
                DrawAgentsTab();
        }

        static void DrawAreasTab()
        {
            var names = NavMesh.GetAreaNames();
            for (int i = 0; i < names.Length; i++)
            {
                int area = NavMesh.GetAreaFromName(names[i]);
                float cost = NavMesh.GetAreaCost(area);
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField(names[i], GUILayout.Width(140f));
                    EditorGUILayout.LabelField("Area " + area + " (Cost " + cost + ")");
                }
            }
        }

        static void DrawAgentsTab()
        {
            int count = NavMesh.GetSettingsCount();
            for (int i = 0; i < count; i++)
            {
                var settings = NavMesh.GetSettingsByIndex(i);
                string name = NavMesh.GetSettingsNameFromID(settings.agentTypeID);
                EditorGUILayout.LabelField(
                    string.IsNullOrEmpty(name) ? ("Agent " + settings.agentTypeID) : name,
                    $"Radius={settings.agentRadius:F2}, Height={settings.agentHeight:F2}");
            }
        }
    }
}
