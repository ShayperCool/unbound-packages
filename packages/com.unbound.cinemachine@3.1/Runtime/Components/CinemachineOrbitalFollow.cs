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

        private Vector3 m_TrackedTargetPosition;
        private Vector3 m_PreviousTargetPosition;
        private Vector3 m_PreviousOrbitOffset;
        private Vector3 m_PreviousCameraPosition;
        private Quaternion m_TrackerOrientation = Quaternion.identity;
        private Quaternion m_DesiredLazyOrientation = Quaternion.identity;
        private Quaternion m_AssignedTargetOrientation = Quaternion.identity;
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
                m_TrackedTargetPosition += positionDelta;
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

        private Vector3 ComputeLocalOrbitOffset()
        {
            float scale = Mathf.Max(0.001f, RadialAxis.Value);
            if (OrbitStyle == OrbitStyles.ThreeRing)
            {
                float span = VerticalAxis.Range.y - VerticalAxis.Range.x;
                float t = span > 0.0001f ? Mathf.Clamp01((VerticalAxis.Value - VerticalAxis.Range.x) / span) : 0.5f;
                SplineHelpers.EvaluateThreeRing(in Orbits, t, out float r, out float h);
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

        private Quaternion GetDesiredTrackerOrientation(Vector3 worldUp, bool isInit)
        {
            Quaternion targetRot = FollowTargetRotation;
            switch (TrackerSettings.BindingMode)
            {
                case BindingMode.WorldSpace:
                    return Quaternion.identity;

                case BindingMode.LockToTarget:
                    return targetRot;

                case BindingMode.LockToTargetNoRoll:
                {
                    Vector3 fwd = targetRot * Vector3.forward;
                    if (fwd.ProjectOntoPlane(worldUp).sqrMagnitude < 1e-8f)
                        return isInit ? Quaternion.identity : m_TrackerOrientation;
                    return Quaternion.LookRotation(fwd, worldUp);
                }

                case BindingMode.LockToTargetWithWorldUp:
                {
                    Vector3 fwd = (targetRot * Vector3.forward).ProjectOntoPlane(worldUp);
                    if (fwd.sqrMagnitude < 1e-8f)
                        return isInit ? Quaternion.identity : m_TrackerOrientation;
                    return Quaternion.LookRotation(fwd, worldUp);
                }

                case BindingMode.LockToTargetOnAssign:
                    if (isInit || VirtualCamera.FollowTargetChanged)
                        m_AssignedTargetOrientation = targetRot;
                    return m_AssignedTargetOrientation;

                case BindingMode.LazyFollow:
                {
                    if (isInit)
                    {
                        Vector3 fwd = (targetRot * Vector3.forward).ProjectOntoPlane(worldUp);
                        return fwd.sqrMagnitude < 1e-8f ? Quaternion.identity : Quaternion.LookRotation(fwd, worldUp);
                    }
                    return m_DesiredLazyOrientation;
                }

                default:
                    return Quaternion.identity;
            }
        }

        private float GetRecenteringTargetAngle(Vector3 worldUp, Quaternion trackerOrient)
        {
            Quaternion referenceRot;
            switch (RecenteringTarget)
            {
                case ReferenceFrames.ParentObject:
                    if (transform.parent == null)
                        return HorizontalAxis.Center;
                    referenceRot = transform.parent.rotation;
                    break;

                case ReferenceFrames.TrackingTarget:
                    if (FollowTarget == null)
                        return HorizontalAxis.Center;
                    referenceRot = FollowTargetRotation;
                    break;

                case ReferenceFrames.LookAtTarget:
                    if (LookAtTarget == null)
                        return HorizontalAxis.Center;
                    referenceRot = LookAtTargetRotation;
                    break;

                default:
                    return HorizontalAxis.Center;
            }

            Vector3 trackerFwd = (trackerOrient * Vector3.forward).ProjectOntoPlane(worldUp);
            if (trackerFwd.sqrMagnitude < 1e-8f)
                trackerFwd = Vector3.forward.ProjectOntoPlane(worldUp);
            Vector3 targetFwd = (referenceRot * Vector3.forward).ProjectOntoPlane(worldUp);
            if (trackerFwd.sqrMagnitude < 1e-8f || targetFwd.sqrMagnitude < 1e-8f)
                return HorizontalAxis.Center;

            float angle = UnityVectorExtensions.SignedAngle(trackerFwd, targetFwd, worldUp);
            return HorizontalAxis.ClampValue(angle + HorizontalAxis.Center);
        }

        private Quaternion DampTrackerOrientation(Quaternion current, Quaternion desired, float deltaTime)
        {
            if (TrackerSettings.BindingMode == BindingMode.WorldSpace ||
                TrackerSettings.BindingMode == BindingMode.LockToTargetOnAssign)
                return desired;

            if (TrackerSettings.AngularDampingMode == AngularDampingMode.Quaternion)
            {
                float t = Damper.Damp(1f, TrackerSettings.QuaternionDamping, deltaTime);
                return Quaternion.Slerp(current, desired, t).normalized;
            }

            Quaternion deltaQ = Quaternion.Inverse(current) * desired;
            Vector3 euler = deltaQ.eulerAngles;
            euler.x = UnityVectorExtensions.NormalizeAngle(euler.x);
            euler.y = UnityVectorExtensions.NormalizeAngle(euler.y);
            euler.z = UnityVectorExtensions.NormalizeAngle(euler.z);
            Vector3 dampedEuler = VirtualCamera.DetachedFollowTargetDamp(euler, TrackerSettings.RotationDamping, deltaTime);
            return (current * Quaternion.Euler(dampedEuler)).normalized;
        }

        private static Quaternion ComputeOrbitRotationBypass(
            Vector3 prevSight,
            Vector3 curSight,
            Vector3 worldUp)
        {
            float prevSqr = prevSight.sqrMagnitude;
            float curSqr = curSight.sqrMagnitude;
            if (prevSqr < Epsilon * Epsilon || curSqr < Epsilon * Epsilon)
                return Quaternion.identity;

            // If both sightlines are clear of the up/down poles, compute the exact roll-free
            // LookRotation delta so yawing while pitched never introduces camera roll.
            if (prevSight.ProjectOntoPlane(worldUp).sqrMagnitude > 1e-4f * prevSqr &&
                curSight.ProjectOntoPlane(worldUp).sqrMagnitude > 1e-4f * curSqr)
            {
                Quaternion qPrev = Quaternion.LookRotation(prevSight, worldUp);
                Quaternion qCur = Quaternion.LookRotation(curSight, worldUp);
                return qCur * Quaternion.Inverse(qPrev);
            }

            return UnityVectorExtensions.SafeFromToRotation(prevSight, curSight, worldUp);
        }

        public override void MutateCameraState(ref CameraState curState, float deltaTime)
        {
            if (!IsValid)
                return;

            Vector3 worldUp = curState.ReferenceUp;
            if (worldUp.sqrMagnitude < 1e-10f)
                worldUp = Vector3.up;
            else
                worldUp.Normalize();

            HorizontalAxis.Value = HorizontalAxis.ClampValue(HorizontalAxis.Value);
            VerticalAxis.Value = VerticalAxis.ClampValue(VerticalAxis.Value);
            RadialAxis.Value = RadialAxis.ClampValue(RadialAxis.Value);

            bool snap = !m_Initialized || deltaTime < 0f || !VirtualCamera.PreviousStateIsValid;

            if (deltaTime >= 0f && !snap)
            {
                float recenterAngle = GetRecenteringTargetAngle(worldUp, m_TrackerOrientation);
                HorizontalAxis.UpdateRecentering(deltaTime, HorizontalAxis.TrackValueChange(), recenterAngle);
                VerticalAxis.UpdateRecentering(deltaTime, VerticalAxis.TrackValueChange());
                RadialAxis.UpdateRecentering(deltaTime, RadialAxis.TrackValueChange());
            }
            else
            {
                HorizontalAxis.TrackValueChange();
                VerticalAxis.TrackValueChange();
                RadialAxis.TrackValueChange();
            }

            Vector3 rawTargetPos = FollowTargetPosition + FollowTargetRotation * TargetOffset;

            if (m_PreserveForcedPose)
            {
                m_PreserveForcedPose = false;
                Quaternion forcedOrient = GetDesiredTrackerOrientation(worldUp, true);
                Vector3 forcedOrbit = forcedOrient * ComputeLocalOrbitOffset();
                m_TrackerOrientation = forcedOrient;
                m_DesiredLazyOrientation = forcedOrient;
                m_PreviousTargetPosition = rawTargetPos;
                m_TrackedTargetPosition = m_PreviousCameraPosition - forcedOrbit;
                m_PreviousOrbitOffset = forcedOrbit;
                curState.RawPosition = m_PreviousCameraPosition;
                return;
            }

            if (snap)
            {
                Quaternion initOrient = GetDesiredTrackerOrientation(worldUp, true);
                Vector3 initOrbit = initOrient * ComputeLocalOrbitOffset();
                Vector3 initCamPos = rawTargetPos + initOrbit;
                m_TrackerOrientation = initOrient;
                m_DesiredLazyOrientation = initOrient;
                m_PreviousTargetPosition = rawTargetPos;
                m_TrackedTargetPosition = rawTargetPos;
                m_PreviousOrbitOffset = initOrbit;
                m_PreviousCameraPosition = initCamPos;
                m_Initialized = true;
                curState.RawPosition = initCamPos;
                return;
            }

            Vector3 localOrbitOffset = ComputeLocalOrbitOffset();

            // Update LazyFollow desired heading strictly from target horizontal translation
            // using the undamped desired orbit vector (decoupled from RotationDamping/PositionDamping
            // lag so fast lateral movement cannot overshoot, and mouse orbit never triggers spinning).
            if (TrackerSettings.BindingMode == BindingMode.LazyFollow)
            {
                Vector3 targetMove = rawTargetPos - m_PreviousTargetPosition;
                if (targetMove.ProjectOntoPlane(worldUp).sqrMagnitude > 1e-8f)
                {
                    Vector3 desiredOrbit = m_DesiredLazyOrientation * localOrbitOffset;
                    Vector3 vOld = desiredOrbit.ProjectOntoPlane(worldUp);
                    Vector3 vNew = (desiredOrbit - targetMove).ProjectOntoPlane(worldUp);
                    if (vOld.sqrMagnitude > 1e-4f && vNew.sqrMagnitude > 1e-4f)
                    {
                        float yawDelta = UnityVectorExtensions.SignedAngle(vOld, vNew, worldUp);
                        m_DesiredLazyOrientation = (Quaternion.AngleAxis(yawDelta, worldUp) * m_DesiredLazyOrientation).normalized;
                    }
                }
            }

            Quaternion prevTrackerOrient = m_TrackerOrientation;
            Quaternion desiredOrient = GetDesiredTrackerOrientation(worldUp, false);
            Quaternion trackerOrient = DampTrackerOrientation(prevTrackerOrient, desiredOrient, deltaTime);

            // Damp ONLY the tracked target position; orbital offsets are applied undamped so
            // mouse/gamepad orbiting stays crisp on the orbit sphere/rings without chord-cutting.
            Vector3 targetDelta = rawTargetPos - m_TrackedTargetPosition;
            if (TrackerSettings.BindingMode == BindingMode.WorldSpace)
            {
                m_TrackedTargetPosition += VirtualCamera.DetachedFollowTargetDamp(
                    targetDelta, TrackerSettings.PositionDamping, deltaTime);
            }
            else
            {
                Quaternion dampFrame = trackerOrient;
                if (TrackerSettings.BindingMode == BindingMode.LazyFollow)
                {
                    Vector3 camFwd = (trackerOrient * Quaternion.AngleAxis(HorizontalAxis.Value, Vector3.up) * Vector3.forward)
                        .ProjectOntoPlane(worldUp);
                    if (camFwd.sqrMagnitude > 1e-8f)
                        dampFrame = Quaternion.LookRotation(camFwd, worldUp);
                }

                Vector3 localDelta = Quaternion.Inverse(dampFrame) * targetDelta;
                Vector3 dampedLocal = VirtualCamera.DetachedFollowTargetDamp(
                    localDelta, TrackerSettings.PositionDamping, deltaTime);
                m_TrackedTargetPosition += dampFrame * dampedLocal;
            }

            Vector3 worldOrbitOffset = trackerOrient * localOrbitOffset;
            Vector3 newCamPos = m_TrackedTargetPosition + worldOrbitOffset;

            // Compute RotationDampingBypass from orbital offset rotation so Aim damping does
            // not lag behind user orbiting. For LazyFollow, exclude the lazy tracker swing
            // caused by target translation so Aim damping still smooths lazy follow motion.
            Vector3 prevOrbitForBypass = m_PreviousOrbitOffset;
            if (TrackerSettings.BindingMode == BindingMode.LazyFollow)
            {
                Quaternion lazyStep = trackerOrient * Quaternion.Inverse(prevTrackerOrient);
                prevOrbitForBypass = lazyStep * m_PreviousOrbitOffset;
            }

            Vector3 lookOffset = curState.HasLookAt()
                ? curState.ReferenceLookAt - m_TrackedTargetPosition
                : Vector3.zero;
            Quaternion bypass = ComputeOrbitRotationBypass(
                lookOffset - prevOrbitForBypass,
                lookOffset - worldOrbitOffset,
                worldUp);
            curState.RotationDampingBypass = bypass * curState.RotationDampingBypass;

            m_PreviousTargetPosition = rawTargetPos;
            m_TrackerOrientation = trackerOrient;
            m_PreviousOrbitOffset = worldOrbitOffset;
            m_PreviousCameraPosition = newCamPos;
            curState.RawPosition = newCamPos;
        }
    }
}
