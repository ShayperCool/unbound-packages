// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using UnityEditor.Presets;
using UnityEngine;

namespace UnityEditor.Recorder
{
    public class RecorderControllerSettingsPreset : ScriptableObject
    {
        [SerializeField]
        private Preset m_Model;

        [SerializeField]
        private List<Preset> m_RecorderPresets = new List<Preset>();

        public RecorderControllerSettingsPreset()
        {
        }

        public static void SaveAtPath(RecorderControllerSettings model, string path)
        {
            if (model == null)
                throw new ArgumentNullException(nameof(model));
            if (string.IsNullOrEmpty(path))
                throw new ArgumentException("Preset asset path cannot be empty.", nameof(path));

            var presetAsset = CreateInstance<RecorderControllerSettingsPreset>();
            presetAsset.m_Model = new Preset(model) { name = "ControllerSettingsPreset" };
            presetAsset.m_RecorderPresets = new List<Preset>();

            AssetDatabase.CreateAsset(presetAsset, path);
            AssetDatabase.AddObjectToAsset(presetAsset.m_Model, presetAsset);

            int index = 0;
            foreach (var rec in model.RecorderSettings)
            {
                if (rec == null)
                    continue;
                var recPreset = new Preset(rec) { name = string.IsNullOrEmpty(rec.name) ? ("RecorderPreset_" + index) : rec.name };
                presetAsset.m_RecorderPresets.Add(recPreset);
                AssetDatabase.AddObjectToAsset(recPreset, presetAsset);
                index++;
            }

            EditorUtility.SetDirty(presetAsset);
            AssetDatabase.SaveAssets();
        }

        public void ApplyTo(RecorderControllerSettings prefs)
        {
            if (prefs == null)
                return;

            if (m_Model != null)
                m_Model.ApplyTo(prefs);

            prefs.ClearRecorders(destroyInstances: true);

            if (m_RecorderPresets == null)
                return;

            for (int i = 0; i < m_RecorderPresets.Count; i++)
            {
                var recPreset = m_RecorderPresets[i];
                if (recPreset == null)
                    continue;

                var type = ResolveType(recPreset.GetTargetFullTypeName());
                if (type == null || !typeof(RecorderSettings).IsAssignableFrom(type))
                    continue;

                var instance = CreateInstance(type) as RecorderSettings;
                if (instance == null)
                    continue;

                recPreset.ApplyTo(instance);
                prefs.AddRecorderSettings(instance);
            }
        }

        private static Type ResolveType(string fullTypeName)
        {
            if (string.IsNullOrEmpty(fullTypeName))
                return null;

            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                var t = assemblies[i].GetType(fullTypeName, throwOnError: false);
                if (t != null)
                    return t;
            }
            return null;
        }
    }
}
