using System;
using UnityEngine;

namespace Unity.Cinemachine
{
    [Serializable]
    public partial struct LegacyLensSettings
    {
        public float FieldOfView;
        public float OrthographicSize;
        public float NearClipPlane;
        public float FarClipPlane;
        public float Dutch;
        public LensSettings.OverrideModes ModeOverride;
        public Vector2 LensShift;
        public Camera.GateFitMode GateFit;
        public float FocusDistance;
        public int Iso;
        public float ShutterSpeed;
        public float Aperture;
        public int BladeCount;
        public Vector2 Curvature;
        public float BarrelClipping;
        public float Anamorphism;
        [HideInInspector]
        public Vector2 m_SensorSize;

        public static LegacyLensSettings Default
        {
            get
            {
                var l = default(LegacyLensSettings);
                l.SetFromLensSettings(LensSettings.Default);
                return l;
            }
        }

        public void SetFromLensSettings(LensSettings src)
        {
            FieldOfView = src.FieldOfView;
            OrthographicSize = src.OrthographicSize;
            NearClipPlane = src.NearClipPlane;
            FarClipPlane = src.FarClipPlane;
            Dutch = src.Dutch;
            ModeOverride = src.ModeOverride;
            GateFit = src.PhysicalProperties.GateFit;
            m_SensorSize = src.PhysicalProperties.SensorSize;
            LensShift = src.PhysicalProperties.LensShift;
            FocusDistance = src.PhysicalProperties.FocusDistance;
            Iso = src.PhysicalProperties.Iso;
            ShutterSpeed = src.PhysicalProperties.ShutterSpeed;
            Aperture = src.PhysicalProperties.Aperture;
            BladeCount = src.PhysicalProperties.BladeCount;
            Curvature = src.PhysicalProperties.Curvature;
            BarrelClipping = src.PhysicalProperties.BarrelClipping;
            Anamorphism = src.PhysicalProperties.Anamorphism;
        }

        public LensSettings ToLensSettings()
        {
            LensSettings l = LensSettings.Default;
            if (FieldOfView > 0.01f) l.FieldOfView = FieldOfView;
            if (OrthographicSize > 0.001f) l.OrthographicSize = OrthographicSize;
            if (NearClipPlane > 0f) l.NearClipPlane = NearClipPlane;
            if (FarClipPlane > NearClipPlane) l.FarClipPlane = FarClipPlane;
            l.Dutch = Dutch;
            l.ModeOverride = ModeOverride;
            l.PhysicalProperties.GateFit = GateFit;
            if (m_SensorSize.x > 0f && m_SensorSize.y > 0f) l.PhysicalProperties.SensorSize = m_SensorSize;
            l.PhysicalProperties.LensShift = LensShift;
            if (FocusDistance > 0f) l.PhysicalProperties.FocusDistance = FocusDistance;
            if (Iso > 0) l.PhysicalProperties.Iso = Iso;
            if (ShutterSpeed > 0f) l.PhysicalProperties.ShutterSpeed = ShutterSpeed;
            if (Aperture > 0f) l.PhysicalProperties.Aperture = Aperture;
            if (BladeCount >= 3) l.PhysicalProperties.BladeCount = BladeCount;
            l.PhysicalProperties.Curvature = Curvature;
            l.PhysicalProperties.BarrelClipping = BarrelClipping;
            l.PhysicalProperties.Anamorphism = Anamorphism;
            return l;
        }

        public void Validate()
        {
            var l = ToLensSettings();
            l.Validate();
            SetFromLensSettings(l);
        }
    }
}
