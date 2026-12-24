// MIT License - Copyright (c) 2026 Unbound Contributors
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Cinemachine.Editor
{
    public class CinemachineVirtualCameraBaseEditor<T> : BaseEditor<T> where T : CinemachineVirtualCameraBase
    {
        public static class Styles
        {
            public static GUIContent addExtensionLabel = new GUIContent("Add Extension", "Add a CinemachineExtension to this virtual camera");
            public static GUIContent virtualCameraChildrenInfoMsg = new GUIContent("Child virtual cameras are controlled by this manager camera.");
        }

        private Type[] mExtensionTypes;
        private string[] mExtensionNames;

        protected virtual void OnEnable()
        {
            BuildExtensionMenu();
        }

        protected virtual void OnDisable()
        {
        }

        protected override List<string> GetExcludedPropertiesInInspector()
        {
            var excluded = base.GetExcludedPropertiesInInspector();
            GetExcludedPropertiesInInspector(excluded);
            return excluded;
        }

        protected override void GetExcludedPropertiesInInspector(List<string> excluded)
        {
            base.GetExcludedPropertiesInInspector(excluded);
            if (Target != null && Target.m_ExcludedPropertiesInInspector != null)
            {
                for (int i = 0; i < Target.m_ExcludedPropertiesInInspector.Length; ++i)
                {
                    string prop = Target.m_ExcludedPropertiesInInspector[i];
                    if (!string.IsNullOrEmpty(prop) && !excluded.Contains(prop))
                        excluded.Add(prop);
                }
            }
        }

        public override void OnInspectorGUI()
        {
            BeginInspector();
            DrawHeaderInInspector();
            DrawRemainingPropertiesInInspector();
            DrawExtensionsWidgetInInspector();
        }

        protected void DrawHeaderInInspector()
        {
            DrawCameraStatusInInspector();
            DrawGlobalControlsInInspector();
        }

        protected void DrawCameraStatusInInspector()
        {
            if (Target == null)
                return;

            bool isLive = CinemachineCore.Instance.IsLive(Target);
            bool isSolo = CinemachineBrain.SoloCamera == (ICinemachineCamera)Target;

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Status: " + (isLive ? "Live" : "Standby"), EditorStyles.boldLabel);
            Color prevBg = GUI.backgroundColor;
            if (isSolo)
                GUI.backgroundColor = CinemachineBrain.GetSoloGUIColor();
            if (GUILayout.Button("Solo", GUILayout.Width(60f)))
            {
                CinemachineBrain.SoloCamera = isSolo ? null : Target;
                InspectorUtility.RepaintGameView();
            }
            GUI.backgroundColor = prevBg;
            EditorGUILayout.EndHorizontal();
        }

        protected void DrawGlobalControlsInInspector()
        {
            EditorGUILayout.BeginHorizontal();
            bool saveDuringPlay = SaveDuringPlay.SaveDuringPlay.Enabled;
            bool nextSave = EditorGUILayout.ToggleLeft("Save During Play", saveDuringPlay);
            if (nextSave != saveDuringPlay)
                SaveDuringPlay.SaveDuringPlay.Enabled = nextSave;
            EditorGUILayout.EndHorizontal();
        }

        protected void DrawTargetsInInspector(SerializedProperty followTarget, SerializedProperty lookAtTarget)
        {
            if (followTarget != null)
                DrawPropertyInInspector(followTarget);
            if (lookAtTarget != null)
                DrawPropertyInInspector(lookAtTarget);
        }

        protected void DrawLensSettingsInInspector(SerializedProperty property)
        {
            if (property != null)
                DrawPropertyInInspector(property);
        }

        protected void DrawExtensionsWidgetInInspector()
        {
            if (Target == null || mExtensionNames == null || mExtensionNames.Length <= 1)
                return;

            EditorGUILayout.Space();
            int selection = EditorGUILayout.Popup(Styles.addExtensionLabel, 0, mExtensionNames);
            if (selection > 0 && selection - 1 < mExtensionTypes.Length)
            {
                Type extType = mExtensionTypes[selection - 1];
                Undo.AddComponent(Target.gameObject, extType);
            }
        }

        private void BuildExtensionMenu()
        {
            var types = new List<Type>();
            var names = new List<string> { "(select)" };
            foreach (var t in Utility.ReflectionHelpers.GetTypesInAllDependentAssemblies(
                type => !type.IsAbstract && typeof(CinemachineExtension).IsAssignableFrom(type)))
            {
                types.Add(t);
                names.Add(InspectorUtility.NicifyClassName(t.Name));
            }
            mExtensionTypes = types.ToArray();
            mExtensionNames = names.ToArray();
        }
    }
}
