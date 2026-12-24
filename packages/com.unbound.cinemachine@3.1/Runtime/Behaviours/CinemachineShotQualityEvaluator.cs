using System;
using UnityEngine;

namespace Unity.Cinemachine
{
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public partial class CinemachineShotQualityEvaluator : CinemachineExtension, IShotQualityEvaluator
    {
        public LayerMask OcclusionLayers = 1;
        public string IgnoreTag = string.Empty;
        public float MinimumDistanceFromTarget = 0.2f;
        public float CameraRadius = 0.1f;
        public DistanceEvaluationSettings DistanceEvaluation = new DistanceEvaluationSettings
        {
            Enabled = false,
            NearLimit = 5f,
            FarLimit = 30f,
            OptimalDistance = 10f,
            MaxQualityBoost = 0.2f,
        };

        [Serializable]
        public partial struct DistanceEvaluationSettings
        {
            public bool Enabled;
            [Delayed]
            public float NearLimit;
            public float FarLimit;
            public float OptimalDistance;
            public float MaxQualityBoost;
        }

        public CinemachineShotQualityEvaluator() { }

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Body || !state.HasLookAt())
                return;

            Vector3 targetPos = state.ReferenceLookAt;
            Vector3 camPos = state.GetCorrectedPosition();
            Vector3 toCam = camPos - targetPos;
            float dist = toCam.magnitude;

            bool occluded = false;
#if CINEMACHINE_PHYSICS
            if (OcclusionLayers != 0 && dist > MinimumDistanceFromTarget + Epsilon)
            {
                Ray ray = new Ray(targetPos, toCam / dist);
                occluded = RuntimeUtility.SphereCastIgnoreTag(
                    ray, Mathf.Max(0.01f, CameraRadius), out _, dist - MinimumDistanceFromTarget, OcclusionLayers, IgnoreTag);
            }
#endif
            if (occluded)
                state.ShotQuality *= 0.2f;

            if (DistanceEvaluation.Enabled)
            {
                if (dist < DistanceEvaluation.NearLimit || dist > DistanceEvaluation.FarLimit)
                {
                    state.ShotQuality *= 0.5f;
                }
                else
                {
                    float span = Mathf.Max(0.01f, DistanceEvaluation.FarLimit - DistanceEvaluation.NearLimit);
                    float closeness = 1f - Mathf.Clamp01(Mathf.Abs(dist - DistanceEvaluation.OptimalDistance) / span);
                    state.ShotQuality += closeness * DistanceEvaluation.MaxQualityBoost;
                }
            }
        }
    }
}
