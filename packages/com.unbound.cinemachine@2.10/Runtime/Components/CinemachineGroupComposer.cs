// MIT License - Copyright (c) 2026 Unbound Contributors
using Cinemachine.Utility;
using UnityEngine;

namespace Cinemachine
{
    [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
    [AddComponentMenu("")]
    [SaveDuringPlay]
    public class CinemachineGroupComposer : CinemachineComposer
    {
        [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
        public enum FramingMode
        {
            Horizontal = 0,
            Vertical = 1,
            HorizontalAndVertical = 2
        }

        public enum AdjustmentMode
        {
            ZoomOnly = 0,
            DollyOnly = 1,
            DollyThenZoom = 2
        }

        [Space]
        [Tooltip("The bounding box of the targets should occupy this amount of the screen space. 1 means fill the whole screen. 0.5 means fill half the screen, etc.")]
        public float m_GroupFramingSize = 0.8f;

        [Tooltip("What screen dimensions to consider when framing. Can be Horizontal, Vertical, or both")]
        public FramingMode m_FramingMode = FramingMode.HorizontalAndVertical;

        [Range(0f, 20f)]
        [Tooltip("How aggressively the camera tries to frame the group. Small numbers are more responsive, rapidly adjusting the camera to keep the group in the frame. Larger numbers give a more heavy slowly responding camera.")]
        public float m_FrameDamping = 2f;

        [Tooltip("How to adjust the camera to get the desired framing. You can zoom, dolly in/out, or do both.")]
        public AdjustmentMode m_AdjustmentMode = AdjustmentMode.ZoomOnly;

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

        private float m_prevFramingDistance;
        private float m_prevFOV;

        public Bounds LastBounds { get; private set; }
        public Matrix4x4 LastBoundsMatrix { get; private set; }

        private void OnValidate()
        {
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

        public override float GetMaxDampTime()
        {
            return Mathf.Max(base.GetMaxDampTime(), m_FrameDamping);
        }

        public override void MutateCameraState(ref CameraState curState, float deltaTime)
        {
            ICinemachineTargetGroup group = AbstractLookAtTargetGroup;
            if (group == null)
            {
                base.MutateCameraState(ref curState, deltaTime);
                return;
            }

            if (!IsValid || !curState.HasLookAt)
            {
                m_prevFramingDistance = 0f;
                m_prevFOV = 0f;
                return;
            }

            if (group.IsEmpty)
            {
                base.MutateCameraState(ref curState, deltaTime);
                return;
            }

            bool prevStateValid = deltaTime >= 0f && VirtualCamera.PreviousStateIsValid;
            Vector3 up = curState.ReferenceUp;
            Vector3 camPos = curState.CorrectedPosition;
            Vector3 groupPos = group.Sphere.position;
            Vector3 fwd = groupPos - camPos;
            float dist = fwd.magnitude;
            if (dist < Epsilon)
            {
                base.MutateCameraState(ref curState, deltaTime);
                return;
            }
            fwd /= dist;

            // Compute observer matrix looking at group center
            Quaternion observerRot = Quaternion.LookRotation(fwd, up);
            Matrix4x4 observer = Matrix4x4.TRS(camPos, observerRot, Vector3.one);
            Bounds b = group.GetViewSpaceBoundingBox(observer);
            LastBounds = b;
            LastBoundsMatrix = observer;

            LensSettings lens = curState.Lens;
            float targetHeight = GetTargetHeight(b.size / Mathf.Max(0.001f, m_GroupFramingSize), lens.Aspect);

            if (lens.Orthographic)
            {
                float desiredOrtho = Mathf.Clamp(targetHeight * 0.5f, m_MinimumOrthoSize, m_MaximumOrthoSize);
                if (prevStateValid)
                    desiredOrtho = m_prevFOV + VirtualCamera.DetachedLookAtTargetDamp(desiredOrtho - m_prevFOV, m_FrameDamping, deltaTime);
                m_prevFOV = desiredOrtho;
                lens.OrthographicSize = desiredOrtho;
            }
            else
            {
                float zDist = Mathf.Max(Epsilon, b.center.z - b.extents.z);
                float currentFov = lens.FieldOfView;
                float halfFovRad = currentFov * 0.5f * Mathf.Deg2Rad;
                float desiredDist = targetHeight / (2f * Mathf.Max(Epsilon, Mathf.Tan(halfFovRad))) + b.extents.z;

                float dollyOffset = 0f;
                if (m_AdjustmentMode == AdjustmentMode.DollyOnly || m_AdjustmentMode == AdjustmentMode.DollyThenZoom)
                {
                    float clampedDist = Mathf.Clamp(desiredDist, m_MinimumDistance, m_MaximumDistance);
                    dollyOffset = Mathf.Clamp(dist - clampedDist, -m_MaxDollyOut, m_MaxDollyIn);
                    if (prevStateValid)
                        dollyOffset = m_prevFramingDistance + VirtualCamera.DetachedLookAtTargetDamp(dollyOffset - m_prevFramingDistance, m_FrameDamping, deltaTime);
                    m_prevFramingDistance = dollyOffset;
                    curState.PositionCorrection += fwd * dollyOffset;
                    zDist = Mathf.Max(Epsilon, zDist - dollyOffset);
                }

                if (m_AdjustmentMode == AdjustmentMode.ZoomOnly || m_AdjustmentMode == AdjustmentMode.DollyThenZoom)
                {
                    float desiredFov = 2f * Mathf.Atan(targetHeight / (2f * zDist)) * Mathf.Rad2Deg;
                    desiredFov = Mathf.Clamp(desiredFov, m_MinimumFOV, m_MaximumFOV);
                    if (prevStateValid)
                        desiredFov = m_prevFOV + VirtualCamera.DetachedLookAtTargetDamp(desiredFov - m_prevFOV, m_FrameDamping, deltaTime);
                    m_prevFOV = desiredFov;
                    lens.FieldOfView = desiredFov;
                }
            }

            curState.Lens = lens;
            curState.ReferenceLookAt = observer.MultiplyPoint3x4(b.center);
            base.MutateCameraState(ref curState, deltaTime);
        }

        private float GetTargetHeight(Vector2 boundsSize, float aspect)
        {
            switch (m_FramingMode)
            {
                case FramingMode.Horizontal:
                    return Mathf.Max(Epsilon, boundsSize.x) / Mathf.Max(0.01f, aspect);
                case FramingMode.Vertical:
                    return Mathf.Max(Epsilon, boundsSize.y);
                default:
                    return Mathf.Max(Mathf.Max(Epsilon, boundsSize.x) / Mathf.Max(0.01f, aspect),
                                     Mathf.Max(Epsilon, boundsSize.y));
            }
        }
    }
}
