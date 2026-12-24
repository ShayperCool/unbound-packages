// MIT License - Copyright (c) 2026 Unbound Contributors
using Cinemachine.Utility;
using UnityEngine;

namespace Cinemachine
{
    [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
    [AddComponentMenu("")]
    [SaveDuringPlay]
    public class CinemachinePOV : CinemachineComponentBase
    {
        public enum RecenterTargetMode
        {
            None = 0,
            FollowTargetForward = 1,
            LookAtTargetForward = 2
        }

        public RecenterTargetMode m_RecenterTarget = RecenterTargetMode.None;

        [Tooltip("The Vertical axis. Value is -90..90. Controls the vertical orientation")]
        [AxisStateProperty]
        public AxisState m_VerticalAxis = new AxisState(-70f, 70f, false, false, 300f, 0.1f, 0.1f, "Mouse Y", true);

        [Tooltip("Controls how automatic recentering of the Vertical axis is accomplished")]
        public AxisState.Recentering m_VerticalRecentering = new AxisState.Recentering(false, 1f, 2f);

        [Tooltip("The Horizontal axis. Value is -180..180. Controls the horizontal orientation")]
        [AxisStateProperty]
        public AxisState m_HorizontalAxis = new AxisState(-180f, 180f, true, false, 300f, 0.1f, 0.1f, "Mouse X", false);

        [Tooltip("Controls how automatic recentering of the Horizontal axis is accomplished")]
        public AxisState.Recentering m_HorizontalRecentering = new AxisState.Recentering(false, 1f, 2f);

        [HideInInspector]
        [Tooltip("Obsolete - no longer used")]
        public bool m_ApplyBeforeBody;

        private Quaternion m_PreviousCameraRotation = Quaternion.identity;

        public override bool IsValid => enabled;

        public override CinemachineCore.Stage Stage => CinemachineCore.Stage.Aim;

        public override bool RequiresUserInput => true;

        private void OnValidate()
        {
            m_VerticalAxis.Validate();
            m_VerticalRecentering.Validate();
            m_HorizontalAxis.Validate();
            m_HorizontalRecentering.Validate();
        }

        private void OnEnable()
        {
            UpdateInputAxisProvider();
        }

        public void UpdateInputAxisProvider()
        {
            m_HorizontalAxis.SetInputAxisProvider(0, null);
            m_VerticalAxis.SetInputAxisProvider(1, null);
            if (VirtualCamera != null)
            {
                var provider = VirtualCamera.GetInputAxisProvider();
                if (provider != null)
                {
                    m_HorizontalAxis.SetInputAxisProvider(0, provider);
                    m_VerticalAxis.SetInputAxisProvider(1, provider);
                }
            }
        }

        public override void PrePipelineMutateCameraState(ref CameraState state, float deltaTime)
        {
        }

        public override void MutateCameraState(ref CameraState curState, float deltaTime)
        {
            if (!IsValid)
                return;

            if (deltaTime >= 0f && CinemachineCore.Instance.IsLive(VirtualCamera))
            {
                if (m_HorizontalAxis.Update(deltaTime))
                    m_HorizontalRecentering.CancelRecentering();
                if (m_VerticalAxis.Update(deltaTime))
                    m_VerticalRecentering.CancelRecentering();
            }

            Vector2 recenterTarget = GetRecenterTarget();
            m_HorizontalRecentering.DoRecentering(ref m_HorizontalAxis, deltaTime, recenterTarget.x);
            m_VerticalRecentering.DoRecentering(ref m_VerticalAxis, deltaTime, recenterTarget.y);

            Quaternion rot = Quaternion.Euler(m_VerticalAxis.Value, m_HorizontalAxis.Value, 0f);
            Transform parent = VirtualCamera.transform.parent;
            if (parent != null)
                rot = parent.rotation * rot;
            else
                rot = Quaternion.FromToRotation(Vector3.up, curState.ReferenceUp) * rot;

            curState.RawOrientation = rot;
            m_PreviousCameraRotation = rot;
        }

        public Vector2 GetRecenterTarget()
        {
            Transform t = null;
            switch (m_RecenterTarget)
            {
                case RecenterTargetMode.FollowTargetForward:
                    t = VirtualCamera.Follow;
                    break;
                case RecenterTargetMode.LookAtTargetForward:
                    t = VirtualCamera.LookAt;
                    break;
            }
            if (t != null)
            {
                Vector3 fwd = t.forward;
                Transform parent = VirtualCamera.transform.parent;
                if (parent != null)
                    fwd = Quaternion.Inverse(parent.rotation) * fwd;
                Vector3 v = Quaternion.FromToRotation(Vector3.forward, fwd).eulerAngles;
                return new Vector2(NormalizeAngle(v.y), NormalizeAngle(v.x));
            }
            return Vector2.zero;
        }

        private static float NormalizeAngle(float angle)
        {
            return ((angle + 180f) % 360f) - 180f;
        }

        public override void ForceCameraPosition(Vector3 pos, Quaternion rot)
        {
            SetAxesForRotation(rot);
        }

        public override bool OnTransitionFromCamera(
            ICinemachineCamera fromCam, Vector3 worldUp, float deltaTime,
            ref CinemachineVirtualCameraBase.TransitionParams transitionParams)
        {
            m_HorizontalRecentering.DoRecentering(ref m_HorizontalAxis, -1f, 0f);
            m_VerticalRecentering.DoRecentering(ref m_VerticalAxis, -1f, 0f);
            m_HorizontalRecentering.CancelRecentering();
            m_VerticalRecentering.CancelRecentering();
            if (fromCam != null && transitionParams.m_InheritPosition && !CinemachineCore.Instance.IsLiveInBlend(VirtualCamera))
            {
                SetAxesForRotation(fromCam.State.RawOrientation);
                return true;
            }
            return false;
        }

        private void SetAxesForRotation(Quaternion targetRot)
        {
            Vector3 up = VcamState.ReferenceUp;
            Vector3 fwd = Vector3.forward;
            Transform parent = VirtualCamera.transform.parent;
            if (parent != null)
                fwd = parent.rotation * fwd;

            m_HorizontalAxis.Value = 0f;
            m_HorizontalAxis.Reset();
            Vector3 targetFwd = targetRot * Vector3.forward;
            Vector3 source = fwd.ProjectOntoPlane(up);
            Vector3 dest = targetFwd.ProjectOntoPlane(up);
            if (!source.AlmostZero() && !dest.AlmostZero())
                m_HorizontalAxis.Value = Vector3.SignedAngle(source, dest, up);

            m_VerticalAxis.Value = 0f;
            m_VerticalAxis.Reset();
            fwd = Quaternion.AngleAxis(m_HorizontalAxis.Value, up) * fwd;
            Vector3 right = Vector3.Cross(up, fwd);
            if (!right.AlmostZero())
                m_VerticalAxis.Value = Vector3.SignedAngle(fwd, targetFwd, right);
        }
    }
}
