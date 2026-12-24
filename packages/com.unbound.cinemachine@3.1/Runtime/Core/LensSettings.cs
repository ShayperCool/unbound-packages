using System;
using UnityEngine;

namespace Unity.Cinemachine
{
    [Serializable]
    public partial struct LensSettings
    {
        public float FieldOfView;
        public float OrthographicSize;
        public float NearClipPlane;
        public float FarClipPlane;
        public float Dutch;
        public OverrideModes ModeOverride;
        public PhysicalSettings PhysicalProperties;

        private bool m_OrthoFromCamera;
        private bool m_PhysicalFromCamera;
        private float m_Aspect;

        public enum OverrideModes
        {
            None = 0,
            Orthographic = 1,
            Perspective = 2,
            Physical = 3,
        }

        [Serializable]
        public partial struct PhysicalSettings
        {
            public Camera.GateFitMode GateFit;
            public Vector2 SensorSize;
            public Vector2 LensShift;
            public float FocusDistance;
            public int Iso;
            public float ShutterSpeed;
            public float Aperture;
            public int BladeCount;
            public Vector2 Curvature;
            public float BarrelClipping;
            public float Anamorphism;
        }

        public static LensSettings Default => new LensSettings
        {
            FieldOfView = 40f,
            OrthographicSize = 10f,
            NearClipPlane = 0.1f,
            FarClipPlane = 5000f,
            Dutch = 0f,
            ModeOverride = OverrideModes.None,
            PhysicalProperties = new PhysicalSettings
            {
                GateFit = Camera.GateFitMode.Horizontal,
                SensorSize = new Vector2(21.946f, 16.002f),
                LensShift = Vector2.zero,
                FocusDistance = 10f,
                Iso = 200,
                ShutterSpeed = 0.005f,
                Aperture = 16f,
                BladeCount = 5,
                Curvature = new Vector2(2f, 11f),
                BarrelClipping = 0.25f,
                Anamorphism = 0f,
            },
            m_Aspect = 1f,
        };

        public bool Orthographic => ModeOverride == OverrideModes.Orthographic || (ModeOverride == OverrideModes.None && m_OrthoFromCamera);
        public bool IsPhysicalCamera => ModeOverride == OverrideModes.Physical || (ModeOverride == OverrideModes.None && m_PhysicalFromCamera);
        public float Aspect => m_Aspect > 0f ? m_Aspect : 1f;

        public static LensSettings FromCamera(Camera fromCamera)
        {
            LensSettings lens = Default;
            if (fromCamera != null)
            {
                lens.FieldOfView = fromCamera.fieldOfView;
                lens.OrthographicSize = fromCamera.orthographicSize;
                lens.NearClipPlane = fromCamera.nearClipPlane;
                lens.FarClipPlane = fromCamera.farClipPlane;
                lens.m_OrthoFromCamera = fromCamera.orthographic;
                lens.m_PhysicalFromCamera = fromCamera.usePhysicalProperties;
                lens.m_Aspect = fromCamera.aspect > 0f ? fromCamera.aspect : 1f;
                lens.PhysicalProperties.GateFit = fromCamera.gateFit;
                lens.PhysicalProperties.SensorSize = fromCamera.sensorSize;
                lens.PhysicalProperties.LensShift = fromCamera.lensShift;
                lens.PhysicalProperties.FocusDistance = fromCamera.focusDistance;
                lens.PhysicalProperties.Iso = fromCamera.iso;
                lens.PhysicalProperties.ShutterSpeed = fromCamera.shutterSpeed;
                lens.PhysicalProperties.Aperture = fromCamera.aperture;
                lens.PhysicalProperties.BladeCount = fromCamera.bladeCount;
                lens.PhysicalProperties.Curvature = fromCamera.curvature;
                lens.PhysicalProperties.BarrelClipping = fromCamera.barrelClipping;
                lens.PhysicalProperties.Anamorphism = fromCamera.anamorphism;
            }
            return lens;
        }

        public void PullInheritedPropertiesFromCamera(Camera camera)
        {
            if (camera != null)
            {
                m_Aspect = camera.aspect > 0f ? camera.aspect : 1f;
                if (ModeOverride == OverrideModes.None)
                {
                    m_OrthoFromCamera = camera.orthographic;
                    m_PhysicalFromCamera = camera.usePhysicalProperties;
                }
            }
        }

        public void CopyCameraMode(ref LensSettings fromLens)
        {
            m_OrthoFromCamera = fromLens.m_OrthoFromCamera;
            m_PhysicalFromCamera = fromLens.m_PhysicalFromCamera;
            m_Aspect = fromLens.m_Aspect;
            if (ModeOverride == OverrideModes.None)
                ModeOverride = fromLens.ModeOverride;
        }

        public static LensSettings Lerp(LensSettings lensA, LensSettings lensB, float t)
        {
            lensA.Lerp(in lensB, t);
            return lensA;
        }

        public void Lerp(in LensSettings lensB, float t)
        {
            t = Mathf.Clamp01(t);
            FarClipPlane = Mathf.Lerp(FarClipPlane, lensB.FarClipPlane, t);
            NearClipPlane = Mathf.Lerp(NearClipPlane, lensB.NearClipPlane, t);
            FieldOfView = Mathf.Lerp(FieldOfView, lensB.FieldOfView, t);
            OrthographicSize = Mathf.Lerp(OrthographicSize, lensB.OrthographicSize, t);
            Dutch = Mathf.Lerp(Dutch, lensB.Dutch, t);
            m_Aspect = Mathf.Lerp(Aspect, lensB.Aspect, t);

            PhysicalProperties.SensorSize = Vector2.Lerp(PhysicalProperties.SensorSize, lensB.PhysicalProperties.SensorSize, t);
            PhysicalProperties.LensShift = Vector2.Lerp(PhysicalProperties.LensShift, lensB.PhysicalProperties.LensShift, t);
            PhysicalProperties.FocusDistance = Mathf.Lerp(PhysicalProperties.FocusDistance, lensB.PhysicalProperties.FocusDistance, t);
            PhysicalProperties.Iso = Mathf.RoundToInt(Mathf.Lerp(PhysicalProperties.Iso, lensB.PhysicalProperties.Iso, t));
            PhysicalProperties.ShutterSpeed = Mathf.Lerp(PhysicalProperties.ShutterSpeed, lensB.PhysicalProperties.ShutterSpeed, t);
            PhysicalProperties.Aperture = Mathf.Lerp(PhysicalProperties.Aperture, lensB.PhysicalProperties.Aperture, t);
            PhysicalProperties.BladeCount = Mathf.RoundToInt(Mathf.Lerp(PhysicalProperties.BladeCount, lensB.PhysicalProperties.BladeCount, t));
            PhysicalProperties.Curvature = Vector2.Lerp(PhysicalProperties.Curvature, lensB.PhysicalProperties.Curvature, t);
            PhysicalProperties.BarrelClipping = Mathf.Lerp(PhysicalProperties.BarrelClipping, lensB.PhysicalProperties.BarrelClipping, t);
            PhysicalProperties.Anamorphism = Mathf.Lerp(PhysicalProperties.Anamorphism, lensB.PhysicalProperties.Anamorphism, t);

            if (t >= 0.5f)
            {
                ModeOverride = lensB.ModeOverride;
                m_OrthoFromCamera = lensB.m_OrthoFromCamera;
                m_PhysicalFromCamera = lensB.m_PhysicalFromCamera;
                PhysicalProperties.GateFit = lensB.PhysicalProperties.GateFit;
            }
        }

        public void Validate()
        {
            FarClipPlane = Mathf.Max(FarClipPlane, NearClipPlane + 0.001f);
            FieldOfView = Mathf.Clamp(FieldOfView, 0.01f, 179f);
            OrthographicSize = Mathf.Max(OrthographicSize, 0.001f);
            if (PhysicalProperties.SensorSize.x <= 0f) PhysicalProperties.SensorSize.x = 21.946f;
            if (PhysicalProperties.SensorSize.y <= 0f) PhysicalProperties.SensorSize.y = 16.002f;
            PhysicalProperties.FocusDistance = Mathf.Max(PhysicalProperties.FocusDistance, 0.01f);
            PhysicalProperties.Aperture = Mathf.Clamp(PhysicalProperties.Aperture, 0.7f, 32f);
            PhysicalProperties.BladeCount = Mathf.Clamp(PhysicalProperties.BladeCount, 3, 11);
            PhysicalProperties.Iso = Mathf.Max(PhysicalProperties.Iso, 1);
            PhysicalProperties.ShutterSpeed = Mathf.Max(PhysicalProperties.ShutterSpeed, 1e-6f);
        }

        public static bool AreEqual(ref LensSettings a, ref LensSettings b)
        {
            return Mathf.Approximately(a.NearClipPlane, b.NearClipPlane)
                && Mathf.Approximately(a.FarClipPlane, b.FarClipPlane)
                && Mathf.Approximately(a.OrthographicSize, b.OrthographicSize)
                && Mathf.Approximately(a.FieldOfView, b.FieldOfView)
                && Mathf.Approximately(a.Dutch, b.Dutch)
                && a.ModeOverride == b.ModeOverride
                && a.Orthographic == b.Orthographic
                && a.IsPhysicalCamera == b.IsPhysicalCamera
                && a.PhysicalProperties.GateFit == b.PhysicalProperties.GateFit
                && a.PhysicalProperties.SensorSize == b.PhysicalProperties.SensorSize
                && a.PhysicalProperties.LensShift == b.PhysicalProperties.LensShift
                && Mathf.Approximately(a.PhysicalProperties.FocusDistance, b.PhysicalProperties.FocusDistance)
                && a.PhysicalProperties.Iso == b.PhysicalProperties.Iso
                && Mathf.Approximately(a.PhysicalProperties.ShutterSpeed, b.PhysicalProperties.ShutterSpeed)
                && Mathf.Approximately(a.PhysicalProperties.Aperture, b.PhysicalProperties.Aperture)
                && a.PhysicalProperties.BladeCount == b.PhysicalProperties.BladeCount
                && a.PhysicalProperties.Curvature == b.PhysicalProperties.Curvature
                && Mathf.Approximately(a.PhysicalProperties.BarrelClipping, b.PhysicalProperties.BarrelClipping)
                && Mathf.Approximately(a.PhysicalProperties.Anamorphism, b.PhysicalProperties.Anamorphism);
        }
    }
}
