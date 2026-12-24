using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Unity.Cinemachine.Editor
{
    [Serializable]
    public sealed partial class CinemachineLensPalette : ScriptableObject
    {
        [Serializable]
        public partial struct Preset
        {
            [FormerlySerializedAs("m_Name")]
            public string Name;
            [FormerlySerializedAs("m_FieldOfView")]
            public float VerticalFOV;
        }

        public List<Preset> Presets = new List<Preset>();

        private static CinemachineLensPalette s_Instance;

        public static CinemachineLensPalette InstanceIfExists => s_Instance;
        public static CinemachineLensPalette Instance
        {
            get
            {
                if (s_Instance == null)
                    s_Instance = CreateInstance<CinemachineLensPalette>();
                return s_Instance;
            }
        }

        public CinemachineLensPalette() { }

        public int GetMatchingPreset(float verticalFOV)
        {
            if (Presets == null) return -1;
            for (int i = 0; i < Presets.Count; i++)
            {
                if (Mathf.Approximately(Presets[i].VerticalFOV, verticalFOV))
                    return i;
            }
            return -1;
        }

        public int GetPresetIndex(string presetName)
        {
            if (Presets == null) return -1;
            for (int i = 0; i < Presets.Count; i++)
            {
                if (Presets[i].Name == presetName)
                    return i;
            }
            return -1;
        }
    }
}
