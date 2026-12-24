// MIT License - Copyright (c) 2026 Unbound Contributors
using System;
using Cinemachine.Utility;
using UnityEngine;
using UnityEngine.Serialization;

namespace Cinemachine
{
    [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
    [AddComponentMenu("")]
    [SaveDuringPlay]
    public class CinemachineTrackedDolly : CinemachineComponentBase
    {
        [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
        public enum CameraUpMode
        {
            Default = 0,
            Path = 1,
            PathNoRoll = 2,
            FollowTarget = 3,
            FollowTargetNoRoll = 4
        }

        [Serializable]
        [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
        public struct AutoDolly
        {
            [Tooltip("If checked, will enable automatic dolly, which chooses a path position that is as close as possible to the Follow target. Note: this can have significant performance impact")]
            public bool m_Enabled;

            [Tooltip("Offset, in current position units, from the closest point on the path to the follow target")]
            public float m_PositionOffset;

            [Tooltip("Search up to how many waypoints on either side of the current position. Use 0 for Entire path.")]
            public int m_SearchRadius;

            [FormerlySerializedAs("m_StepsPerSegment")]
            [Tooltip("We search between waypoints by dividing the segment into this many straight pieces. The higher the number, the more accurate the result, but performance is proportionally slower for higher numbers")]
            public int m_SearchResolution;

            public AutoDolly(bool enabled, float positionOffset, int searchRadius, int stepsPerSegment)
            {
                m_Enabled = enabled;
                m_PositionOffset = positionOffset;
                m_SearchRadius = searchRadius;
                m_SearchResolution = stepsPerSegment;
            }
        }

        [Tooltip("The path to which the camera will be constrained. This must be non-null.")]
        public CinemachinePathBase m_Path;

        [Tooltip("The position along the path at which the camera will be placed. This can be animated directly, or set automatically by the Auto-Dolly feature to get as close as possible to the Follow target. The value is interpreted according to the Position Units setting.")]
        public float m_PathPosition;

        [Tooltip("How to interpret Path Position. If set to Path Units, values are as follows: 0 represents the first waypoint on the path, 1 is the second, and so on. Values in-between are points on the path in between the waypoints. If set to Distance, then Path Position represents distance along the path.")]
        public CinemachinePathBase.PositionUnits m_PositionUnits = CinemachinePathBase.PositionUnits.PathUnits;

        [Tooltip("Where to put the camera relative to the path position. X is perpendicular to the path, Y is up, and Z is parallel to the path. This allows the camera to be offset from the path itself (as if on a tripod, for example).")]
        public Vector3 m_PathOffset = Vector3.zero;

        [Range(0f, 20f)]
        [Tooltip("How aggressively the camera tries to maintain its position in a direction perpendicular to the path. Small numbers are more responsive, rapidly translating the camera to keep the target's x-axis offset. Larger numbers give a more heavy slowly responding camera. Using different settings per axis can yield a wide range of camera behaviors.")]
        public float m_XDamping = 0f;

        [Range(0f, 20f)]
        [Tooltip("How aggressively the camera tries to maintain its position in the path-local up direction. Small numbers are more responsive, rapidly translating the camera to keep the target's y-axis offset. Larger numbers give a more heavy slowly responding camera. Using different settings per axis can yield a wide range of camera behaviors.")]
        public float m_YDamping = 0f;

        [Range(0f, 20f)]
        [Tooltip("How aggressively the camera tries to maintain its position in a direction parallel to the path. Small numbers are more responsive, rapidly translating the camera to keep the target's z-axis offset. Larger numbers give a more heavy slowly responding camera. Using different settings per axis can yield a wide range of camera behaviors.")]
        public float m_ZDamping = 1f;

        [Tooltip("How to set the virtual camera's Up vector. This will affect the screen composition, because the camera Aim behaviours will always try to respect the Up direction.")]
        public CameraUpMode m_CameraUp = CameraUpMode.Default;

        [Range(0f, 20f)]
        [Tooltip("How aggressively the camera tries to track the target rotation's X angle. Small numbers are more responsive. Larger numbers give a more heavy slowly responding camera.")]
        public float m_PitchDamping = 0f;

        [Range(0f, 20f)]
        [Tooltip("How aggressively the camera tries to track the target rotation's Y angle. Small numbers are more responsive. Larger numbers give a more heavy slowly responding camera.")]
        public float m_YawDamping = 0f;

        [Range(0f, 20f)]
        [Tooltip("How aggressively the camera tries to track the target rotation's Z angle. Small numbers are more responsive. Larger numbers give a more heavy slowly responding camera.")]
        public float m_RollDamping = 0f;

        [Tooltip("Controls how automatic dollying occurs. A Follow target is necessary to use this feature.")]
        public AutoDolly m_AutoDolly = new AutoDolly(false, 0f, 2, 5);

        private float m_PreviousPathPosition;
        private Quaternion m_PreviousOrientation = Quaternion.identity;
        private Vector3 m_PreviousCameraPosition = Vector3.zero;

        public override bool IsValid => enabled && m_Path != null;

        public override CinemachineCore.Stage Stage => CinemachineCore.Stage.Body;

        public override float GetMaxDampTime()
        {
            Vector3 d = new Vector3(m_XDamping, m_YDamping, m_ZDamping);
            Vector3 a = AngularDamping;
            return Mathf.Max(d.x, Mathf.Max(d.y, Mathf.Max(d.z, Mathf.Max(a.x, Mathf.Max(a.y, a.z)))));
        }

        private Vector3 AngularDamping
        {
            get
            {
                switch (m_CameraUp)
                {
                    case CameraUpMode.PathNoRoll:
                    case CameraUpMode.FollowTargetNoRoll:
                        return new Vector3(m_PitchDamping, m_YawDamping, 0f);
                    case CameraUpMode.Default:
                        return Vector3.zero;
                    default:
                        return new Vector3(m_PitchDamping, m_YawDamping, m_RollDamping);
                }
            }
        }

        public override void MutateCameraState(ref CameraState curState, float deltaTime)
        {
            if (m_AutoDolly.m_Enabled)
            {
                if (FollowTarget != null)
                {
                    float prevPos = m_PreviousPathPosition;
                    if (m_PositionUnits == CinemachinePathBase.PositionUnits.PathUnits)
                        prevPos = m_Path.StandardizePos(prevPos);
                    else
                        prevPos = m_Path.ToNativePathUnits(prevPos, m_PositionUnits);

                    int searchRadius = m_AutoDolly.m_SearchRadius;
                    if (searchRadius == 0)
                        searchRadius = -1;
                    float closest = m_Path.FindClosestPoint(
                        FollowTargetPosition,
                        Mathf.FloorToInt(prevPos),
                        searchRadius,
                        Mathf.Max(1, m_AutoDolly.m_SearchResolution));
                    m_PathPosition = m_Path.FromPathNativeUnits(closest, m_PositionUnits) + m_AutoDolly.m_PositionOffset;
                }
            }

            float newPathPosition = m_PathPosition;
            bool prevStateValid = deltaTime >= 0f && VirtualCamera.PreviousStateIsValid;
            if (prevStateValid)
            {
                float maxUnit = m_Path.MaxUnit(m_PositionUnits);
                if (maxUnit > 0f)
                {
                    float prev = m_Path.StandardizeUnit(m_PreviousPathPosition, m_PositionUnits);
                    float next = m_Path.StandardizeUnit(newPathPosition, m_PositionUnits);
                    if (m_Path.Looped && Mathf.Abs(next - prev) > maxUnit * 0.5f)
                    {
                        if (next > prev)
                            prev += maxUnit;
                        else
                            prev -= maxUnit;
                    }
                    m_PreviousPathPosition = prev;
                    newPathPosition = next;
                }
                float offset = (m_PreviousPathPosition - newPathPosition) * -1f;
                offset = VirtualCamera.DetachedFollowTargetDamp(offset, m_ZDamping, deltaTime);
                newPathPosition = m_PreviousPathPosition + offset;
            }
            m_PreviousPathPosition = newPathPosition;

            Quaternion newPathOrientation = m_Path.EvaluateOrientationAtUnit(newPathPosition, m_PositionUnits);
            Vector3 newCameraPos = m_Path.EvaluatePositionAtUnit(newPathPosition, m_PositionUnits);
            Vector3 offsetX = newPathOrientation * Vector3.right;
            Vector3 offsetY = newPathOrientation * Vector3.up;
            Vector3 offsetZ = newPathOrientation * Vector3.forward;
            newCameraPos += m_PathOffset.x * offsetX;
            newCameraPos += m_PathOffset.y * offsetY;
            newCameraPos += m_PathOffset.z * offsetZ;

            if (!prevStateValid)
            {
                m_PreviousCameraPosition = newCameraPos;
            }
            else
            {
                Vector3 currentPosition = m_PreviousCameraPosition;
                Vector3 delta = currentPosition - newCameraPos;
                Vector3 delta1 = Vector3.Dot(delta, offsetY) * offsetY;
                Vector3 delta0 = delta - delta1;
                delta0 = VirtualCamera.DetachedFollowTargetDamp(delta0, m_XDamping, deltaTime);
                delta1 = VirtualCamera.DetachedFollowTargetDamp(delta1, m_YDamping, deltaTime);
                newCameraPos = currentPosition - (delta0 + delta1);
                m_PreviousCameraPosition = newCameraPos;
            }

            curState.RawPosition = newCameraPos;

            Quaternion newOrient = GetAngularDampingModeOrientation(curState.ReferenceUp, newPathOrientation);
            if (!prevStateValid)
            {
                m_PreviousOrientation = newOrient;
            }
            else
            {
                Vector3 relative = (Quaternion.Inverse(m_PreviousOrientation) * newOrient).eulerAngles;
                for (int i = 0; i < 3; ++i)
                    if (relative[i] > 180f)
                        relative[i] -= 360f;
                relative = VirtualCamera.DetachedFollowTargetDamp(relative, AngularDamping, deltaTime);
                newOrient = m_PreviousOrientation * Quaternion.Euler(relative);
                m_PreviousOrientation = newOrient;
            }

            if (m_CameraUp != CameraUpMode.Default)
            {
                curState.RawOrientation = newOrient;
                curState.ReferenceUp = newOrient * Vector3.up;
            }
        }

        private Quaternion GetAngularDampingModeOrientation(Vector3 worldUp, Quaternion pathOrientation)
        {
            switch (m_CameraUp)
            {
                case CameraUpMode.Path:
                    return pathOrientation;
                case CameraUpMode.PathNoRoll:
                    return Quaternion.LookRotation(pathOrientation * Vector3.forward, worldUp);
                case CameraUpMode.FollowTarget:
                    return FollowTarget != null ? FollowTargetRotation : pathOrientation;
                case CameraUpMode.FollowTargetNoRoll:
                    return FollowTarget != null ? Quaternion.LookRotation(FollowTargetRotation * Vector3.forward, worldUp) : pathOrientation;
                default:
                    return Quaternion.identity;
            }
        }
    }
}
