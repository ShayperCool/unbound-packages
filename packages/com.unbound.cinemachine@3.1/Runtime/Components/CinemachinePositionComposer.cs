using UnityEngine;
using UnityEngine.Serialization;

namespace Unity.Cinemachine
{
    [DisallowMultipleComponent]
    public partial class CinemachinePositionComposer : CinemachineComponentBase,
        CinemachineFreeLookModifier.IModifiableComposition,
        CinemachineFreeLookModifier.IModifiableDistance,
        CinemachineFreeLookModifier.IModifiablePositionDamping
    {
        public float CameraDistance = 10f;
        public float DeadZoneDepth = 0f;
        public ScreenComposerSettings Composition = ScreenComposerSettings.Default;
        public bool CenterOnActivate = true;
        [FormerlySerializedAs("TrackedObjectOffset")]
        public Vector3 TargetOffset = Vector3.zero;
        public Vector3 Damping = Vector3.one;
        public LookaheadSettings Lookahead;

        private Vector3 m_PreviousCameraPosition;
        private Quaternion m_PreviousOrientation;
        private PositionPredictor m_Predictor;
        private bool m_Initialized;
        private bool m_PreserveForcedPose;

        public CinemachinePositionComposer() { }

        public override bool IsValid => enabled && FollowTarget != null;
        public override CinemachineCore.Stage Stage => CinemachineCore.Stage.Body;
        public override bool BodyAppliesAfterAim => true;

        ScreenComposerSettings CinemachineFreeLookModifier.IModifiableComposition.Composition
        {
            get => Composition;
            set => Composition = value;
        }

        float CinemachineFreeLookModifier.IModifiableDistance.Distance
        {
            get => CameraDistance;
            set => CameraDistance = value;
        }

        Vector3 CinemachineFreeLookModifier.IModifiablePositionDamping.PositionDamping
        {
            get => Damping;
            set => Damping = value;
        }

        public override float GetMaxDampTime()
        {
            return Mathf.Max(Damping.x, Mathf.Max(Damping.y, Damping.z));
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

        // Screen Y increases downwards, camera Y upwards.
        private static Vector3 Constrain(Vector3 point, Rect rect, float width, float height)
        {
            float x = Mathf.Clamp(point.x, (rect.xMin - 0.5f) * width, (rect.xMax - 0.5f) * width);
            float y = Mathf.Clamp(point.y, (0.5f - rect.yMax) * height, (0.5f - rect.yMin) * height);
            return new Vector3(point.x - x, point.y - y, 0f);
        }

        public override void MutateCameraState(ref CameraState curState, float deltaTime)
        {
            if (!IsValid)
                return;

            Quaternion camRot = curState.RawOrientation;
            Quaternion invRot = Quaternion.Inverse(camRot);
            Vector3 tracked = FollowTargetPosition + FollowTargetRotation * TargetOffset;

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

            float dist = Mathf.Max(0.01f, CameraDistance);
            float halfHeight = curState.Lens.Orthographic
                ? curState.Lens.OrthographicSize
                : dist * Mathf.Tan(curState.Lens.FieldOfView * 0.5f * Mathf.Deg2Rad);
            float halfWidth = halfHeight * curState.Lens.Aspect;
            float fullWidth = Mathf.Max(0.0001f, halfWidth * 2f);
            float fullHeight = Mathf.Max(0.0001f, halfHeight * 2f);

            if (m_PreserveForcedPose)
            {
                m_PreserveForcedPose = false;
                m_PreviousOrientation = camRot;
                curState.RawPosition = m_PreviousCameraPosition;
                return;
            }

            bool snap = !m_Initialized || deltaTime < 0f || !VirtualCamera.PreviousStateIsValid;
            if (snap)
            {
                if (CenterOnActivate || !m_Initialized)
                {
                    // Place camera so target projects to Composition.ScreenPosition at depth = dist
                    Vector3 desiredLocalOffset = new Vector3(
                        -Composition.ScreenPosition.x * fullWidth,
                        Composition.ScreenPosition.y * fullHeight,
                        -dist);
                    m_PreviousCameraPosition = tracked + camRot * desiredLocalOffset;
                }
                else
                {
                    m_PreviousCameraPosition = curState.RawPosition;
                }
                m_Initialized = true;
                m_PreviousOrientation = camRot;
                curState.RawPosition = m_PreviousCameraPosition;
                return;
            }

            // A turn orbits the tracked point. Carry the previous camera around
            // that pivot, then damp the remaining translation in camera space.
            Quaternion turn = camRot * Quaternion.Inverse(m_PreviousOrientation);
            Vector3 origin = tracked + turn * (m_PreviousCameraPosition - tracked);
            Vector3 localCamera = invRot * origin;
            Vector3 localTarget = invRot * tracked - localCamera;

            // Resolve distance first, then project the screen limits at that depth.
            float halfZone = Mathf.Max(0f, DeadZoneDepth * 0.5f);
            float depth = Mathf.Clamp(localTarget.z, dist - halfZone, dist + halfZone);
            float scale = curState.Lens.Orthographic ? 1f : Mathf.Max(0.01f, depth) / dist;
            float width = fullWidth * scale;
            float height = fullHeight * scale;
            Vector3 localError = Constrain(localTarget, Composition.DeadZoneRect, width, height);
            localError.z = localTarget.z - depth;

            Vector3 dampedMove = VirtualCamera.DetachedFollowTargetDamp(localError, Damping, deltaTime);

            if (Composition.HardLimits.Enabled)
                dampedMove += Constrain(localTarget - dampedMove, Composition.HardLimitsRect, width, height);

            // Do not accumulate coordinate conversion roundoff while resting inside a zone.
            if (!m_PreviousOrientation.Equals(camRot) || dampedMove.sqrMagnitude > 0f)
                m_PreviousCameraPosition = camRot * (localCamera + dampedMove);
            m_PreviousOrientation = camRot;
            curState.RawPosition = m_PreviousCameraPosition;
        }
    }
}
