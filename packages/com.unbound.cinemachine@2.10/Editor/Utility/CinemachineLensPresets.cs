// MIT License - Copyright (c) 2026 Unbound Contributors
using System;
using UnityEditor;
using UnityEngine;

namespace Cinemachine.Editor
{
    [Serializable]
    [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
    public sealed class CinemachineLensPresets : ScriptableObject
    {
        [Serializable]
        [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
        public struct Preset
        {
            [Tooltip("The name of the preset, displayed in the dropdown")]
            public string m_Name;

            [Tooltip("This is the camera view in vertical degrees.")]
            [Range(1f, 179f)]
            public float m_FieldOfView;
        }

        [Serializable]
        [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
        public struct PhysicalPreset
        {
            [Tooltip("The name of the preset, displayed in the dropdown")]
            public string m_Name;

            [Tooltip("The simulated focal length of the lens, in millimeters.")]
            public float m_FocalLength;

            public Vector2 LensShift;
        }

        [Tooltip("The array containing Preset definitions, for non-physical cameras")]
        public Preset[] m_Presets = new Preset[]
        {
            new Preset { m_Name = "21mm", m_FieldOfView = 59.5f },
            new Preset { m_Name = "35mm", m_FieldOfView = 37.8f },
            new Preset { m_Name = "50mm", m_FieldOfView = 27.0f },
            new Preset { m_Name = "85mm", m_FieldOfView = 16.1f },
            new Preset { m_Name = "135mm", m_FieldOfView = 10.1f }
        };

        [Tooltip("The array containing Preset definitions, for physical cameras")]
        public PhysicalPreset[] m_PhysicalPresets = new PhysicalPreset[]
        {
            new PhysicalPreset { m_Name = "21mm", m_FocalLength = 21f },
            new PhysicalPreset { m_Name = "35mm", m_FocalLength = 35f },
            new PhysicalPreset { m_Name = "50mm", m_FocalLength = 50f },
            new PhysicalPreset { m_Name = "85mm", m_FocalLength = 85f },
            new PhysicalPreset { m_Name = "135mm", m_FocalLength = 135f }
        };

        private static CinemachineLensPresets s_Instance;

        public static CinemachineLensPresets InstanceIfExists
        {
            get
            {
                if (s_Instance == null)
                {
                    string[] guids = AssetDatabase.FindAssets("t:CinemachineLensPresets");
                    if (guids != null && guids.Length > 0)
                        s_Instance = AssetDatabase.LoadAssetAtPath<CinemachineLensPresets>(AssetDatabase.GUIDToAssetPath(guids[0]));
                }
                return s_Instance;
            }
        }

        public static CinemachineLensPresets Instance
        {
            get
            {
                if (InstanceIfExists == null)
                    s_Instance = CreateInstance<CinemachineLensPresets>();
                return s_Instance;
            }
        }

        public int GetMatchingPreset(float verticalFOV)
        {
            if (m_Presets != null)
            {
                for (int i = 0; i < m_Presets.Length; ++i)
                {
                    if (Mathf.Approximately(m_Presets[i].m_FieldOfView, verticalFOV))
                        return i;
                }
            }
            return -1;
        }

        public int GetMatchingPhysicalPreset(float focalLength)
        {
            if (m_PhysicalPresets != null)
            {
                for (int i = 0; i < m_PhysicalPresets.Length; ++i)
                {
                    if (Mathf.Approximately(m_PhysicalPresets[i].m_FocalLength, focalLength))
                        return i;
                }
            }
            return -1;
        }
    }
}
