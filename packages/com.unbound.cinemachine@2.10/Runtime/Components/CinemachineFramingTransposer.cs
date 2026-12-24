// MIT License - Copyright (c) 2026 Unbound Contributors
using Cinemachine.Utility;
using UnityEngine;
using UnityEngine.Serialization;

namespace Cinemachine
{
    [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
    [AddComponentMenu("")]
    [SaveDuringPlay]
    public class CinemachineFramingTransposer : CinemachineComponentBase
    {
        [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
        public enum FramingMode
        {
            Horizontal = 0,
            Vertical = 1,
            HorizontalAndVertical = 2,
            None = 3
        }

        public enum AdjustmentMode
        {
            ZoomOnly = 0,
            DollyOnly = 1,
            DollyThenZoom = 2
        }

        [Tooltip("Offset from the Follow Target object (in target-local co-ordinates). The camera will attempt to frame the point which is the target's position plus this offset. Use it to correct for cases when the target's origin is not the point of interest for the camera.")]
        public Vector3 m_TrackedObjectOffset;

        [Tooltip("This setting will instruct the composer to adjust its target offset based on the motion of the target. The composer will look at a point where it estimates the target will be this many seconds into the future. Note that this setting is sensitive to noisy animation, and can amplify the noise, resulting in undesirable camera jitter. If the camera jitters unacceptably when the target is in motion, turn down this setting, or animate the target more smoothly.")]
        [Range(0f, 1f)]
        [Space]
        public float m_LookaheadTime = 0f;

        [Tooltip("Controls the smoothness of the lookahead algorithm. Larger values smooth out jittery predictions and also increase prediction lag")]
        [Range(0f, 30f)]
        public float m_LookaheadSmoothing = 0f;

        [Tooltip("If checked, movement along the Y axis will be ignored for lookahead calculations")]
        public bool m_LookaheadIgnoreY;

        [Space]
        [Range(0f, 20f)]
        [Tooltip("How aggressively the camera tries to maintain the offset in the X-axis. Small numbers are more responsive, rapidly translating the camera to keep the target's x-axis offset. Larger numbers give a more heavy slowly responding camera. Using different settings per axis can yield a wide range of camera behaviors.")]
        public float m_XDamping = 1f;

        [Range(0f, 20f)]
        [Tooltip("How aggressively the camera tries to maintain the offset in the Y-axis. Small numbers are more responsive, rapidly translating the camera to keep the target's y-axis offset. Larger numbers give a more heavy slowly responding camera. Using different settings per axis can yield a wide range of camera behaviors.")]
        public float m_YDamping = 1f;

        [Range(0f, 20f)]
        [Tooltip("How aggressively the camera tries to maintain the offset in the Z-axis. Small numbers are more responsive, rapidly translating the camera to keep the target's z-axis offset. Larger numbers give a more heavy slowly responding camera. Using different settings per axis can yield a wide range of camera behaviors.")]
        public float m_ZDamping = 1f;

        [Tooltip("If set, damping will apply only to target motion, and not when the camera rotation changes. Turn this on to get an instant response when the rotation changes.")]
        public bool m_TargetMovementOnly = true;

        [Space]
        [Range(-0.5f, 1.5f)]
        [Tooltip("Horizontal screen position for target. The camera will move to position the tracked object here.")]
        public float m_ScreenX = 0.5f;

        [Range(-0.5f, 1.5f)]
        [Tooltip("Vertical screen position for target, The camera will move to position the tracked object here.")]
        public float m_ScreenY = 0.5f;

        [Tooltip("The distance along the camera axis that will be maintained from the Follow target")]
        public float m_CameraDistance = 10f;

        [Space]
        [Range(0f, 2f)]
        [Tooltip("Camera will not move horizontally if the target is within this range of the position.")]
        public float m_DeadZoneWidth = 0f;

        [Range(0f, 2f)]
        [Tooltip("Camera will not move vertically if the target is within this range of the position.")]
        public float m_DeadZoneHeight = 0f;

        [Tooltip("The camera will not move along its z-axis if the Follow target is within this distance of the specified camera distance")]
        [FormerlySerializedAs("m_DistanceDeadZoneSize")]
        public float m_DeadZoneDepth = 0f;

        [Space]
        [Tooltip("If checked, then then soft zone will be unlimited in size.")]
        public bool m_UnlimitedSoftZone = false;

        [Range(0f, 2f)]
        [Tooltip("When target is within this region, camera will gradually move horizontally to re-align towards the desired position, depending on the damping speed.")]
        public float m_SoftZoneWidth = 0.8f;

        [Range(0f, 2f)]
        [Tooltip("When target is within this region, camera will gradually move vertically to re-align towards the desired position, depending on the damping speed.")]
        public float m_SoftZoneHeight = 0.8f;

        [Range(-0.5f, 0.5f)]
        [Tooltip("A non-zero bias will move the target position horizontally away from the center of the soft zone.")]
        public float m_BiasX = 0f;

        [Range(-0.5f, 0.5f)]
        [Tooltip("A non-zero bias will move the target position vertically away from the center of the soft zone.")]
        public float m_BiasY = 0f;

        [Tooltip("Force target to center of screen when this camera activates. If false, will clamp target to the edges of the dead zone")]
        public bool m_CenterOnActivate = true;

        [Space]
        [Tooltip("What screen dimensions to consider when framing. Can be Horizontal, Vertical, or both")]
        [FormerlySerializedAs("m_FramingMode")]
        public FramingMode m_GroupFramingMode = FramingMode.HorizontalAndVertical;

        [Tooltip("How to adjust the camera to get the desired framing. You can zoom, dolly in/out, or do both.")]
        public AdjustmentMode m_AdjustmentMode = AdjustmentMode.ZoomOnly;

        [Tooltip("The bounding box of the targets should occupy this amount of the screen space. 1 means fill the whole screen. 0.5 means fill half the screen, etc.")]
        public float m_GroupFramingSize = 0.8f;

        [Tooltip("The maximum distance toward the target that this behaviour is allowed to move the camera.")]
        public float m_MaxDollyIn = 5000f;

        [Tooltip("The maximum distance away the target that this behaviour is allowed to move the camera.")]
        public float m_MaxDollyOut = 5000f;

        [Tooltip("Set this to limit how close to the target the camera can get.")]
        public float m_MinimumDistance = 1f;

        [Tooltip("Set this to limit how far from the target the camera can get.")]
        public float m_MaximumDistance = 5000f;

        [Range(1f, 179f)]
        [Tooltip("If adjusting FOV, will not set the FOV lower than this.")]
        public float m_MinimumFOV = 3f;

        [Range(1f, 179f)]
        [Tooltip("If adjusting FOV, will not set the FOV higher than this.")]
        public float m_MaximumFOV = 60f;

        [Tooltip("If adjusting Orthographic Size, will not set it lower than this.")]
        public float m_MinimumOrthoSize = 1f;

        [Tooltip("If adjusting Orthographic Size, will not set it higher than this.")]
        public float m_MaximumOrthoSize = 5000f;

        private const float kMinimumCameraDistance = 0.01f;
        private const float kMinimumGroupSize = 0.01f;

        private Vector3 m_PreviousCameraPosition = Vector3.zero;
        private PositionPredictor m_Predictor = new PositionPredictor();
        private bool m_InheritingPosition;
        private float m_prevFOV;
        private Quaternion m_prevRotation;

        public Vector3 TrackedPoint { get; private set; }
        public Bounds LastBounds { get; private set; }
        public Matrix4x4 LastBoundsMatrix { get; private set; }

        public override bool IsValid => enabled && FollowTarget != null;

        public override CinemachineCore.Stage Stage => CinemachineCore.Stage.Body;

        public override bool BodyAppliesAfterAim => true;

        private void OnValidate()
        {
            m_CameraDistance = Mathf.Max(m_CameraDistance, kMinimumCameraDistance);
            m_DeadZoneDepth = Mathf.Max(m_DeadZoneDepth, 0f);
            m_GroupFramingSize = Mathf.Max(0.001f, m_GroupFramingSize);
            m_MaxDollyIn = Mathf.Max(0f, m_MaxDollyIn);
            m_MaxDollyOut = Mathf.Max(0f, m_MaxDollyOut);
            m_MinimumDistance = Mathf.Max(0f, m_MinimumDistance);
            m_MaximumDistance = Mathf.Max(m_MinimumDistance, m_MaximumDistance);
            m_MinimumFOV = Mathf.Clamp(m_MinimumFOV, 1f, 179f);
            m_MaximumFOV = Mathf.Clamp(m_MaximumFOV, m_MinimumFOV, 179f);
            m_MinimumOrthoSize = Mathf.Max(0.01f, m_MinimumOrthoSize);
            m_MaximumOrthoSize = Mathf.Max(m_MinimumOrthoSize, m_MaximumOrthoSize);
        }

        internal Rect SoftGuideRect
        {
            get => new Rect(m_ScreenX - m_DeadZoneWidth / 2f, m_ScreenY - m_DeadZoneHeight / 2f, m_DeadZoneWidth, m_DeadZoneHeight);
            set
            {
                m_DeadZoneWidth = Mathf.Clamp(value.width, 0f, 2f);
                m_DeadZoneHeight = Mathf.Clamp(value.height, 0f, 2f);
                m_ScreenX = Mathf.Clamp(value.x + m_DeadZoneWidth / 2f, -0.5f, 1.5f);
                m_ScreenY = Mathf.Clamp(value.y + m_DeadZoneHeight / 2f, -0.5f, 1.5f);
                m_SoftZoneWidth = Mathf.Max(m_SoftZoneWidth, m_DeadZoneWidth);
                m_SoftZoneHeight = Mathf.Max(m_SoftZoneHeight, m_DeadZoneHeight);
            }
        }

        internal Rect HardGuideRect
        {
            get
            {
                Rect r = new Rect(m_ScreenX - m_SoftZoneWidth / 2f, m_ScreenY - m_SoftZoneHeight / 2f, m_SoftZoneWidth, m_SoftZoneHeight);
                r.position += new Vector2(m_BiasX * (m_SoftZoneWidth - m_DeadZoneWidth), m_BiasY * (m_SoftZoneHeight - m_DeadZoneHeight));
                return r;
            }
            set
            {
                m_SoftZoneWidth = Mathf.Clamp(value.width, 0f, 2f);
                m_SoftZoneHeight = Mathf.Clamp(value.height, 0f, 2f);
                m_DeadZoneWidth = Mathf.Min(m_DeadZoneWidth, m_SoftZoneWidth);
                m_DeadZoneHeight = Mathf.Min(m_DeadZoneHeight, m_SoftZoneHeight);
            }
        }

        public override void OnTargetObjectWarped(Transform target, Vector3 positionDelta)
        {
            base.OnTargetObjectWarped(target, positionDelta);
            if (target == FollowTarget)
            {
                m_PreviousCameraPosition += positionDelta;
                m_Predictor.ApplyTransformDelta(positionDelta);
            }
        }

        public override void ForceCameraPosition(Vector3 pos, Quaternion rot)
        {
            base.ForceCameraPosition(pos, rot);
            m_PreviousCameraPosition = pos;
            m_prevRotation = rot;
        }

        public override float GetMaxDampTime()
        {
            return Mathf.Max(m_XDamping, Mathf.Max(m_YDamping, m_ZDamping));
        }

        public override bool OnTransitionFromCamera(
            ICinemachineCamera fromCam, Vector3 worldUp, float deltaTime,
            ref CinemachineVirtualCameraBase.TransitionParams transitionParams)
        {
            if (fromCam != null && transitionParams.m_InheritPosition && !CinemachineCore.Instance.IsLiveInBlend(VirtualCamera))
            {
                m_PreviousCameraPosition = fromCam.State.RawPosition;
                m_prevRotation = fromCam.State.RawOrientation;
                m_InheritingPosition = true;
                return true;
            }
            return false;
        }

        public override void MutateCameraState(ref CameraState curState, float deltaTime)
        {
            LensSettings lens = curState.Lens;
            Vector3 followTargetPosition = FollowTargetPosition + (FollowTargetRotation * m_TrackedObjectOffset);

            bool prevStateValid = deltaTime >= 0f && VirtualCamera.PreviousStateIsValid;
            if (!prevStateValid || VirtualCamera.FollowTargetChanged)
                m_Predictor.Reset();
            if (!prevStateValid)
            {
                m_PreviousCameraPosition = curState.RawPosition;
                m_prevFOV = lens.Orthographic ? lens.OrthographicSize : lens.FieldOfView;
                m_prevRotation = curState.RawOrientation;
                if (!m_InheritingPosition && m_CenterOnActivate)
                {
                    m_PreviousCameraPosition = FollowTargetPosition
                        + (curState.RawOrientation * Vector3.back) * m_CameraDistance;
                }
            }

            if (!IsValid)
            {
                m_InheritingPosition = false;
                return;
            }

            Quaternion localToWorld = curState.RawOrientation;
            Quaternion worldToLocal = Quaternion.Inverse(localToWorld);
            Vector3 prevCamPos = m_PreviousCameraPosition;

            // Lookahead
            m_Predictor.Smoothing = m_LookaheadSmoothing;
            m_Predictor.AddPosition(followTargetPosition, prevStateValid ? deltaTime : -1f, m_LookaheadTime);
            Vector3 lookaheadDelta = m_LookaheadTime > 0f ? m_Predictor.PredictPositionDelta(m_LookaheadTime) : Vector3.zero;
            if (m_LookaheadIgnoreY)
                lookaheadDelta = lookaheadDelta.ProjectOntoPlane(curState.ReferenceUp);
            TrackedPoint = followTargetPosition + lookaheadDelta;

            if (prevStateValid && m_TargetMovementOnly)
            {
                Quaternion rotDelta = localToWorld * Quaternion.Inverse(m_prevRotation);
                prevCamPos = TrackedPoint + rotDelta * (prevCamPos - TrackedPoint);
            }

            // Target group framing
            ICinemachineTargetGroup group = AbstractFollowTargetGroup;
            bool isGroup = group != null && m_GroupFramingMode != FramingMode.None && !group.IsEmpty;
            float targetDistance = m_CameraDistance;
            if (isGroup)
            {
                targetDistance = AdjustGroupFraming(group, ref curState, ref lens, localToWorld, deltaTime, prevStateValid);
            }

            Vector3 localTargetPos = worldToLocal * (TrackedPoint - prevCamPos);
            Vector3 localCamOffset = Vector3.zero;

            // Z depth adjustment with dead zone
            float zError = localTargetPos.z - targetDistance;
            if (Mathf.Abs(zError) > m_DeadZoneDepth * 0.5f)
            {
                float dz = zError > 0f ? zError - m_DeadZoneDepth * 0.5f : zError + m_DeadZoneDepth * 0.5f;
                localCamOffset.z = dz;
            }

            float targetZ = Mathf.Max(kMinimumCameraDistance, localTargetPos.z - localCamOffset.z);
            float screenHeight = lens.Orthographic
                ? lens.OrthographicSize * 2f
                : 2f * Mathf.Tan(lens.FieldOfView * 0.5f * Mathf.Deg2Rad) * targetZ;
            float screenWidth = screenHeight * lens.Aspect;

            Rect soft = ScreenToOrtho(SoftGuideRect, screenHeight, lens.Aspect);
            if (!prevStateValid && !m_CenterOnActivate && !m_InheritingPosition)
                soft = new Rect(0f, 0f, 0f, 0f);

            // Offset within dead zone / soft zone
            Vector2 targetScreenOffset = new Vector2(localTargetPos.x, localTargetPos.y);
            Vector3 orthoOffset = OrthoOffsetToScreenBounds(targetScreenOffset, soft);
            localCamOffset.x = orthoOffset.x;
            localCamOffset.y = orthoOffset.y;

            Vector3 damping = new Vector3(m_XDamping, m_YDamping, m_ZDamping);
            if (prevStateValid)
            {
                Vector3 damped = VirtualCamera.DetachedFollowTargetDamp(localCamOffset, damping, deltaTime);

                // Hard clamp to soft zone if not unlimited
                if (!m_UnlimitedSoftZone)
                {
                    Rect hard = ScreenToOrtho(HardGuideRect, screenHeight, lens.Aspect);
                    Vector2 remaining = targetScreenOffset - new Vector2(damped.x, damped.y);
                    Vector3 hardOffset = OrthoOffsetToScreenBounds(remaining, hard);
                    damped.x += hardOffset.x;
                    damped.y += hardOffset.y;
                }
                localCamOffset = damped;
            }

            Vector3 newCamPos = prevCamPos + localToWorld * localCamOffset;
            curState.RawPosition = newCamPos;
            curState.Lens = lens;
            m_PreviousCameraPosition = newCamPos;
            m_prevRotation = localToWorld;
            m_InheritingPosition = false;
        }

        private float AdjustGroupFraming(
            ICinemachineTargetGroup group, ref CameraState curState, ref LensSettings lens,
            Quaternion localToWorld, float deltaTime, bool prevStateValid)
        {
            Vector3 fwd = localToWorld * Vector3.forward;
            Vector3 groupPos = group.Sphere.position;
            Matrix4x4 observer = Matrix4x4.TRS(groupPos - fwd * (group.Sphere.radius + 1f), localToWorld, Vector3.one);
            Bounds b = group.GetViewSpaceBoundingBox(observer);
            LastBounds = b;
            LastBoundsMatrix = observer;

            float targetHeight = GetTargetHeight(b.size / Mathf.Max(0.01f, m_GroupFramingSize), lens.Aspect);
            float targetDistance = m_CameraDistance;

            if (lens.Orthographic)
            {
                float desiredOrtho = Mathf.Clamp(targetHeight * 0.5f, m_MinimumOrthoSize, m_MaximumOrthoSize);
                if (prevStateValid)
                    desiredOrtho = m_prevFOV + VirtualCamera.DetachedFollowTargetDamp(desiredOrtho - m_prevFOV, m_ZDamping, deltaTime);
                lens.OrthographicSize = desiredOrtho;
                m_prevFOV = desiredOrtho;
            }
            else
            {
                float halfFovRad = lens.FieldOfView * 0.5f * Mathf.Deg2Rad;
                float idealDist = targetHeight / (2f * Mathf.Max(0.001f, Mathf.Tan(halfFovRad))) + b.extents.z;

                if (m_AdjustmentMode == AdjustmentMode.DollyOnly || m_AdjustmentMode == AdjustmentMode.DollyThenZoom)
                {
                    float minD = Mathf.Max(m_MinimumDistance, m_CameraDistance - m_MaxDollyIn);
                    float maxD = Mathf.Min(m_MaximumDistance, m_CameraDistance + m_MaxDollyOut);
                    targetDistance = Mathf.Clamp(idealDist, minD, maxD);
                }

                if (m_AdjustmentMode == AdjustmentMode.ZoomOnly || m_AdjustmentMode == AdjustmentMode.DollyThenZoom)
                {
                    float dist = Mathf.Max(kMinimumCameraDistance, targetDistance - b.extents.z);
                    float desiredFov = 2f * Mathf.Atan(targetHeight / (2f * dist)) * Mathf.Rad2Deg;
                    desiredFov = Mathf.Clamp(desiredFov, m_MinimumFOV, m_MaximumFOV);
                    if (prevStateValid)
                        desiredFov = m_prevFOV + VirtualCamera.DetachedFollowTargetDamp(desiredFov - m_prevFOV, m_ZDamping, deltaTime);
                    lens.FieldOfView = desiredFov;
                    m_prevFOV = desiredFov;
                }
            }

            return targetDistance;
        }

        private float GetTargetHeight(Vector2 boundsSize, float aspect)
        {
            switch (m_GroupFramingMode)
            {
                case FramingMode.Horizontal:
                    return Mathf.Max(kMinimumGroupSize, boundsSize.x) / Mathf.Max(0.01f, aspect);
                case FramingMode.Vertical:
                    return Mathf.Max(kMinimumGroupSize, boundsSize.y);
                default:
                    return Mathf.Max(Mathf.Max(kMinimumGroupSize, boundsSize.x) / Mathf.Max(0.01f, aspect),
                                     Mathf.Max(kMinimumGroupSize, boundsSize.y));
            }
        }

        private static Rect ScreenToOrtho(Rect rScreen, float orthoSize, float aspect)
        {
            // Screen coordinates: x in [0,1] left->right, y in [0,1] top->bottom; ortho centered at (0,0)
            float w = orthoSize * aspect;
            float h = orthoSize;
            float xMin = (rScreen.xMin - 0.5f) * w;
            float xMax = (rScreen.xMax - 0.5f) * w;
            float yMax = (0.5f - rScreen.yMin) * h;
            float yMin = (0.5f - rScreen.yMax) * h;
            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }

        private static Vector3 OrthoOffsetToScreenBounds(Vector2 targetPos2D, Rect screenRect)
        {
            Vector3 delta = Vector3.zero;
            if (targetPos2D.x < screenRect.xMin)
                delta.x += targetPos2D.x - screenRect.xMin;
            if (targetPos2D.x > screenRect.xMax)
                delta.x += targetPos2D.x - screenRect.xMax;
            if (targetPos2D.y < screenRect.yMin)
                delta.y += targetPos2D.y - screenRect.yMin;
            if (targetPos2D.y > screenRect.yMax)
                delta.y += targetPos2D.y - screenRect.yMax;
            return delta;
        }
    }
}
