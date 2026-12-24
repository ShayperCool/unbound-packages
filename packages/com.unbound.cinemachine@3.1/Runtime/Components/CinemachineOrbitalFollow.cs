using System;
using System.Collections.Generic;
using UnityEngine;
using Unity.Cinemachine.TargetTracking;

namespace Unity.Cinemachine
{
    [DisallowMultipleComponent]
    public partial class CinemachineOrbitalFollow : CinemachineComponentBase,
        CinemachineFreeLookModifier.IModifiableDistance,
        CinemachineFreeLookModifier.IModifiablePositionDamping,
        CinemachineFreeLookModifier.IModifierValueSource,
        IInputAxisOwner,
        IInputAxisResetSource
    {
        public Vector3 TargetOffset = Vector3.zero;
        public TrackerSettings TrackerSettings = TrackerSettings.Default;
        public OrbitStyles OrbitStyle = OrbitStyles.Sphere;
        public float Radius = 10f;
        public Cinemachine3OrbitRig.Settings Orbits = Cinemachine3OrbitRig.Settings.Default;
        public ReferenceFrames RecenteringTarget = ReferenceFrames.AxisCenter;

        public InputAxis HorizontalAxis = new InputAxis
        {
            Value = 0f,
            Center = 0f,
            Range = new Vector2(-180f, 180f),
            Wrap = true,
            Recentering = new InputAxis.RecenteringSettings { Enabled = false, Wait = 1f, Time = 2f },
        };

        public InputAxis VerticalAxis = new InputAxis
        {
            Value = 17.5f,
            Center = 17.5f,
            Range = new Vector2(-10f, 45f),
            Wrap = false,
            Recentering = new InputAxis.RecenteringSettings { Enabled = false, Wait = 1f, Time = 2f },
        };

        public InputAxis RadialAxis = new InputAxis
        {
            Value = 1f,
            Center = 1f,
            Range = new Vector2(1f, 1f),
            Wrap = false,
            Recentering = new InputAxis.RecenteringSettings { Enabled = false, Wait = 1f, Time = 2f },
        };

        public enum OrbitStyles
        {
            Sphere = 0,
            ThreeRing = 1,
        }

        public enum ReferenceFrames
        {
            AxisCenter = 0,
            ParentObject = 1,
            TrackingTarget = 2,
            LookAtTarget = 3,
        }

        private Vector3 m_PreviousTargetPosition;
        private Vector3 m_PreviousCameraPosition;
        private bool m_Initialized;
        private bool m_PreserveForcedPose;
        private Action m_ResetHandler;

        public CinemachineOrbitalFollow() { }

        public override bool IsValid => enabled && FollowTarget != null;
        public override CinemachineCore.Stage Stage => CinemachineCore.Stage.Body;

        float CinemachineFreeLookModifier.IModifiableDistance.Distance
        {
            get => Radius;
            set => Radius = value;
        }

        Vector3 CinemachineFreeLookModifier.IModifiablePositionDamping.PositionDamping
        {
            get => TrackerSettings.PositionDamping;
            set => TrackerSettings.PositionDamping = value;
        }

        float CinemachineFreeLookModifier.IModifierValueSource.NormalizedModifierValue
        {
            get
            {
                float span = VerticalAxis.Range.y - VerticalAxis.Range.x;
                if (span <= 0.0001f) return 0f;
                float norm = Mathf.Clamp01((VerticalAxis.Value - VerticalAxis.Range.x) / span);
                return norm * 2f - 1f;
            }
        }

        bool IInputAxisResetSource.HasResetHandler => m_ResetHandler != null;

        void IInputAxisResetSource.RegisterResetHandler(Action handler) => m_ResetHandler += handler;
        void IInputAxisResetSource.UnregisterResetHandler(Action handler) => m_ResetHandler -= handler;

        void IInputAxisOwner.GetInputAxes(List<IInputAxisOwner.AxisDescriptor> axes)
        {
            axes.Add(new IInputAxisOwner.AxisDescriptor
            {
                DrivenAxis = () => ref HorizontalAxis,
                Name = "Look Orbit X",
                Hint = IInputAxisOwner.AxisDescriptor.Hints.X,
            });
            axes.Add(new IInputAxisOwner.AxisDescriptor
            {
                DrivenAxis = () => ref VerticalAxis,
                Name = "Look Orbit Y",
                Hint = IInputAxisOwner.AxisDescriptor.Hints.Y | IInputAxisOwner.AxisDescriptor.Hints.Default,
            });
            axes.Add(new IInputAxisOwner.AxisDescriptor
            {
                DrivenAxis = () => ref RadialAxis,
                Name = "Orbit Scale",
                Hint = IInputAxisOwner.AxisDescriptor.Hints.Default,
            });
        }

        public override float GetMaxDampTime() => TrackerSettings.GetMaxDampTime();

        public override void OnTargetObjectWarped(Transform target, Vector3 positionDelta)
        {
            base.OnTargetObjectWarped(target, positionDelta);
            if (target == FollowTarget)
            {
                m_PreviousTargetPosition += positionDelta;
                m_PreviousCameraPosition += positionDelta;
            }
        }

        public override void ForceCameraPosition(Vector3 pos, Quaternion rot)
        {
            base.ForceCameraPosition(pos, rot);
            m_PreviousCameraPosition = pos;
            m_Initialized = true;
            m_PreserveForcedPose = true;
        }

        public override bool OnTransitionFromCamera(ICinemachineCamera fromCam, Vector3 worldUp, float deltaTime)
        {
            bool inherit = (VirtualCamera is CinemachineCamera cmCam)
                ? (cmCam.BlendHint & CinemachineCore.BlendHints.InheritPosition) != 0
                : (VirtualCamera.State.BlendHint & CameraState.BlendHints.InheritPosition) != 0;
            if (fromCam != null && inherit)
            {
                m_PreviousCameraPosition = fromCam.State.RawPosition;
                m_Initialized = true;
                m_PreserveForcedPose = true;
                return true;
            }
            return false;
        }

        private Vector3 ComputeOrbitOffset()
        {
            float scale = Mathf.Max(0.001f, RadialAxis.Value);
            if (OrbitStyle == OrbitStyles.ThreeRing)
            {
                float span = VerticalAxis.Range.y - VerticalAxis.Range.x;
                float t = span > 0.0001f ? Mathf.Clamp01((VerticalAxis.Value - VerticalAxis.Range.x) / span) : 0.5f;
                float h, r;
                if (t < 0.5f)
                {
                    float u = t * 2f;
                    h = Mathf.Lerp(Orbits.Bottom.Height, Orbits.Center.Height, u);
                    r = Mathf.Lerp(Orbits.Bottom.Radius, Orbits.Center.Radius, u);
                }
                else
                {
                    float u = (t - 0.5f) * 2f;
                    h = Mathf.Lerp(Orbits.Center.Height, Orbits.Top.Height, u);
                    r = Mathf.Lerp(Orbits.Center.Radius, Orbits.Top.Radius, u);
                }
                Quaternion yaw = Quaternion.AngleAxis(HorizontalAxis.Value, Vector3.up);
                return yaw * new Vector3(0f, h * scale, -r * scale);
            }
            else
            {
                float dist = Mathf.Max(0.01f, Radius) * scale;
                Quaternion orbitRot = Quaternion.Euler(VerticalAxis.Value, HorizontalAxis.Value, 0f);
                return orbitRot * new Vector3(0f, 0f, -dist);
            }
        }

        public override void MutateCameraState(ref CameraState curState, float deltaTime)
        {
            if (!IsValid)
                return;

            HorizontalAxis.Value = HorizontalAxis.ClampValue(HorizontalAxis.Value);
            VerticalAxis.Value = VerticalAxis.ClampValue(VerticalAxis.Value);
            RadialAxis.Value = RadialAxis.ClampValue(RadialAxis.Value);

            if (deltaTime >= 0f)
            {
                HorizontalAxis.UpdateRecentering(deltaTime, HorizontalAxis.TrackValueChange());
                VerticalAxis.UpdateRecentering(deltaTime, VerticalAxis.TrackValueChange());
                RadialAxis.UpdateRecentering(deltaTime, RadialAxis.TrackValueChange());
            }

            Vector3 targetPos = FollowTargetPosition + FollowTargetRotation * TargetOffset;
            Quaternion refRot = Quaternion.identity;
            if (TrackerSettings.BindingMode == BindingMode.LockToTarget)
                refRot = FollowTargetRotation;
            else if (TrackerSettings.BindingMode == BindingMode.LockToTargetWithWorldUp)
            {
                Vector3 fwd = (FollowTargetRotation * Vector3.forward).ProjectOntoPlane(curState.ReferenceUp);
                if (!fwd.AlmostZero())
                    refRot = Quaternion.LookRotation(fwd, curState.ReferenceUp);
            }

            if (m_PreserveForcedPose)
            {
                m_PreserveForcedPose = false;
                m_PreviousTargetPosition = targetPos;
                curState.RawPosition = m_PreviousCameraPosition;
                return;
            }

            Vector3 desiredPos = targetPos + refRot * ComputeOrbitOffset();
            bool snap = !m_Initialized || deltaTime < 0f || !VirtualCamera.PreviousStateIsValid;
            if (snap)
            {
                m_PreviousTargetPosition = targetPos;
                m_PreviousCameraPosition = desiredPos;
                m_Initialized = true;
                curState.RawPosition = desiredPos;
                return;
            }

            Vector3 delta = desiredPos - m_PreviousCameraPosition;
            Vector3 damped = VirtualCamera.DetachedFollowTargetDamp(delta, TrackerSettings.PositionDamping, deltaTime);
            m_PreviousTargetPosition = targetPos;
            m_PreviousCameraPosition += damped;
            curState.RawPosition = m_PreviousCameraPosition;
        }
    }
}
