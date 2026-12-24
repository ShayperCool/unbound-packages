// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using UnityEngine;

namespace UnityEditor.Polybrush
{
    [Serializable]
    internal class PlacementSettings
    {
        [SerializeField]
        private float m_Strength = 1f;

        [SerializeField]
        private Vector3 m_RotationRangeMin = Vector3.zero;

        [SerializeField]
        private Vector3 m_RotationRangeMax = new Vector3(0f, 360f, 0f);

        [SerializeField]
        private Vector3 m_ScaleRangeMin = Vector3.one;

        [SerializeField]
        private Vector3 m_ScaleRangeMax = Vector3.one;

        [SerializeField]
        private Vector2 m_UniformScale = new Vector2(1f, 1f);

        [SerializeField]
        private bool m_UniformBool = true;

        [SerializeField]
        private bool m_XRotationBool = false;

        [SerializeField]
        private bool m_YRotationBool = true;

        [SerializeField]
        private bool m_ZRotationBool = false;

        [SerializeField]
        private bool m_XScaleBool = false;

        [SerializeField]
        private bool m_YScaleBool = false;

        [SerializeField]
        private bool m_ZScaleBool = false;

        internal float strength
        {
            get => m_Strength;
            set => m_Strength = Mathf.Clamp01(value);
        }

        internal Vector3 rotationRangeMin
        {
            get => m_RotationRangeMin;
            set => m_RotationRangeMin = value;
        }

        internal Vector3 rotationRangeMax
        {
            get => m_RotationRangeMax;
            set => m_RotationRangeMax = value;
        }

        internal Vector3 scaleRangeMin
        {
            get => m_ScaleRangeMin;
            set => m_ScaleRangeMin = value;
        }

        internal Vector3 scaleRangeMax
        {
            get => m_ScaleRangeMax;
            set => m_ScaleRangeMax = value;
        }

        internal Vector2 uniformScale
        {
            get => m_UniformScale;
            set => m_UniformScale = value;
        }

        internal bool useUniformScale
        {
            get => m_UniformBool;
            set => m_UniformBool = value;
        }

        internal bool randomizeXRotation
        {
            get => m_XRotationBool;
            set => m_XRotationBool = value;
        }

        internal bool randomizeYRotation
        {
            get => m_YRotationBool;
            set => m_YRotationBool = value;
        }

        internal bool randomizeZRotation
        {
            get => m_ZRotationBool;
            set => m_ZRotationBool = value;
        }

        internal bool randomizeXScale
        {
            get => m_XScaleBool;
            set => m_XScaleBool = value;
        }

        internal bool randomizeYScale
        {
            get => m_YScaleBool;
            set => m_YScaleBool = value;
        }

        internal bool randomizeZScale
        {
            get => m_ZScaleBool;
            set => m_ZScaleBool = value;
        }

        internal Quaternion SampleRotation(Quaternion baseOrientation)
        {
            float rx = m_XRotationBool ? UnityEngine.Random.Range(m_RotationRangeMin.x, m_RotationRangeMax.x) : 0f;
            float ry = m_YRotationBool ? UnityEngine.Random.Range(m_RotationRangeMin.y, m_RotationRangeMax.y) : 0f;
            float rz = m_ZRotationBool ? UnityEngine.Random.Range(m_RotationRangeMin.z, m_RotationRangeMax.z) : 0f;
            return baseOrientation * Quaternion.Euler(rx, ry, rz);
        }

        internal Vector3 SampleScale(Vector3 baseScale)
        {
            if (m_UniformBool)
            {
                float s = UnityEngine.Random.Range(m_UniformScale.x, m_UniformScale.y);
                return baseScale * s;
            }

            float sx = m_XScaleBool ? UnityEngine.Random.Range(m_ScaleRangeMin.x, m_ScaleRangeMax.x) : 1f;
            float sy = m_YScaleBool ? UnityEngine.Random.Range(m_ScaleRangeMin.y, m_ScaleRangeMax.y) : 1f;
            float sz = m_ZScaleBool ? UnityEngine.Random.Range(m_ScaleRangeMin.z, m_ScaleRangeMax.z) : 1f;
            return new Vector3(baseScale.x * sx, baseScale.y * sy, baseScale.z * sz);
        }

        internal PlacementSettings Clone()
        {
            return new PlacementSettings
            {
                m_Strength = m_Strength,
                m_RotationRangeMin = m_RotationRangeMin,
                m_RotationRangeMax = m_RotationRangeMax,
                m_ScaleRangeMin = m_ScaleRangeMin,
                m_ScaleRangeMax = m_ScaleRangeMax,
                m_UniformScale = m_UniformScale,
                m_UniformBool = m_UniformBool,
                m_XRotationBool = m_XRotationBool,
                m_YRotationBool = m_YRotationBool,
                m_ZRotationBool = m_ZRotationBool,
                m_XScaleBool = m_XScaleBool,
                m_YScaleBool = m_YScaleBool,
                m_ZScaleBool = m_ZScaleBool
            };
        }
    }

    [Serializable]
    internal class PrefabAndSettings
    {
        [SerializeField]
        internal GameObject gameObject;

        [SerializeField]
        internal PlacementSettings settings = new PlacementSettings();

        [SerializeField]
        internal string name;

        internal PrefabAndSettings()
        {
            settings = new PlacementSettings();
        }

        internal PrefabAndSettings(GameObject prefab)
        {
            gameObject = prefab;
            name = prefab != null ? prefab.name : string.Empty;
            settings = new PlacementSettings();
        }
    }
}
