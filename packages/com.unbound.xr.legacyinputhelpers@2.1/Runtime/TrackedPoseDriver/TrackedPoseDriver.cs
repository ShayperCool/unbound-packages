// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Collections.Generic;
using UnityEngine.Events;
using UnityEngine.Experimental.XR.Interaction;
using UnityEngine.XR;

namespace UnityEngine.SpatialTracking
{
    /// <summary>
    /// Bitmask indicating which components of a <see cref="Pose"/> were populated by a pose query.
    /// </summary>
    [Flags]
    public enum PoseDataFlags
    {
        NoData = 0,
        Position = 1 << 0,
        Rotation = 1 << 1,
    }

    /// <summary>
    /// Queries XR node pose data from <see cref="InputTracking"/> for <see cref="TrackedPoseDriver.TrackedPose"/> sources.
    /// </summary>
    public static class PoseDataSource
    {
        private static readonly List<XRNodeState> s_NodeStates = new List<XRNodeState>();

        private static PoseDataFlags TryGetDataFromSource(XRNode node, out Pose resultPose)
        {
            PoseDataFlags flags = PoseDataFlags.NoData;
            resultPose = Pose.identity;

            InputTracking.GetNodeStates(s_NodeStates);
            int count = s_NodeStates.Count;
            for (int i = 0; i < count; i++)
            {
                XRNodeState state = s_NodeStates[i];
                if (state.nodeType == node)
                {
                    if (state.TryGetPosition(out resultPose.position))
                    {
                        flags |= PoseDataFlags.Position;
                    }
                    if (state.TryGetRotation(out resultPose.rotation))
                    {
                        flags |= PoseDataFlags.Rotation;
                    }
                    return flags;
                }
            }

            return PoseDataFlags.NoData;
        }

        /// <summary>
        /// Retrieves the pose and validity flags for the specified <paramref name="poseSource"/>.
        /// </summary>
        public static PoseDataFlags GetDataFromSource(TrackedPoseDriver.TrackedPose poseSource, out Pose resultPose)
        {
            switch (poseSource)
            {
                case TrackedPoseDriver.TrackedPose.LeftEye:
                    return TryGetDataFromSource(XRNode.LeftEye, out resultPose);
                case TrackedPoseDriver.TrackedPose.RightEye:
                    return TryGetDataFromSource(XRNode.RightEye, out resultPose);
                case TrackedPoseDriver.TrackedPose.Head:
                    return TryGetDataFromSource(XRNode.Head, out resultPose);
                case TrackedPoseDriver.TrackedPose.Center:
                    return TryGetDataFromSource(XRNode.CenterEye, out resultPose);
                case TrackedPoseDriver.TrackedPose.LeftPose:
                    return TryGetDataFromSource(XRNode.LeftHand, out resultPose);
                case TrackedPoseDriver.TrackedPose.RightPose:
                    return TryGetDataFromSource(XRNode.RightHand, out resultPose);
                case TrackedPoseDriver.TrackedPose.ColorCamera:
                    return TryGetDataFromSource(XRNode.CenterEye, out resultPose);
                case TrackedPoseDriver.TrackedPose.RemotePose:
                {
                    PoseDataFlags remoteFlags = TryGetDataFromSource(XRNode.RightHand, out resultPose);
                    if (remoteFlags == PoseDataFlags.NoData)
                    {
                        remoteFlags = TryGetDataFromSource(XRNode.LeftHand, out resultPose);
                    }
                    return remoteFlags;
                }
                default:
                    Debug.LogWarningFormat("Unable to retrieve pose data for poseSource: {0}", poseSource);
                    resultPose = Pose.identity;
                    return PoseDataFlags.NoData;
            }
        }

        /// <summary>
        /// Returns <c>true</c> if both position and rotation data were retrieved for <paramref name="poseSource"/>.
        /// </summary>
        public static bool TryGetDataFromSource(TrackedPoseDriver.TrackedPose poseSource, out Pose resultPose)
        {
            return GetDataFromSource(poseSource, out resultPose) == (PoseDataFlags.Position | PoseDataFlags.Rotation);
        }
    }

    /// <summary>
    /// Applies spatial tracking poses from an XR device or a custom <see cref="BasePoseProvider"/>
    /// to the local transform of the attached <see cref="GameObject"/>.
    /// </summary>
    [DefaultExecutionOrder(-30000)]
    [Serializable]
    [AddComponentMenu("XR/Tracked Pose Driver")]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.xr.legacyinputhelpers@2.1/manual/index.html")]
    public class TrackedPoseDriver : MonoBehaviour
    {
        public enum DeviceType
        {
            GenericXRDevice = 0,
            GenericXRController = 1,
            GenericXRRemote = 2,
        }

        public enum TrackedPose
        {
            LeftEye = 0,
            RightEye = 1,
            Center = 2,
            Head = 3,
            LeftPose = 4,
            RightPose = 5,
            ColorCamera = 6,
            DepthCameraDeprecated = 7,
            FisheyeCameraDeprected = 8,
            DeviceDeprecated = 9,
            RemotePose = 10,
        }

        public enum TrackingType
        {
            RotationAndPosition = 0,
            RotationOnly = 1,
            PositionOnly = 2,
        }

        public enum UpdateType
        {
            UpdateAndBeforeRender = 0,
            Update = 1,
            BeforeRender = 2,
        }

        [SerializeField]
        private DeviceType m_Device;

        [SerializeField]
        private TrackedPose m_PoseSource = TrackedPose.Center;

        [SerializeField]
        private BasePoseProvider m_PoseProviderComponent = null;

        [SerializeField]
        private TrackingType m_TrackingType;

        [SerializeField]
        private UpdateType m_UpdateType = UpdateType.UpdateAndBeforeRender;

        [SerializeField]
        private bool m_UseRelativeTransform = false;

        protected Pose m_OriginPose;

        private UnityAction m_OnBeforeRenderCallback;

        public DeviceType deviceType => m_Device;

        public TrackedPose poseSource => m_PoseSource;

        public BasePoseProvider poseProviderComponent
        {
            get => m_PoseProviderComponent;
            set => m_PoseProviderComponent = value;
        }

        public TrackingType trackingType
        {
            get => m_TrackingType;
            set => m_TrackingType = value;
        }

        public UpdateType updateType
        {
            get => m_UpdateType;
            set => m_UpdateType = value;
        }

        public bool UseRelativeTransform
        {
            get => m_UseRelativeTransform;
            set => m_UseRelativeTransform = value;
        }

        public Pose originPose
        {
            get => m_OriginPose;
            set => m_OriginPose = value;
        }

        /// <summary>
        /// Validates and assigns the device type and tracked pose pair.
        /// Returns <c>false</c> without modifying state if the combination is unsupported.
        /// </summary>
        public bool SetPoseSource(DeviceType deviceType, TrackedPose pose)
        {
            bool valid;
            switch (deviceType)
            {
                case DeviceType.GenericXRDevice:
                    valid = pose == TrackedPose.LeftEye
                         || pose == TrackedPose.RightEye
                         || pose == TrackedPose.Center
                         || pose == TrackedPose.Head
                         || pose == TrackedPose.ColorCamera;
                    break;
                case DeviceType.GenericXRController:
                    valid = pose == TrackedPose.LeftPose
                         || pose == TrackedPose.RightPose;
                    break;
                case DeviceType.GenericXRRemote:
                    valid = pose == TrackedPose.RemotePose;
                    break;
                default:
                    valid = false;
                    break;
            }

            if (!valid)
            {
                return false;
            }

            m_Device = deviceType;
            m_PoseSource = pose;
            return true;
        }

        private PoseDataFlags GetPoseData(DeviceType device, TrackedPose poseSource, out Pose resultPose)
        {
            if (m_PoseProviderComponent != null)
            {
                return m_PoseProviderComponent.GetPoseFromProvider(out resultPose);
            }
            return PoseDataSource.GetDataFromSource(poseSource, out resultPose);
        }

        private void CacheLocalPosition()
        {
            m_OriginPose.position = transform.localPosition;
            m_OriginPose.rotation = transform.localRotation;
        }

        private void ResetToCachedLocalPosition()
        {
            SetLocalTransform(m_OriginPose.position, m_OriginPose.rotation, PoseDataFlags.Position | PoseDataFlags.Rotation);
        }

        protected virtual void Awake()
        {
            CacheLocalPosition();
        }

        protected virtual void OnDestroy()
        {
            if (m_OnBeforeRenderCallback != null)
            {
                Application.onBeforeRender -= m_OnBeforeRenderCallback;
                m_OnBeforeRenderCallback = null;
            }
        }

        protected virtual void OnEnable()
        {
            if (m_OnBeforeRenderCallback == null)
            {
                m_OnBeforeRenderCallback = OnBeforeRender;
            }
            Application.onBeforeRender -= m_OnBeforeRenderCallback;
            Application.onBeforeRender += m_OnBeforeRenderCallback;
        }

        protected virtual void OnDisable()
        {
            ResetToCachedLocalPosition();
            if (m_OnBeforeRenderCallback != null)
            {
                Application.onBeforeRender -= m_OnBeforeRenderCallback;
            }
        }

        protected virtual void FixedUpdate()
        {
            if (m_UpdateType == UpdateType.Update || m_UpdateType == UpdateType.UpdateAndBeforeRender)
            {
                PerformUpdate();
            }
        }

        protected virtual void Update()
        {
            if (m_UpdateType == UpdateType.Update || m_UpdateType == UpdateType.UpdateAndBeforeRender)
            {
                PerformUpdate();
            }
        }

        [BeforeRenderOrder(-30000)]
        protected virtual void OnBeforeRender()
        {
            if (m_UpdateType == UpdateType.BeforeRender || m_UpdateType == UpdateType.UpdateAndBeforeRender)
            {
                PerformUpdate();
            }
        }

        protected virtual void SetLocalTransform(Vector3 newPosition, Quaternion newRotation, PoseDataFlags poseFlags)
        {
            if ((m_TrackingType == TrackingType.RotationAndPosition || m_TrackingType == TrackingType.RotationOnly) &&
                (poseFlags & PoseDataFlags.Rotation) != 0)
            {
                transform.localRotation = newRotation;
            }

            if ((m_TrackingType == TrackingType.RotationAndPosition || m_TrackingType == TrackingType.PositionOnly) &&
                (poseFlags & PoseDataFlags.Position) != 0)
            {
                transform.localPosition = newPosition;
            }
        }

        protected Pose TransformPoseByOriginIfNeeded(Pose pose)
        {
            if (m_UseRelativeTransform)
            {
                return pose.GetTransformedBy(m_OriginPose);
            }
            return pose;
        }

        protected virtual void PerformUpdate()
        {
            if (!enabled)
            {
                return;
            }

            PoseDataFlags poseFlags = GetPoseData(m_Device, m_PoseSource, out Pose currentPose);
            if (poseFlags != PoseDataFlags.NoData)
            {
                Pose localPose = TransformPoseByOriginIfNeeded(currentPose);
                SetLocalTransform(localPose.position, localPose.rotation, poseFlags);
            }
        }
    }
}
