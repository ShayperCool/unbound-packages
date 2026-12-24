// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.IO;
using UnityEditorInternal;
using UnityEngine;

namespace UnityEditor.Recorder
{
    internal abstract class SettingAsset<T> : ScriptableObject where T : SettingAsset<T>
    {
        private static T s_Instance;

        public static T instance
        {
            get
            {
                if (s_Instance == null)
                    LoadOrCreate();
                return s_Instance;
            }
        }

        protected virtual string GetFilePath() => Path.Combine("ProjectSettings", typeof(T).Name + ".asset");

        private static void LoadOrCreate()
        {
            var temp = CreateInstance<T>();
            string path = temp.GetFilePath();
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                try
                {
                    var loaded = InternalEditorUtility.LoadSerializedFileAndForget(path);
                    if (loaded != null && loaded.Length > 0 && loaded[0] is T existing)
                    {
                        DestroyImmediate(temp);
                        s_Instance = existing;
                        s_Instance.hideFlags = HideFlags.HideAndDontSave;
                        return;
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[Recorder] Failed to load settings asset at '{path}': {ex.Message}");
                }
            }

            s_Instance = temp;
            s_Instance.hideFlags = HideFlags.HideAndDontSave;
        }

        public void Save()
        {
            string path = GetFilePath();
            if (string.IsNullOrEmpty(path))
                return;

            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
                InternalEditorUtility.SaveToSerializedFileAndForget(new UnityEngine.Object[] { this }, path, true);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Recorder] Failed to save settings asset at '{path}': {ex.Message}");
            }
        }
    }
}
