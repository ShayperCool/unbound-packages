// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using UnityEditor;
using UnityEditor.AI;
using UnityEngine;
using UnityEngine.AI;

namespace Unity.AI.Navigation.Editor
{
    public static class NavMeshComponentsGUIUtility
    {
        public static void AreaPopup(string labelName, SerializedProperty areaProperty)
        {
            if (areaProperty == null)
                return;

            var areaNames = NavMesh.GetAreaNames();
            int currentArea = areaProperty.intValue;
            int selectedIndex = -1;

            for (int i = 0; i < areaNames.Length; i++)
            {
                if (NavMesh.GetAreaFromName(areaNames[i]) == currentArea)
                {
                    selectedIndex = i;
                    break;
                }
            }

            var options = new string[areaNames.Length + 2];
            Array.Copy(areaNames, options, areaNames.Length);
            options[areaNames.Length] = string.Empty;
            options[areaNames.Length + 1] = "Open Area Settings...";

            EditorGUI.BeginChangeCheck();
            EditorGUI.showMixedValue = areaProperty.hasMultipleDifferentValues;
            int nextIndex = EditorGUILayout.Popup(labelName, selectedIndex, options);
            EditorGUI.showMixedValue = false;

            if (EditorGUI.EndChangeCheck())
            {
                if (nextIndex >= 0 && nextIndex < areaNames.Length)
                {
                    int mappedArea = NavMesh.GetAreaFromName(areaNames[nextIndex]);
                    if (mappedArea >= 0)
                        areaProperty.intValue = mappedArea;
                }
                else if (nextIndex == areaNames.Length + 1)
                {
                    NavMeshEditorHelpers.OpenAreaSettings();
                }
            }
        }

        public static void AgentTypePopup(string labelName, SerializedProperty agentTypeID)
        {
            if (agentTypeID == null)
                return;

            int count = NavMesh.GetSettingsCount();
            var names = new string[count + 2];
            int currentId = agentTypeID.intValue;
            int selectedIndex = -1;

            for (int i = 0; i < count; i++)
            {
                int id = NavMesh.GetSettingsByIndex(i).agentTypeID;
                string name = NavMesh.GetSettingsNameFromID(id);
                names[i] = string.IsNullOrEmpty(name) ? ("Agent " + id) : name;
                if (id == currentId)
                    selectedIndex = i;
            }

            names[count] = string.Empty;
            names[count + 1] = "Open Agent Settings...";

            bool isValid = selectedIndex != -1;
            EditorGUI.BeginChangeCheck();
            EditorGUI.showMixedValue = agentTypeID.hasMultipleDifferentValues;
            int nextIndex = EditorGUILayout.Popup(labelName, selectedIndex, names);
            EditorGUI.showMixedValue = false;

            if (EditorGUI.EndChangeCheck())
            {
                if (nextIndex >= 0 && nextIndex < count)
                {
                    agentTypeID.intValue = NavMesh.GetSettingsByIndex(nextIndex).agentTypeID;
                }
                else if (nextIndex == count + 1)
                {
                    NavMeshEditorHelpers.OpenAgentSettings(currentId);
                }
            }

            if (!isValid && !agentTypeID.hasMultipleDifferentValues)
            {
                EditorGUILayout.HelpBox("Agent type is missing from project navigation settings.", MessageType.Warning);
            }
        }

        public static void AgentMaskPopup(string labelName, SerializedProperty agentMask)
        {
            if (agentMask == null)
                return;

            int count = NavMesh.GetSettingsCount();
            var names = new string[count];
            int maskBits = 0;

            bool isAll = agentMask.arraySize == 1 && agentMask.GetArrayElementAtIndex(0).intValue == -1;
            if (isAll)
            {
                maskBits = -1;
            }

            for (int i = 0; i < count; i++)
            {
                int id = NavMesh.GetSettingsByIndex(i).agentTypeID;
                string name = NavMesh.GetSettingsNameFromID(id);
                names[i] = string.IsNullOrEmpty(name) ? ("Agent " + id) : name;

                if (!isAll && ContainsAgentId(agentMask, id))
                    maskBits |= 1 << i;
            }

            EditorGUI.BeginChangeCheck();
            EditorGUI.showMixedValue = agentMask.hasMultipleDifferentValues;
            int nextMask = EditorGUILayout.MaskField(labelName, maskBits, names);
            EditorGUI.showMixedValue = false;

            if (EditorGUI.EndChangeCheck())
            {
                agentMask.ClearArray();
                int allBits = count >= 32 ? -1 : ((1 << count) - 1);
                if (nextMask == -1 || (count > 0 && (nextMask & allBits) == allBits))
                {
                    agentMask.arraySize = 1;
                    agentMask.GetArrayElementAtIndex(0).intValue = -1;
                }
                else
                {
                    int write = 0;
                    for (int i = 0; i < count; i++)
                    {
                        if ((nextMask & (1 << i)) != 0)
                        {
                            agentMask.InsertArrayElementAtIndex(write);
                            agentMask.GetArrayElementAtIndex(write).intValue = NavMesh.GetSettingsByIndex(i).agentTypeID;
                            write++;
                        }
                    }
                }
            }
        }

        public static GameObject CreateAndSelectGameObject(string suggestedName, GameObject parent)
        {
            string objectName = string.IsNullOrEmpty(suggestedName) ? "GameObject" : suggestedName;
            var go = new GameObject(objectName);

            if (parent != null)
            {
                go.transform.SetParent(parent.transform, false);
                go.layer = parent.layer;
            }

            GameObjectUtility.EnsureUniqueNameForSibling(go);
            Undo.RegisterCreatedObjectUndo(go, "Create " + go.name);
            Selection.activeGameObject = go;
            return go;
        }

        static bool ContainsAgentId(SerializedProperty agentMask, int agentId)
        {
            int size = agentMask.arraySize;
            for (int i = 0; i < size; i++)
            {
                if (agentMask.GetArrayElementAtIndex(i).intValue == agentId)
                    return true;
            }
            return false;
        }
    }
}
