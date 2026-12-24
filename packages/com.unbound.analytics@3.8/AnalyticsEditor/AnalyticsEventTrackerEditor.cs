// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using UnityEngine;
using UnityEngine.Analytics;

namespace UnityEditor.Analytics
{
    public delegate void ShowServiceMenu();

    [CustomEditor(typeof(AnalyticsEventTracker))]
    public class AnalyticsEventTrackerEditor : Editor
    {
        public static readonly float k_LeftLabelMargin = 100f;
        public static readonly float k_LeftListMargin = 40f;
        public static readonly float k_LineMargin = 2f;
        public static readonly float k_MinRightColumnPercentage = 0.42f;

        public static ShowServiceMenu serviceMenu = ShowServiceMenuPost2020;

        public AnalyticsEventTrackerEditor()
        {
        }

        public static void SetServiceMenuDelegate(bool isOldEditor)
        {
            serviceMenu = isOldEditor
                ? (ShowServiceMenu)ShowServiceMenuPre2020
                : ShowServiceMenuPost2020;
        }

        public static void ShowServiceMenuPre2020()
        {
        }

        public static void ShowServiceMenuPost2020()
        {
        }

        public static float StandardFieldX(Rect position)
        {
            return position.width * k_MinRightColumnPercentage;
        }

        public static float StandardFieldWidth(Rect position)
        {
            return position.x + position.width - StandardFieldX(position);
        }

        public override void OnInspectorGUI()
        {
            if (serializedObject == null)
                return;

            serializedObject.Update();

            SerializedProperty triggerProp = serializedObject.FindProperty("m_Trigger");
            if (triggerProp != null)
                EditorGUILayout.PropertyField(triggerProp, true);

            SerializedProperty payloadProp = serializedObject.FindProperty("m_EventPayload");
            if (payloadProp != null)
                EditorGUILayout.PropertyField(payloadProp, true);

            serializedObject.ApplyModifiedProperties();
        }
    }

    [InitializeOnLoad]
    public class AnalyticsImporter
    {
        static AnalyticsImporter()
        {
        }

        public AnalyticsImporter()
        {
        }
    }
}
