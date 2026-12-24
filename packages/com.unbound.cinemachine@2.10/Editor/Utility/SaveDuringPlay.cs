// MIT License - Copyright (c) 2026 Unbound Contributors
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SaveDuringPlay
{
    [InitializeOnLoad]
    public class SaveDuringPlay
    {
        public delegate void OnHotSaveDelegate();
        public static OnHotSaveDelegate OnHotSave;
        public static string kEnabledKey = "Cinemachine_SaveDuringPlay_Enabled";

        public static bool Enabled
        {
            get => EditorPrefs.GetBool(kEnabledKey, false);
            set => EditorPrefs.SetBool(kEnabledKey, value);
        }

        private static readonly Dictionary<int, string> s_SavedStates = new Dictionary<int, string>();

        static SaveDuringPlay()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (!Enabled)
                return;

            if (state == PlayModeStateChange.ExitingPlayMode)
            {
                SaveAllMarkedObjects();
            }
            else if (state == PlayModeStateChange.EnteredEditMode)
            {
                RestoreAllMarkedObjects();
                OnHotSave?.Invoke();
            }
        }

        private static void SaveAllMarkedObjects()
        {
            s_SavedStates.Clear();
            var behaviours = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            for (int i = 0; i < behaviours.Length; ++i)
            {
                var mb = behaviours[i];
                if (mb == null)
                    continue;
                if (Attribute.IsDefined(mb.GetType(), typeof(Cinemachine.SaveDuringPlayAttribute), true))
                    s_SavedStates[mb.GetInstanceID()] = EditorJsonUtility.ToJson(mb);
            }
        }

        private static void RestoreAllMarkedObjects()
        {
            if (s_SavedStates.Count == 0)
                return;
            var behaviours = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            for (int i = 0; i < behaviours.Length; ++i)
            {
                var mb = behaviours[i];
                if (mb != null && s_SavedStates.TryGetValue(mb.GetInstanceID(), out string json))
                {
                    Undo.RecordObject(mb, "Save During Play");
                    EditorJsonUtility.FromJsonOverwrite(json, mb);
                    EditorUtility.SetDirty(mb);
                }
            }
            s_SavedStates.Clear();
        }
    }
}
