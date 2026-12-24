// MIT License - Copyright (c) 2026 Unbound Contributors
using System;
using UnityEngine;

namespace Cinemachine
{
    [Serializable]
    [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
    public struct LensSettings
    {
        public enum OverrideModes
        {
            None = 0,
            Orthographic = 1,
            Perspective = 2,
            Physical = 3
        }

        public static LensSettings Default = new LensSettings(40f, 10f, 0.1f, 5000f, 0f);

        [Range(1f, 179f)]
        [Tooltip("This is the camera view in vertical degrees. For cinematic people, a 50mm lens on a super-35mm sensor would equal a 19.6 degree FOV")]
        public float FieldOfView;

        [Tooltip("When using an orthographic camera, this defines the half-height, in world coordinates, of the camera view.")]
        public float OrthographicSize;

        [Tooltip("This defines the near region in the renderable range of the camera frustum. Raising this value will stop the game from drawing things near the camera, which can sometimes come in handy. Larger values will also increase your shadow resolution.")]
        public float NearClipPlane;

        [Tooltip("This defines the far region of the renderable range of the camera frustum. Typically you want to set this value as low as possible without cutting off desired distant objects")]
        public float FarClipPlane;

        [Range(-180f, 180f)]
        [Tooltip("Camera Z roll, or tilt, in degrees.")]
        public float Dutch;

        [Tooltip("Allows you to select a different camera mode to apply to the Camera component when Cinemachine activates this Virtual Camera.")]
        public OverrideModes ModeOverride;

        public Vector2 LensShift;
        public Camera.GateFitMode GateFit;
        public float FocusDistance;

        [SerializeField]
        private Vector2 m_SensorSize;

        private bool m_OrthoFromCamera;
        private bool m_PhysicalFromCamera;
        private float m_AspectFromCamera;

        public bool Orthographic
        {
            get => ModeOverride == OverrideModes.Orthographic || (ModeOverride == OverrideModes.None && m_OrthoFromCamera);
            set
            {
                m_OrthoFromCamera = value;
                ModeOverride = value ? OverrideModes.Orthographic : OverrideModes.Perspective;
            }
        }

        public Vector2 SensorSize
        {
            get => m_SensorSize;
            set => m_SensorSize = value;
        }

        public float Aspect
        {
            get
            {
                if (m_AspectFromCamera > 0.0001f)
                    return m_AspectFromCamera;
                if (m_SensorSize.y > 0.0001f)
                    return m_SensorSize.x / m_SensorSize.y;
                return 1f;
            }
        }

        public bool IsPhysicalCamera
        {
            get => ModeOverride == OverrideModes.Physical || (ModeOverride == OverrideModes.None && m_PhysicalFromCamera);
            set
            {
                m_PhysicalFromCamera = value;
                if (value)
                    ModeOverride = OverrideModes.Physical;
                else if (ModeOverride == OverrideModes.Physical)
                    ModeOverride = OverrideModes.None;
            }
        }

        public LensSettings(float verticalFOV, float orthographicSize, float nearClip, float farClip, float dutch)
        {
            FieldOfView = verticalFOV;
            OrthographicSize = orthographicSize;
            NearClipPlane = nearClip;
            FarClipPlane = farClip;
            Dutch = dutch;
            ModeOverride = OverrideModes.None;
            LensShift = Vector2.zero;
            GateFit = Camera.GateFitMode.Horizontal;
            FocusDistance = 10f;
            m_SensorSize = new Vector2(21.946f, 16.002f);
            m_OrthoFromCamera = false;
            m_PhysicalFromCamera = false;
            m_AspectFromCamera = 0f;
        }

        public static LensSettings FromCamera(Camera fromCamera)
        {
            LensSettings lens = Default;
            if (fromCamera != null)
            {
                lens.FieldOfView = fromCamera.fieldOfView;
                lens.OrthographicSize = fromCamera.orthographicSize;
                lens.NearClipPlane = fromCamera.nearClipPlane;
                lens.FarClipPlane = fromCamera.farClipPlane;
                lens.LensShift = fromCamera.lensShift;
                lens.GateFit = fromCamera.gateFit;
                lens.FocusDistance = fromCamera.focusDistance;
                lens.SnapshotCameraReadOnlyProperties(fromCamera);
                if (fromCamera.usePhysicalProperties)
                    lens.ModeOverride = OverrideModes.Physical;
                else if (fromCamera.orthographic)
                    lens.ModeOverride = OverrideModes.Orthographic;
                else
                    lens.ModeOverride = OverrideModes.Perspective;
            }
            return lens;
        }

        public void SnapshotCameraReadOnlyProperties(Camera camera)
        {
            m_OrthoFromCamera = false;
            m_PhysicalFromCamera = false;
            m_AspectFromCamera = 0f;
            if (camera != null)
            {
                m_OrthoFromCamera = camera.orthographic;
                m_PhysicalFromCamera = camera.usePhysicalProperties;
                m_AspectFromCamera = camera.aspect;
                if (m_PhysicalFromCamera)
                    m_SensorSize = camera.sensorSize;
                else if (camera.aspect > 0.0001f)
                    m_SensorSize = new Vector2(camera.aspect, 1f);
            }
        }

        public void SnapshotCameraReadOnlyProperties(ref LensSettings lens)
        {
            m_OrthoFromCamera = lens.m_OrthoFromCamera;
            m_PhysicalFromCamera = lens.m_PhysicalFromCamera;
            m_AspectFromCamera = lens.m_AspectFromCamera;
            if (!IsPhysicalCamera)
                m_SensorSize = lens.m_SensorSize;
        }

        public static LensSettings Lerp(LensSettings lensA, LensSettings lensB, float t)
        {
            t = Mathf.Clamp01(t);
            LensSettings blended = new LensSettings
            {
                FarClipPlane = Mathf.Lerp(lensA.FarClipPlane, lensB.FarClipPlane, t),
                NearClipPlane = Mathf.Lerp(lensA.NearClipPlane, lensB.NearClipPlane, t),
                FieldOfView = Mathf.Lerp(lensA.FieldOfView, lensB.FieldOfView, t),
                OrthographicSize = Mathf.Lerp(lensA.OrthographicSize, lensB.OrthographicSize, t),
                Dutch = Mathf.Lerp(lensA.Dutch, lensB.Dutch, t),
                m_SensorSize = Vector2.Lerp(lensA.m_SensorSize, lensB.m_SensorSize, t),
                LensShift = Vector2.Lerp(lensA.LensShift, lensB.LensShift, t),
                FocusDistance = Mathf.Lerp(lensA.FocusDistance, lensB.FocusDistance, t),
                GateFit = t < 0.5f ? lensA.GateFit : lensB.GateFit,
                ModeOverride = t < 0.5f ? lensA.ModeOverride : lensB.ModeOverride,
                m_OrthoFromCamera = t < 0.5f ? lensA.m_OrthoFromCamera : lensB.m_OrthoFromCamera,
                m_PhysicalFromCamera = t < 0.5f ? lensA.m_PhysicalFromCamera : lensB.m_PhysicalFromCamera,
                m_AspectFromCamera = Mathf.Lerp(lensA.m_AspectFromCamera, lensB.m_AspectFromCamera, t)
            };
            return blended;
        }

        public void Validate()
        {
            FarClipPlane = Mathf.Max(FarClipPlane, NearClipPlane + 0.001f);
            FieldOfView = Mathf.Clamp(FieldOfView, 0.01f, 179f);
            if (!Orthographic)
                NearClipPlane = Mathf.Max(NearClipPlane, 0.001f);
            OrthographicSize = Mathf.Max(OrthographicSize, 0.001f);
            m_SensorSize.x = Mathf.Max(m_SensorSize.x, 0.1f);
            m_SensorSize.y = Mathf.Max(m_SensorSize.y, 0.1f);
            FocusDistance = Mathf.Max(FocusDistance, 0.01f);
        }
    }
}
