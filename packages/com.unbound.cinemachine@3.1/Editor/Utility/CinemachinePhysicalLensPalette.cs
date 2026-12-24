using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Unity.Cinemachine.Editor
{
    [Serializable]
    public sealed partial class CinemachinePhysicalLensPalette : ScriptableObject
    {
        [Serializable]
        public partial struct Preset
        {
            [FormerlySerializedAs("m_Name")]
            public string Name;
            [FormerlySerializedAs("m_FocalLength")]
            public float FocalLength;
            public LensSettings.PhysicalSettings PhysicalProperties;
        }

        public List<Preset> Presets = new List<Preset>();

        private static CinemachinePhysicalLensPalette s_Instance;

        public static CinemachinePhysicalLensPalette InstanceIfExists => s_Instance;
        public static CinemachinePhysicalLensPalette Instance
        {
            get
            {
                if (s_Instance == null)
                    s_Instance = CreateInstance<CinemachinePhysicalLensPalette>();
                return s_Instance;
            }
        }

        public CinemachinePhysicalLensPalette() { }

        public int GetMatchingPreset(Preset p)
        {
            if (Presets == null) return -1;
            for (int i = 0; i < Presets.Count; i++)
            {
                if (Mathf.Approximately(Presets[i].FocalLength, p.FocalLength))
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
