using UnityEngine;
using UnityEngine.Serialization;

namespace Unity.Cinemachine
{
    [DisallowMultipleComponent]
    public partial class CinemachineRotationComposer : CinemachineComponentBase,
        CinemachineFreeLookModifier.IModifiableComposition
    {
        public ScreenComposerSettings Composition = ScreenComposerSettings.Default;
        public bool CenterOnActivate = true;
        [FormerlySerializedAs("TrackedObjectOffset")]
        public Vector3 TargetOffset = Vector3.zero;
        public Vector2 Damping = new Vector2(0.5f, 0.5f);
        public LookaheadSettings Lookahead;

        private Quaternion m_CameraOrientationPrevFrame = Quaternion.identity;
        private PositionPredictor m_Predictor;
        private bool m_Initialized;
        private bool m_PreserveForcedPose;

        public CinemachineRotationComposer() { }

        public override bool IsValid => enabled && LookAtTarget != null;
        public override CinemachineCore.Stage Stage => CinemachineCore.Stage.Aim;

        ScreenComposerSettings CinemachineFreeLookModifier.IModifiableComposition.Composition
        {
            get => Composition;
            set => Composition = value;
        }

        public override float GetMaxDampTime() => Mathf.Max(Damping.x, Damping.y);

        public override void OnTargetObjectWarped(Transform target, Vector3 positionDelta)
        {
            base.OnTargetObjectWarped(target, positionDelta);
            if (target == LookAtTarget)
                m_Predictor.ApplyTransformDelta(positionDelta);
        }

        public override void ForceCameraPosition(Vector3 pos, Quaternion rot)
        {
            base.ForceCameraPosition(pos, rot);
            m_CameraOrientationPrevFrame = rot;
            m_Initialized = true;
            m_PreserveForcedPose = true;
        }

        public override void PrePipelineMutateCameraState(ref CameraState curState, float deltaTime)
        {
            if (IsValid)
                curState.ReferenceLookAt = LookAtTargetPosition + LookAtTargetRotation * TargetOffset;
        }

        public override void MutateCameraState(ref CameraState curState, float deltaTime)
        {
            if (!IsValid)
                return;

            Vector3 tracked = LookAtTargetPosition + LookAtTargetRotation * TargetOffset;
            if (Lookahead.Enabled && Lookahead.Time > 0.0001f)
            {
                m_Predictor.Smoothing = Lookahead.Smoothing;
                m_Predictor.AddPosition(tracked, deltaTime);
                Vector3 delta = m_Predictor.PredictPositionDelta(Lookahead.Time);
                if (Lookahead.IgnoreY)
                    delta = delta.ProjectOntoPlane(curState.ReferenceUp);
                tracked += delta;
            }
            else
            {
                m_Predictor.Reset();
            }

            curState.ReferenceLookAt = tracked;
            Vector3 dir = tracked - curState.RawPosition;
            float dirSqrMag = dir.sqrMagnitude;
            if (dirSqrMag < Epsilon * Epsilon)
                return;
            Vector3 dirNorm = dir / Mathf.Sqrt(dirSqrMag);

            Vector3 up = curState.ReferenceUp;
            if (up.sqrMagnitude < 1e-10f)
                up = Vector3.up;
            else
                up.Normalize();

            float aspect = curState.Lens.Aspect;
            float vFov = Mathf.Clamp(curState.Lens.FieldOfView, 0.01f, 179f);
            float tanHalfV = Mathf.Tan(vFov * 0.5f * Mathf.Deg2Rad);
            float tanHalfH = tanHalfV * aspect;

            if (m_PreserveForcedPose)
            {
                m_PreserveForcedPose = false;
                curState.RawOrientation = m_CameraOrientationPrevFrame;
                return;
            }

            Rect angularDeadZone = ScreenRectToAngularRect(Composition.DeadZoneRect, tanHalfH, tanHalfV);

            bool snap = !m_Initialized || deltaTime < 0f || !VirtualCamera.PreviousStateIsValid;
            Quaternion rigOrientation;
            if (snap)
            {
                m_Initialized = true;
                rigOrientation = AlignWithUp(curState.RawOrientation, up);
            }
            else
            {
                rigOrientation = curState.RotationDampingBypass * m_CameraOrientationPrevFrame;
            }

            // Scale-invariant pole cone (~0.057 deg, safely above Epsilon^2 = 1e-8 used by AlmostZero).
            // Keep raw dir when |dir| >= 1 so normal-distance non-pole framing avoids extra pre-normalization rounding,
            // while ensuring |effectiveDir.ProjectOntoPlane(up)|^2 >= 1e-6 >> Epsilon^2 at every distance.
            bool atPole = dirNorm.ProjectOntoPlane(up).sqrMagnitude < 1e-6f;
            Vector3 nonPoleDir = dirSqrMag < 1f ? dirNorm : dir;
            Quaternion targetOrient = ComputeTargetOrientation(nonPoleDir, up, rigOrientation, atPole);
            Vector3 effectiveDir = atPole ? (targetOrient * Vector3.forward) : nonPoleDir;
            Vector2 rotToTarget = rigOrientation.GetCameraRotationToTarget(effectiveDir, up);
            Vector2 newOffset;

            if (snap)
            {
                if (CenterOnActivate)
                {
                    Vector2 centerDeg = angularDeadZone.center;
                    Vector2 targetOffset = new Vector2(centerDeg.y, atPole ? 0f : centerDeg.x);
                    Vector2 snapDelta = rotToTarget - targetOffset;
                    if (Mathf.Abs(snapDelta.x) < Epsilon && Mathf.Abs(snapDelta.y) < Epsilon)
                    {
                        m_CameraOrientationPrevFrame = rigOrientation;
                        curState.RawOrientation = rigOrientation;
                        return;
                    }
                    newOffset = targetOffset;
                }
                else
                {
                    float clampedYaw = atPole ? 0f : Mathf.Clamp(rotToTarget.y, angularDeadZone.xMin, angularDeadZone.xMax);
                    float clampedPitch = Mathf.Clamp(rotToTarget.x, angularDeadZone.yMin, angularDeadZone.yMax);
                    if (clampedYaw == rotToTarget.y && clampedPitch == rotToTarget.x)
                    {
                        m_CameraOrientationPrevFrame = rigOrientation;
                        curState.RawOrientation = rigOrientation;
                        return;
                    }
                    newOffset = new Vector2(clampedPitch, clampedYaw);
                }
            }
            else
            {
                float excessYaw = 0f;
                if (!atPole)
                {
                    if (rotToTarget.y < angularDeadZone.xMin)
                        excessYaw = rotToTarget.y - angularDeadZone.xMin;
                    else if (rotToTarget.y > angularDeadZone.xMax)
                        excessYaw = rotToTarget.y - angularDeadZone.xMax;
                }

                float excessPitch = 0f;
                if (rotToTarget.x < angularDeadZone.yMin)
                    excessPitch = rotToTarget.x - angularDeadZone.yMin;
                else if (rotToTarget.x > angularDeadZone.yMax)
                    excessPitch = rotToTarget.x - angularDeadZone.yMax;

                float dampedPitch = excessPitch != 0f
                    ? VirtualCamera.DetachedLookAtTargetDamp(excessPitch, Damping.y, deltaTime)
                    : 0f;
                float dampedYaw = excessYaw != 0f
                    ? VirtualCamera.DetachedLookAtTargetDamp(excessYaw, Damping.x, deltaTime)
                    : 0f;

                newOffset = new Vector2(rotToTarget.x - dampedPitch, atPole ? 0f : rotToTarget.y - dampedYaw);
            }

            // Hard limits clamping: keep target within angular HardLimitsRect
            if (Composition.HardLimits.Enabled)
            {
                Rect angularHard = ScreenRectToAngularRect(Composition.HardLimitsRect, tanHalfH, tanHalfV);
                if (!atPole)
                    newOffset.y = Mathf.Clamp(newOffset.y, angularHard.xMin, angularHard.xMax);
                newOffset.x = Mathf.Clamp(newOffset.x, angularHard.yMin, angularHard.yMax);
            }

            Quaternion newRot = ApplyOffsetClampedToPoles(targetOrient, -newOffset, up);
            m_CameraOrientationPrevFrame = newRot;
            curState.RawOrientation = newRot;
        }

        private static Rect ScreenRectToAngularRect(Rect screenRect, float tanHalfH, float tanHalfV)
        {
            float ax0 = Mathf.Atan(2f * (screenRect.xMin - 0.5f) * tanHalfH) * Mathf.Rad2Deg;
            float ax1 = screenRect.xMax == screenRect.xMin
                ? ax0
                : Mathf.Atan(2f * (screenRect.xMax - 0.5f) * tanHalfH) * Mathf.Rad2Deg;
            float ay0 = Mathf.Atan(2f * (screenRect.yMin - 0.5f) * tanHalfV) * Mathf.Rad2Deg;
            float ay1 = screenRect.yMax == screenRect.yMin
                ? ay0
                : Mathf.Atan(2f * (screenRect.yMax - 0.5f) * tanHalfV) * Mathf.Rad2Deg;
            return Rect.MinMaxRect(Mathf.Min(ax0, ax1), Mathf.Min(ay0, ay1), Mathf.Max(ax0, ax1), Mathf.Max(ay0, ay1));
        }

        private static Quaternion AlignWithUp(Quaternion orient, Vector3 up)
        {
            Vector3 fwd = orient * Vector3.forward;
            if (fwd.ProjectOntoPlane(up).sqrMagnitude < 1e-10f)
                return orient;
            return Quaternion.LookRotation(fwd, up);
        }

        private static Quaternion ComputeTargetOrientation(Vector3 dir, Vector3 up, Quaternion fallbackOrient, bool atPole)
        {
            if (atPole)
            {
                // Target is at/near zenith or nadir: preserve fallback horizontal heading without spinning or snapping
                Vector3 horizFwd = (fallbackOrient * Vector3.forward).ProjectOntoPlane(up);
                if (horizFwd.sqrMagnitude < 1e-10f)
                    horizFwd = Vector3.forward.ProjectOntoPlane(up);
                if (horizFwd.sqrMagnitude < 1e-10f)
                    horizFwd = Vector3.right.ProjectOntoPlane(up);
                horizFwd.Normalize();
                float polePitch = Vector3.Dot(dir, up) >= 0f ? -89.5f : 89.5f;
                return Quaternion.LookRotation(horizFwd, up) * Quaternion.AngleAxis(polePitch, Vector3.right);
            }
            return Quaternion.LookRotation(dir, up);
        }

        private static Quaternion ApplyOffsetClampedToPoles(Quaternion targetOrient, Vector2 rot, Vector3 up)
        {
            // Keep camera pitch strictly inside (-89.5, +89.5) deg so steep targets + vertical screen offsets never flip upside down.
            const float maxPitchDeg = 89.5f;
            Vector3 fwd = targetOrient * Vector3.forward;
            float sinElev = Mathf.Clamp(Vector3.Dot(fwd, up), -1f, 1f);
            float basePitchDeg = -Mathf.Asin(sinElev) * Mathf.Rad2Deg;
            float desiredPitchDeg = basePitchDeg + rot.x;
            if (desiredPitchDeg > maxPitchDeg || desiredPitchDeg < -maxPitchDeg)
            {
                float clampedPitchDeg = Mathf.Clamp(desiredPitchDeg, -maxPitchDeg, maxPitchDeg);
                rot.x = clampedPitchDeg - basePitchDeg;
            }
            return targetOrient.ApplyCameraRotation(rot, up).normalized;
        }
    }
}
