// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace UnityEditor.XR.LegacyInputHelpers
{
    /// <summary>
    /// User-selected tracking origin preference for <see cref="CameraOffset"/>.
    /// </summary>
    public enum UserRequestedTrackingMode
    {
        Default = 0,
        Device = 1,
        Floor = 2,
    }

    /// <summary>
    /// Configures XR tracking origin mode and vertical camera floor offset for an XR rig.
    /// </summary>
    [AddComponentMenu("XR/Camera Offset")]
    public class CameraOffset : MonoBehaviour
    {
        private const float k_DefaultCameraYOffset = 1.36144f;
        private static readonly List<XRInputSubsystem> s_InputSubsystems = new List<XRInputSubsystem>();

        [SerializeField]
        private GameObject m_CameraFloorOffsetObject = null;

        [SerializeField]
        private UserRequestedTrackingMode m_RequestedTrackingMode = UserRequestedTrackingMode.Default;

        [SerializeField]
        private TrackingOriginModeFlags m_TrackingOriginMode = TrackingOriginModeFlags.Unknown;

#pragma warning disable 618
        [SerializeField]
        private TrackingSpaceType m_TrackingSpace = TrackingSpaceType.Stationary;
#pragma warning restore 618

        [SerializeField]
        private float m_CameraYOffset = k_DefaultCameraYOffset;

        private bool m_CameraInitialized = false;
        private bool m_CameraInitializing = false;
        private Coroutine m_InitializeCoroutine = null;
        private Action<XRInputSubsystem> m_TrackingOriginUpdatedHandler;

        public GameObject cameraFloorOffsetObject
        {
            get => m_CameraFloorOffsetObject != null ? m_CameraFloorOffsetObject : null;
            set
            {
                m_CameraFloorOffsetObject = value;
                MoveOffsetHeight();
            }
        }

        public UserRequestedTrackingMode requestedTrackingMode
        {
            get => m_RequestedTrackingMode;
            set
            {
                m_RequestedTrackingMode = value;
                TryInitializeCamera();
            }
        }

        public TrackingOriginModeFlags TrackingOriginMode
        {
            get => m_TrackingOriginMode;
            set
            {
                m_TrackingOriginMode = value;
                TryInitializeCamera();
            }
        }

#pragma warning disable 618
        [Obsolete("CameraOffset.trackingSpace is obsolete.  Please use CameraOffset.trackingOriginMode.")]
        public TrackingSpaceType trackingSpace
        {
            get
            {
                return m_TrackingOriginMode == TrackingOriginModeFlags.Floor
                    ? TrackingSpaceType.RoomScale
                    : TrackingSpaceType.Stationary;
            }
            set
            {
                m_TrackingSpace = value;
                if (value == TrackingSpaceType.RoomScale)
                {
                    m_TrackingOriginMode = TrackingOriginModeFlags.Floor;
                    m_RequestedTrackingMode = UserRequestedTrackingMode.Floor;
                }
                else
                {
                    m_TrackingOriginMode = TrackingOriginModeFlags.Device;
                    m_RequestedTrackingMode = UserRequestedTrackingMode.Device;
                }
                TryInitializeCamera();
            }
        }
#pragma warning restore 618

        public float cameraYOffset
        {
            get => m_CameraYOffset;
            set
            {
                m_CameraYOffset = value;
                MoveOffsetHeight();
            }
        }

        private void Awake()
        {
            if (m_CameraFloorOffsetObject == null)
            {
                Debug.LogWarning("No camera container specified for XR Rig, using attached GameObject");
                m_CameraFloorOffsetObject = gameObject;
            }
        }

        private void Start()
        {
            TryInitializeCamera();
        }

        private void OnValidate()
        {
            UpgradeTrackingSpaceToTrackingOriginMode();
            TryInitializeCamera();
        }

        private void OnDisable()
        {
            if (m_InitializeCoroutine != null)
            {
                StopCoroutine(m_InitializeCoroutine);
                m_InitializeCoroutine = null;
            }
            m_CameraInitializing = false;
        }

        private void OnDestroy()
        {
            if (m_TrackingOriginUpdatedHandler != null)
            {
                SubsystemManager.GetSubsystems(s_InputSubsystems);
                int count = s_InputSubsystems.Count;
                for (int i = 0; i < count; i++)
                {
                    XRInputSubsystem subsystem = s_InputSubsystems[i];
                    if (subsystem != null)
                    {
                        subsystem.trackingOriginUpdated -= m_TrackingOriginUpdatedHandler;
                    }
                }
                m_TrackingOriginUpdatedHandler = null;
            }
        }

        private void UpgradeTrackingSpaceToTrackingOriginMode()
        {
#pragma warning disable 618
            if (m_TrackingOriginMode == TrackingOriginModeFlags.Unknown && m_TrackingSpace <= TrackingSpaceType.RoomScale)
            {
                switch (m_TrackingSpace)
                {
                    case TrackingSpaceType.RoomScale:
                        m_TrackingOriginMode = TrackingOriginModeFlags.Floor;
                        break;
                    case TrackingSpaceType.Stationary:
                        m_TrackingOriginMode = TrackingOriginModeFlags.Device;
                        break;
                }
                m_TrackingSpace = (TrackingSpaceType)3;
            }
#pragma warning restore 618
        }

        private void TryInitializeCamera()
        {
            m_CameraInitialized = SetupCamera();
            if (!m_CameraInitialized && !m_CameraInitializing && Application.isPlaying && isActiveAndEnabled)
            {
                m_InitializeCoroutine = StartCoroutine(RepeatInitializeCamera());
            }
        }

        private IEnumerator RepeatInitializeCamera()
        {
            m_CameraInitializing = true;
            while (!m_CameraInitialized)
            {
                yield return null;
                if (!m_CameraInitialized)
                {
                    m_CameraInitialized = SetupCamera();
                }
            }
            m_CameraInitializing = false;
            m_InitializeCoroutine = null;
        }

        private bool SetupCamera()
        {
            SubsystemManager.GetSubsystems(s_InputSubsystems);
            int count = s_InputSubsystems.Count;
            if (count != 0)
            {
                bool allInitialized = true;
                for (int i = 0; i < count; i++)
                {
                    XRInputSubsystem subsystem = s_InputSubsystems[i];
                    if (subsystem != null)
                    {
                        allInitialized &= SetupCamera(subsystem);
                    }
                }
                return allInitialized;
            }

            SetupCameraLegacy(m_RequestedTrackingMode);
            return true;
        }

        private bool SetupCamera(XRInputSubsystem subsystem)
        {
            if (subsystem == null)
            {
                return false;
            }

            bool initialized = false;
            TrackingOriginModeFlags supportedModes = subsystem.GetSupportedTrackingOriginModes();

            if (m_RequestedTrackingMode == UserRequestedTrackingMode.Default)
            {
                TrackingOriginModeFlags currentMode = subsystem.GetTrackingOriginMode();
                if (currentMode == TrackingOriginModeFlags.Device)
                {
                    MoveOffsetHeight(m_CameraYOffset);
                }
                else if (currentMode == TrackingOriginModeFlags.Floor)
                {
                    MoveOffsetHeight(0.0f);
                }
                m_TrackingOriginMode = currentMode;
                initialized = true;
            }
            else if (m_RequestedTrackingMode == UserRequestedTrackingMode.Device)
            {
                if ((supportedModes & TrackingOriginModeFlags.Device) != 0 &&
                    subsystem.TrySetTrackingOriginMode(TrackingOriginModeFlags.Device))
                {
                    subsystem.TryRecenter();
                    MoveOffsetHeight(m_CameraYOffset);
                    m_TrackingOriginMode = TrackingOriginModeFlags.Device;
                    initialized = true;
                }
            }
            else if (m_RequestedTrackingMode == UserRequestedTrackingMode.Floor)
            {
                if ((supportedModes & TrackingOriginModeFlags.Floor) != 0 &&
                    subsystem.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor))
                {
                    MoveOffsetHeight(0.0f);
                    m_TrackingOriginMode = TrackingOriginModeFlags.Floor;
                    initialized = true;
                }
            }

            if (initialized)
            {
                if (m_TrackingOriginUpdatedHandler == null)
                {
                    m_TrackingOriginUpdatedHandler = OnTrackingOriginUpdated;
                }
                subsystem.trackingOriginUpdated -= m_TrackingOriginUpdatedHandler;
                subsystem.trackingOriginUpdated += m_TrackingOriginUpdatedHandler;
            }

            return initialized;
        }

        private void OnTrackingOriginUpdated(XRInputSubsystem subsystem)
        {
            if (subsystem == null)
            {
                return;
            }

            TrackingOriginModeFlags mode = subsystem.GetTrackingOriginMode();
            m_TrackingOriginMode = mode;
            MoveOffsetHeight(mode == TrackingOriginModeFlags.Device ? m_CameraYOffset : 0.0f);
        }

        private void SetupCameraLegacy(UserRequestedTrackingMode trackingMode)
        {
#pragma warning disable 618
            if (trackingMode == UserRequestedTrackingMode.Floor)
            {
                XRDevice.SetTrackingSpaceType(TrackingSpaceType.RoomScale);
                MoveOffsetHeight(0.0f);
            }
            else
            {
                XRDevice.SetTrackingSpaceType(TrackingSpaceType.Stationary);
                InputTracking.Recenter();
                MoveOffsetHeight(m_CameraYOffset);
            }
#pragma warning restore 618
        }

        private void MoveOffsetHeight()
        {
            MoveOffsetHeight(m_TrackingOriginMode == TrackingOriginModeFlags.Device ? m_CameraYOffset : 0.0f);
        }

        private void MoveOffsetHeight(float y)
        {
            if (m_CameraFloorOffsetObject != null)
            {
                Vector3 currentPosition = m_CameraFloorOffsetObject.transform.localPosition;
                m_CameraFloorOffsetObject.transform.localPosition = new Vector3(currentPosition.x, y, currentPosition.z);
            }
        }
    }
}
