using System;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Splines;

namespace Unity.Cinemachine
{
    [DisallowMultipleComponent]
    public partial class CinemachineSplineDolly : CinemachineComponentBase, ISplineReferencer
    {
        [SerializeField]
        [FormerlySerializedAs("SplineSettings")]
        private SplineSettings m_SplineSettings;

        public Vector3 SplineOffset = Vector3.zero;

        [FormerlySerializedAs("CameraUp")]
        public RotationMode CameraRotation = RotationMode.Default;

        public DampingSettings Damping = new DampingSettings
        {
            Enabled = false,
            Position = Vector3.zero,
            Angular = 0f,
        };

        public SplineAutoDolly AutomaticDolly;

        [SerializeField]
        [HideInInspector]
        [FormerlySerializedAs("CameraPosition")]
        private float m_LegacyPosition;

        [SerializeField]
        [HideInInspector]
        [FormerlySerializedAs("PositionUnits")]
        private PathIndexUnit m_LegacyUnits;

        [SerializeField]
        [HideInInspector]
        [FormerlySerializedAs("Spline")]
        private SplineContainer m_LegacySpline;

        public enum RotationMode
        {
            Default = 0,
            Spline = 1,
            SplineNoRoll = 2,
            FollowTarget = 3,
            FollowTargetNoRoll = 4,
        }

        [Serializable]
        public partial struct DampingSettings
        {
            public bool Enabled;
            public Vector3 Position;
            public float Angular;
        }

        private Vector3 m_PreviousPosition;
        private Quaternion m_PreviousOrientation = Quaternion.identity;
        private bool m_Initialized;

        public CinemachineSplineDolly() { }

        public SplineSettings SplineSettings => m_SplineSettings;

        public SplineContainer Spline
        {
            get => m_SplineSettings.Spline;
            set => m_SplineSettings.Spline = value;
        }

        public float CameraPosition
        {
            get => m_SplineSettings.Position;
            set => m_SplineSettings.Position = value;
        }

        public PathIndexUnit PositionUnits
        {
            get => m_SplineSettings.Units;
            set => m_SplineSettings.ChangeUnitPreservePosition(value);
        }

        public override bool IsValid => enabled && m_SplineSettings.Spline != null && m_SplineSettings.Spline.Spline != null && m_SplineSettings.Spline.Spline.Count > 0;
        public override CinemachineCore.Stage Stage => CinemachineCore.Stage.Body;

        protected override void OnEnable()
        {
            base.OnEnable();
            if (m_SplineSettings.Spline == null && m_LegacySpline != null)
            {
                m_SplineSettings.Spline = m_LegacySpline;
                m_SplineSettings.Position = m_LegacyPosition;
                m_SplineSettings.Units = m_LegacyUnits;
            }
        }

        protected override void OnDisable()
        {
            base.OnDisable();
        }

        public override float GetMaxDampTime()
        {
            if (!Damping.Enabled)
                return 0f;
            return Mathf.Max(Damping.Angular, Mathf.Max(Damping.Position.x, Mathf.Max(Damping.Position.y, Damping.Position.z)));
        }

        public override void MutateCameraState(ref CameraState curState, float deltaTime)
        {
            if (!IsValid)
                return;

            var container = m_SplineSettings.Spline;
            if (AutomaticDolly.Enabled && AutomaticDolly.Method != null && deltaTime >= 0f)
            {
                if (!AutomaticDolly.Method.RequiresTrackingTarget || FollowTarget != null)
                {
                    m_SplineSettings.Position = AutomaticDolly.Method.GetSplinePosition(
                        this, FollowTarget, container, m_SplineSettings.Position, m_SplineSettings.Units, deltaTime);
                }
            }

            float t = SplineSettings.ToNormalized(container, m_SplineSettings.Position, m_SplineSettings.Units);
            container.Evaluate(t, out float3 worldPosF, out float3 tangentF, out float3 upF);
            Vector3 worldPos = (Vector3)worldPosF;
            Vector3 tangent = (Vector3)tangentF;
            Vector3 up = (Vector3)upF;
            if (up.AlmostZero()) up = curState.ReferenceUp;

            Quaternion splineRot = tangent.AlmostZero()
                ? Quaternion.identity
                : Quaternion.LookRotation(tangent.normalized, up.normalized);

            if (container.TryGetComponent<CinemachineSplineRoll>(out var splineRoll)
                && splineRoll.enabled && splineRoll.Roll != null && splineRoll.Roll.Count > 0)
            {
                float rollDeg = splineRoll.Roll.Evaluate(container.Spline, t, PathIndexUnit.Normalized, splineRoll.GetInterpolator()).Value;
                if (Mathf.Abs(rollDeg) > Epsilon)
                    splineRot = splineRot * Quaternion.AngleAxis(rollDeg, Vector3.forward);
            }

            Vector3 desiredPos = worldPos + splineRot * SplineOffset;

            Quaternion desiredRot = curState.RawOrientation;
            bool driveRot = CameraRotation != RotationMode.Default;
            switch (CameraRotation)
            {
                case RotationMode.Spline:
                    desiredRot = splineRot;
                    break;
                case RotationMode.SplineNoRoll:
                    desiredRot = tangent.AlmostZero()
                        ? curState.RawOrientation
                        : Quaternion.LookRotation(tangent.normalized, curState.ReferenceUp);
                    break;
                case RotationMode.FollowTarget:
                    if (FollowTarget != null) desiredRot = FollowTargetRotation;
                    break;
                case RotationMode.FollowTargetNoRoll:
                    if (FollowTarget != null)
                    {
                        Vector3 fwd = FollowTargetRotation * Vector3.forward;
                        if (!fwd.AlmostZero())
                            desiredRot = Quaternion.LookRotation(fwd, curState.ReferenceUp);
                    }
                    break;
            }

            bool snap = !m_Initialized || !Damping.Enabled || deltaTime < 0f || !VirtualCamera.PreviousStateIsValid;
            if (snap)
            {
                m_PreviousPosition = desiredPos;
                m_PreviousOrientation = desiredRot;
                m_Initialized = true;
            }
            else
            {
                Vector3 localDelta = Quaternion.Inverse(splineRot) * (desiredPos - m_PreviousPosition);
                Vector3 dampedLocal = Damper.Damp(localDelta, Damping.Position, deltaTime);
                m_PreviousPosition += splineRot * dampedLocal;

                if (driveRot)
                {
                    float aT = Damper.Damp(1f, Damping.Angular, deltaTime);
                    m_PreviousOrientation = Quaternion.Slerp(m_PreviousOrientation, desiredRot, aT);
                }
            }

            curState.RawPosition = m_PreviousPosition;
            if (driveRot)
                curState.RawOrientation = m_PreviousOrientation;
        }
    }
}
