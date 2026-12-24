// MIT License - Copyright (c) 2026 Unbound Contributors
using Cinemachine.Utility;
using UnityEngine;

namespace Cinemachine
{
    [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
    [AddComponentMenu("")]
    [SaveDuringPlay]
    public class CinemachineComposer : CinemachineComponentBase
    {
        [Tooltip("Target offset from the target object's center in target-local space. Use this to fine-tune the tracking target position when the desired area is not the tracked object's center.")]
        public Vector3 m_TrackedObjectOffset = Vector3.zero;

        [Space]
        [Tooltip("This setting will instruct the composer to adjust its target offset based on the motion of the target. The composer will look at a point where it estimates the target will be this many seconds into the future. Note that this setting is sensitive to noisy animation, and can amplify the noise, resulting in undesirable camera jitter. If the camera jitters unacceptably when the target is in motion, turn down this setting, or animate the target more smoothly.")]
        [Range(0f, 1f)]
        public float m_LookaheadTime = 0f;

        [Tooltip("Controls the smoothness of the lookahead algorithm. Larger values smooth out jittery predictions and also increase prediction lag")]
        [Range(0f, 30f)]
        public float m_LookaheadSmoothing = 0f;

        [Tooltip("If checked, movement along the Y axis will be ignored for lookahead calculations")]
        public bool m_LookaheadIgnoreY;

        [Space]
        [Range(0f, 20f)]
        [Tooltip("How aggressively the camera tries to follow the target in the screen-horizontal direction. Small numbers are more responsive, rapidly orienting the camera to keep the target in the dead zone. Larger numbers give a more heavy slowly responding camera. Using different vertical and horizontal settings can yield a wide range of camera behaviors.")]
        public float m_HorizontalDamping = 0.5f;

        [Range(0f, 20f)]
        [Tooltip("How aggressively the camera tries to follow the target in the screen-vertical direction. Small numbers are more responsive, rapidly orienting the camera to keep the target in the dead zone. Larger numbers give a more heavy slowly responding camera. Using different vertical and horizontal settings can yield a wide range of camera behaviors.")]
        public float m_VerticalDamping = 0.5f;

        [Space]
        [Range(-0.5f, 1.5f)]
        [Tooltip("Horizontal screen position for target. The camera will rotate to position the tracked object here.")]
        public float m_ScreenX = 0.5f;

        [Range(-0.5f, 1.5f)]
        [Tooltip("Vertical screen position for target, The camera will rotate to position the tracked object here.")]
        public float m_ScreenY = 0.5f;

        [Range(0f, 2f)]
        [Tooltip("Camera will not rotate horizontally if the target is within this range of the position.")]
        public float m_DeadZoneWidth = 0f;

        [Range(0f, 2f)]
        [Tooltip("Camera will not rotate vertically if the target is within this range of the position.")]
        public float m_DeadZoneHeight = 0f;

        [Range(0f, 2f)]
        [Tooltip("When target is within this region, camera will gradually rotate horizontally to re-align towards the desired position, depending on the damping speed.")]
        public float m_SoftZoneWidth = 0.8f;

        [Range(0f, 2f)]
        [Tooltip("When target is within this region, camera will gradually rotate vertically to re-align towards the desired position, depending on the damping speed.")]
        public float m_SoftZoneHeight = 0.8f;

        [Range(-0.5f, 0.5f)]
        [Tooltip("A non-zero bias will move the target position horizontally away from the center of the soft zone.")]
        public float m_BiasX = 0f;

        [Range(-0.5f, 0.5f)]
        [Tooltip("A non-zero bias will move the target position vertically away from the center of the soft zone.")]
        public float m_BiasY = 0f;

        [Tooltip("Force target to center of screen when this camera activates. If false, will clamp target to the edges of the dead zone")]
        public bool m_CenterOnActivate = true;

        private struct FovCache
        {
            public Rect mFovSoftGuideRect;
            public Rect mFovHardGuideRect;
            public float mFovH;
            public float mFov;
            private float mOrthoSizeOverDistance;
            private float mAspect;
            private Rect mSoftGuideRect;
            private Rect mHardGuideRect;

            public void UpdateCache(LensSettings lens, Rect softGuide, Rect hardGuide, float targetDistance)
            {
                bool recalculate = mAspect != lens.Aspect || softGuide != mSoftGuideRect || hardGuide != mHardGuideRect;
                if (lens.Orthographic)
                {
                    float orthoOverDist = Mathf.Abs(lens.OrthographicSize / Mathf.Max(targetDistance, 0.0001f));
                    if (mOrthoSizeOverDistance == 0f || Mathf.Abs(orthoOverDist - mOrthoSizeOverDistance) / mOrthoSizeOverDistance > 0.001f)
                        recalculate = true;
                    if (recalculate)
                    {
                        mFov = Mathf.Rad2Deg * 2f * Mathf.Atan(orthoOverDist);
                        mFovH = Mathf.Rad2Deg * 2f * Mathf.Atan(lens.Aspect * orthoOverDist);
                        mOrthoSizeOverDistance = orthoOverDist;
                    }
                }
                else
                {
                    if (mFov != lens.FieldOfView)
                        recalculate = true;
                    if (recalculate)
                    {
                        mFov = lens.FieldOfView;
                        double radHFOV = 2.0 * System.Math.Atan(System.Math.Tan(mFov * Mathf.Deg2Rad * 0.5f) * lens.Aspect);
                        mFovH = (float)(Mathf.Rad2Deg * radHFOV);
                        mOrthoSizeOverDistance = 0f;
                    }
                }
                if (recalculate)
                {
                    mFovSoftGuideRect = ScreenToFOV(softGuide, mFov, mFovH, lens.Aspect);
                    mSoftGuideRect = softGuide;
                    mFovHardGuideRect = ScreenToFOV(hardGuide, mFov, mFovH, lens.Aspect);
                    mHardGuideRect = hardGuide;
                    mAspect = lens.Aspect;
                }
            }

            private static Rect ScreenToFOV(Rect rScreen, float fov, float fovH, float aspect)
            {
                Rect r = new Rect(rScreen);
                Matrix4x4 persp = Matrix4x4.Perspective(fov, aspect, 0.0001f, 2f).inverse;

                Vector3 p = persp.MultiplyPoint(new Vector3(0f, (r.yMin * 2f) - 1f, 0.5f));
                p.z = -p.z;
                float angle = UnityVectorExtensions.SignedAngle(Vector3.forward, p, Vector3.left);
                r.yMin = ((fov / 2f) + angle) / fov;

                p = persp.MultiplyPoint(new Vector3(0f, (r.yMax * 2f) - 1f, 0.5f));
                p.z = -p.z;
                angle = UnityVectorExtensions.SignedAngle(Vector3.forward, p, Vector3.left);
                r.yMax = ((fov / 2f) + angle) / fov;

                p = persp.MultiplyPoint(new Vector3((r.xMin * 2f) - 1f, 0f, 0.5f));
                p.z = -p.z;
                angle = UnityVectorExtensions.SignedAngle(Vector3.forward, p, Vector3.up);
                r.xMin = ((fovH / 2f) + angle) / fovH;

                p = persp.MultiplyPoint(new Vector3((r.xMax * 2f) - 1f, 0f, 0.5f));
                p.z = -p.z;
                angle = UnityVectorExtensions.SignedAngle(Vector3.forward, p, Vector3.up);
                r.xMax = ((fovH / 2f) + angle) / fovH;
                return r;
            }
        }

        private Vector3 m_CameraPosPrevFrame = Vector3.zero;
        private Vector3 m_LookAtPrevFrame = Vector3.zero;
        private Vector2 m_ScreenOffsetPrevFrame = Vector2.zero;
        private Quaternion m_CameraOrientationPrevFrame = Quaternion.identity;
        internal PositionPredictor m_Predictor = new PositionPredictor();
        private FovCache mCache;

        public Vector3 TrackedPoint { get; private set; }

        public override bool IsValid => enabled && LookAtTarget != null;

        public override CinemachineCore.Stage Stage => CinemachineCore.Stage.Aim;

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

        protected virtual Vector3 GetLookAtPointAndSetTrackedPoint(Vector3 lookAt, Vector3 up, float deltaTime)
        {
            Vector3 pos = lookAt;
            if (LookAtTarget != null)
                pos += LookAtTargetRotation * m_TrackedObjectOffset;

            if (m_LookaheadTime < Epsilon)
            {
                TrackedPoint = pos;
            }
            else
            {
                bool resetLookahead = VirtualCamera.LookAtTargetChanged || !VirtualCamera.PreviousStateIsValid;
                m_Predictor.Smoothing = m_LookaheadSmoothing;
                m_Predictor.AddPosition(pos, resetLookahead ? -1f : deltaTime, m_LookaheadTime);
                Vector3 delta = m_Predictor.PredictPositionDelta(m_LookaheadTime);
                if (m_LookaheadIgnoreY)
                    delta = delta.ProjectOntoPlane(up);
                TrackedPoint = pos + delta;
            }
            return pos;
        }

        public override void OnTargetObjectWarped(Transform target, Vector3 positionDelta)
        {
            base.OnTargetObjectWarped(target, positionDelta);
            if (target == LookAtTarget)
            {
                m_CameraPosPrevFrame += positionDelta;
                m_LookAtPrevFrame += positionDelta;
                m_Predictor.ApplyTransformDelta(positionDelta);
            }
        }

        public override void ForceCameraPosition(Vector3 pos, Quaternion rot)
        {
            base.ForceCameraPosition(pos, rot);
            m_CameraPosPrevFrame = pos;
            m_CameraOrientationPrevFrame = rot;
        }

        public override float GetMaxDampTime()
        {
            return Mathf.Max(m_HorizontalDamping, m_VerticalDamping);
        }

        public override void PrePipelineMutateCameraState(ref CameraState curState, float deltaTime)
        {
            if (IsValid && curState.HasLookAt)
                curState.ReferenceLookAt = GetLookAtPointAndSetTrackedPoint(curState.ReferenceLookAt, curState.ReferenceUp, deltaTime);
        }

        public override void MutateCameraState(ref CameraState curState, float deltaTime)
        {
            if (!IsValid || !curState.HasLookAt)
                return;

            if ((TrackedPoint - curState.ReferenceLookAt).AlmostZero())
            {
                float d = (curState.ReferenceLookAt - curState.CorrectedPosition).magnitude;
                if (d < Epsilon)
                {
                    if (deltaTime >= 0f && VirtualCamera.PreviousStateIsValid)
                        curState.RawOrientation = m_CameraOrientationPrevFrame;
                    return;
                }
            }

            float targetDistance = (TrackedPoint - curState.CorrectedPosition).magnitude;
            if (targetDistance < Epsilon)
            {
                if (deltaTime >= 0f && VirtualCamera.PreviousStateIsValid)
                    curState.RawOrientation = m_CameraOrientationPrevFrame;
                return;
            }

            mCache.UpdateCache(curState.Lens, SoftGuideRect, HardGuideRect, targetDistance);

            Quaternion rigOrientation = curState.RawOrientation;
            bool prevStateValid = deltaTime >= 0f && VirtualCamera.PreviousStateIsValid;
            if (!prevStateValid)
            {
                rigOrientation = Quaternion.LookRotation(TrackedPoint - curState.CorrectedPosition, curState.ReferenceUp);
                Rect rect = mCache.mFovSoftGuideRect;
                if (m_CenterOnActivate)
                    rect = new Rect(rect.center, Vector2.zero);
                RotateToScreenBounds(ref curState, rect, curState.ReferenceLookAt, ref rigOrientation, mCache.mFov, mCache.mFovH, -1f);
            }
            else
            {
                // Start from previous camera orientation shifted for camera movement
                Vector3 dir = m_LookAtPrevFrame - m_CameraPosPrevFrame;
                if (dir.AlmostZero())
                    rigOrientation = Quaternion.LookRotation(m_CameraOrientationPrevFrame * Vector3.forward, curState.ReferenceUp);
                else
                {
                    dir = Quaternion.Euler(m_ScreenOffsetPrevFrame.y, m_ScreenOffsetPrevFrame.x, 0f) * Vector3.forward;
                    rigOrientation = Quaternion.LookRotation(m_CameraOrientationPrevFrame * Vector3.forward, curState.ReferenceUp);
                }

                // Move into soft zone with damping
                RotateToScreenBounds(ref curState, mCache.mFovSoftGuideRect, TrackedPoint, ref rigOrientation, mCache.mFov, mCache.mFovH, deltaTime);

                // Clamp hard to hard zone
                if (VirtualCamera.LookAtTargetAttachment > 1f - Epsilon)
                    RotateToScreenBounds(ref curState, mCache.mFovHardGuideRect, TrackedPoint, ref rigOrientation, mCache.mFov, mCache.mFovH, -1f);
            }

            m_CameraPosPrevFrame = curState.CorrectedPosition;
            m_LookAtPrevFrame = TrackedPoint;
            m_CameraOrientationPrevFrame = rigOrientation.Normalized();
            m_ScreenOffsetPrevFrame = m_CameraOrientationPrevFrame.GetCameraRotationToTarget(m_LookAtPrevFrame - m_CameraPosPrevFrame, curState.ReferenceUp);
            curState.RawOrientation = m_CameraOrientationPrevFrame;
        }

        private void RotateToScreenBounds(
            ref CameraState state, Rect screenRect, Vector3 trackedPoint,
            ref Quaternion rigOrientation, float fov, float fovH, float deltaTime)
        {
            Vector3 targetDir = trackedPoint - state.CorrectedPosition;
            Vector2 rotToRect = rigOrientation.GetCameraRotationToTarget(targetDir, state.ReferenceUp);

            // Clamp vertical (rotToRect.x is pitch degrees; screenRect.y is top=0..bottom=1)
            ClampVerticalBounds(ref screenRect, targetDir, state.ReferenceUp, fov);

            float min = (screenRect.yMin - 0.5f) * fov;
            float max = (screenRect.yMax - 0.5f) * fov;
            if (rotToRect.x < min)
                rotToRect.x -= min;
            else if (rotToRect.x > max)
                rotToRect.x -= max;
            else
                rotToRect.x = 0f;

            min = (screenRect.xMin - 0.5f) * fovH;
            max = (screenRect.xMax - 0.5f) * fovH;
            if (rotToRect.y < min)
                rotToRect.y -= min;
            else if (rotToRect.y > max)
                rotToRect.y -= max;
            else
                rotToRect.y = 0f;

            if (deltaTime >= 0f && VirtualCamera.PreviousStateIsValid)
            {
                rotToRect.x = VirtualCamera.DetachedLookAtTargetDamp(rotToRect.x, m_VerticalDamping, deltaTime);
                rotToRect.y = VirtualCamera.DetachedLookAtTargetDamp(rotToRect.y, m_HorizontalDamping, deltaTime);
            }

            rigOrientation = rigOrientation.ApplyCameraRotation(rotToRect, state.ReferenceUp);
        }

        private static bool ClampVerticalBounds(ref Rect r, Vector3 dir, Vector3 up, float fov)
        {
            float angle = UnityVectorExtensions.Angle(dir, up);
            float halfFov = fov / 2f + 1f;
            if (angle < halfFov)
            {
                float maxY = 1f - (halfFov - angle) / fov;
                if (r.height > maxY)
                {
                    r.yMin = (r.yMin + r.yMax - maxY) * 0.5f;
                    r.yMax = r.yMin + maxY;
                }
                if (r.yMax > maxY)
                    r.y -= r.yMax - maxY;
                return true;
            }
            if (angle > 180f - halfFov)
            {
                float minY = (angle - (180f - halfFov)) / fov;
                if (r.height > 1f - minY)
                {
                    r.yMin = minY;
                    r.yMax = 1f;
                }
                if (r.yMin < minY)
                    r.y += minY - r.yMin;
                return true;
            }
            return false;
        }
    }
}
