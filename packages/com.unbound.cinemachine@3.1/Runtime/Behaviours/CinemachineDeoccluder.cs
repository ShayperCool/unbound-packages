#if CINEMACHINE_PHYSICS
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Unity.Cinemachine
{
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public partial class CinemachineDeoccluder : CinemachineExtension, IShotQualityEvaluator
    {
        public LayerMask CollideAgainst = 1;
        public string IgnoreTag = string.Empty;
        public LayerMask TransparentLayers = 0;
        [Delayed]
        public float MinimumDistanceFromTarget = 0.2f;
        public ObstacleAvoidance AvoidObstacles = new ObstacleAvoidance
        {
            Enabled = true,
            DistanceLimit = 0f,
            MinimumOcclusionTime = 0f,
            CameraRadius = 0.1f,
            Strategy = ObstacleAvoidance.ResolutionStrategy.PullCameraForward,
            MaximumEffort = 4,
            SmoothingTime = 0f,
            Damping = 0f,
            DampingWhenOccluded = 0f,
        };
        public QualityEvaluation ShotQualityEvaluation = new QualityEvaluation
        {
            Enabled = false,
            NearLimit = 5f,
            FarLimit = 30f,
            OptimalDistance = 10f,
            MaxQualityBoost = 0.2f,
        };

        [Serializable]
        public partial struct ObstacleAvoidance
        {
            public bool Enabled;
            public float DistanceLimit;
            public float MinimumOcclusionTime;
            public float CameraRadius;
            public ResolutionStrategy Strategy;
            public int MaximumEffort;
            public float SmoothingTime;
            public float Damping;
            public float DampingWhenOccluded;
            public FollowTargetSettings UseFollowTarget;

            [Serializable]
            public partial struct FollowTargetSettings
            {
                public bool Enabled;
                public float YOffset;
            }

            public enum ResolutionStrategy
            {
                PullCameraForward = 0,
                PreserveCameraHeight = 1,
                PreserveCameraDistance = 2,
            }
        }

        [Serializable]
        public partial struct QualityEvaluation
        {
            public bool Enabled;
            [Delayed]
            public float NearLimit;
            public float FarLimit;
            public float OptimalDistance;
            public float MaxQualityBoost;
        }

        private class VcamExtraState : VcamExtraStateBase
        {
            public Vector3 PreviousDisplacement;
            public float OcclusionStartTime;
            public bool TargetObscured;
        }

        public CinemachineDeoccluder() { }

        public bool IsTargetObscured(CinemachineVirtualCameraBase vcam) => GetExtraState<VcamExtraState>(vcam).TargetObscured;
        public bool CameraWasDisplaced(CinemachineVirtualCameraBase vcam) => GetCameraDisplacementDistance(vcam) > 0f;
        public float GetCameraDisplacementDistance(CinemachineVirtualCameraBase vcam) => GetExtraState<VcamExtraState>(vcam).PreviousDisplacement.magnitude;

        public override float GetMaxDampTime()
        {
            return AvoidObstacles.Enabled ? Mathf.Max(AvoidObstacles.Damping, AvoidObstacles.DampingWhenOccluded) : 0f;
        }

        public void DebugCollisionPaths(List<List<Vector3>> paths, List<List<Collider>> obstacles)
        {
            paths?.Clear();
            obstacles?.Clear();
        }

        protected override void OnEnable() => base.OnEnable();
        protected override void OnDestroy() => base.OnDestroy();

        public override void OnTargetObjectWarped(CinemachineVirtualCameraBase vcam, Transform target, Vector3 positionDelta)
        {
            GetExtraState<VcamExtraState>(vcam).PreviousDisplacement = Vector3.zero;
        }

        public override void ForceCameraPosition(CinemachineVirtualCameraBase vcam, Vector3 pos, Quaternion rot)
        {
            GetExtraState<VcamExtraState>(vcam).PreviousDisplacement = Vector3.zero;
        }

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Body)
                return;

            var extra = GetExtraState<VcamExtraState>(vcam);
            Vector3 targetPos;
            if (AvoidObstacles.UseFollowTarget.Enabled && vcam.Follow != null)
                targetPos = vcam.Follow.position + state.ReferenceUp * AvoidObstacles.UseFollowTarget.YOffset;
            else if (state.HasLookAt())
                targetPos = state.ReferenceLookAt;
            else
                return;

            Vector3 camPos = state.GetCorrectedPosition();
            Vector3 toCam = camPos - targetPos;
            float dist = toCam.magnitude;
            if (dist < Epsilon)
                return;

            int mask = CollideAgainst & ~TransparentLayers;
            Vector3 displacement = Vector3.zero;
            bool obscured = false;

            if (AvoidObstacles.Enabled && mask != 0)
            {
                float maxDist = AvoidObstacles.DistanceLimit > Epsilon ? Mathf.Min(dist, AvoidObstacles.DistanceLimit) : dist;
                Ray ray = new Ray(targetPos, toCam / dist);
                if (RuntimeUtility.SphereCastIgnoreTag(ray, Mathf.Max(0.01f, AvoidObstacles.CameraRadius), out RaycastHit hit, maxDist, mask, IgnoreTag))
                {
                    obscured = true;
                    float pullDist = Mathf.Max(MinimumDistanceFromTarget, hit.distance);
                    Vector3 newPos = targetPos + (toCam / dist) * pullDist;
                    displacement = newPos - camPos;
                }
            }

            extra.TargetObscured = obscured;
            float damp = obscured ? AvoidObstacles.DampingWhenOccluded : AvoidObstacles.Damping;
            if (damp > Epsilon && deltaTime >= 0f && vcam.PreviousStateIsValid)
            {
                Vector3 prevDisplacement = state.RotationDampingBypass * extra.PreviousDisplacement;
                extra.PreviousDisplacement = prevDisplacement + Damper.Damp(displacement - prevDisplacement, damp, deltaTime);
            }
            else
            {
                extra.PreviousDisplacement = displacement;
            }

            state.PositionCorrection += extra.PreviousDisplacement;

            if (ShotQualityEvaluation.Enabled)
            {
                float finalDist = (state.GetCorrectedPosition() - targetPos).magnitude;
                float q = obscured ? 0.2f : 1f;
                if (finalDist < ShotQualityEvaluation.NearLimit || finalDist > ShotQualityEvaluation.FarLimit)
                    q *= 0.5f;
                state.ShotQuality *= q;
            }
        }
    }
}
#endif
