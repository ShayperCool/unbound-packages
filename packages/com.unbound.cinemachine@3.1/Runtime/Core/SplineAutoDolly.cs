using System;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

namespace Unity.Cinemachine
{
    [Serializable]
    public partial struct SplineAutoDolly
    {
        public bool Enabled;
        [SerializeReference]
        public ISplineAutoDolly Method;

        public partial interface ISplineAutoDolly
        {
            bool RequiresTrackingTarget { get; }
            void Validate();
            void Reset();
            float GetSplinePosition(
                MonoBehaviour sender, Transform target, SplineContainer spline,
                float currentPosition, PathIndexUnit positionUnits, float deltaTime);
        }

        [Serializable]
        public partial class FixedSpeed : ISplineAutoDolly
        {
            public float Speed;

            public FixedSpeed() { }

            bool ISplineAutoDolly.RequiresTrackingTarget => false;
            void ISplineAutoDolly.Validate() { }
            void ISplineAutoDolly.Reset() { }

            float ISplineAutoDolly.GetSplinePosition(
                MonoBehaviour sender, Transform target, SplineContainer spline,
                float currentPosition, PathIndexUnit positionUnits, float deltaTime)
            {
                if (deltaTime <= 0f || spline == null || spline.Spline == null)
                    return currentPosition;
                float next = currentPosition + Speed * deltaTime;
                float t = SplineSettings.ToNormalized(spline, next, positionUnits);
                return SplineSettings.FromNormalized(spline, t, positionUnits);
            }
        }

        [Serializable]
        public partial class NearestPointToTarget : ISplineAutoDolly
        {
            public float PositionOffset;
            public int SearchResolution = 4;
            public int SearchIteration = 2;

            public NearestPointToTarget() { }

            bool ISplineAutoDolly.RequiresTrackingTarget => true;

            void ISplineAutoDolly.Validate()
            {
                SearchResolution = Mathf.Max(1, SearchResolution);
                SearchIteration = Mathf.Clamp(SearchIteration, 1, 8);
            }

            void ISplineAutoDolly.Reset() { }

            float ISplineAutoDolly.GetSplinePosition(
                MonoBehaviour sender, Transform target, SplineContainer spline,
                float currentPosition, PathIndexUnit positionUnits, float deltaTime)
            {
                if (target == null || spline == null || spline.Spline == null || spline.Spline.Count == 0)
                    return currentPosition;

                Vector3 localTarget = spline.transform.InverseTransformPoint(target.position);
                int samples = Mathf.Max(8, SearchResolution * 8);
                float bestT = 0f;
                float bestDistSq = float.MaxValue;

                for (int i = 0; i <= samples; i++)
                {
                    float t = (float)i / samples;
                    Vector3 p = (Vector3)(float3)spline.Spline.EvaluatePosition(t);
                    float d2 = (p - localTarget).sqrMagnitude;
                    if (d2 < bestDistSq)
                    {
                        bestDistSq = d2;
                        bestT = t;
                    }
                }

                // Refine locally
                float step = 1f / samples;
                int iters = Mathf.Clamp(SearchIteration, 1, 6);
                for (int it = 0; it < iters; it++)
                {
                    float tL = Mathf.Clamp01(bestT - step * 0.5f);
                    float tR = Mathf.Clamp01(bestT + step * 0.5f);
                    float dL = ((Vector3)(float3)spline.Spline.EvaluatePosition(tL) - localTarget).sqrMagnitude;
                    float dR = ((Vector3)(float3)spline.Spline.EvaluatePosition(tR) - localTarget).sqrMagnitude;
                    if (dL < bestDistSq) { bestDistSq = dL; bestT = tL; }
                    if (dR < bestDistSq) { bestDistSq = dR; bestT = tR; }
                    step *= 0.5f;
                }

                float pos = SplineSettings.FromNormalized(spline, bestT, positionUnits) + PositionOffset;
                float clampedT = SplineSettings.ToNormalized(spline, pos, positionUnits);
                return SplineSettings.FromNormalized(spline, clampedT, positionUnits);
            }
        }
    }
}
