// MIT License - Copyright (c) 2026 Unbound Contributors
using System;
using Cinemachine.Utility;
using UnityEngine;

namespace Cinemachine
{
    public abstract class CinemachinePathBase : MonoBehaviour
    {
        [Serializable]
        [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
        public class Appearance
        {
            [Tooltip("The color of the path itself when it is active in the editor")]
            public Color pathColor = Color.green;

            [Tooltip("The color of the path itself when it is inactive in the editor")]
            public Color inactivePathColor = Color.gray;

            [Range(0f, 10f)]
            [Tooltip("The width of the railroad-tracks that are drawn to represent the path")]
            public float width = 0.2f;
        }

        public enum PositionUnits
        {
            PathUnits = 0,
            Distance = 1,
            Normalized = 2
        }

        [Tooltip("Path samples per waypoint. This is used for calculating path distances.")]
        [Range(1, 100)]
        public int m_Resolution = 20;

        [Tooltip("The settings that control how the path will appear in the editor scene view.")]
        public Appearance m_Appearance = new Appearance();

        private float[] m_DistanceToPos;
        private float[] m_PosToDistance;
        private int m_CachedSampleSteps;
        private float m_PathLength;
        private float m_cachedPosStepSize;
        private float m_cachedDistanceStepSize;

        public abstract float MinPos { get; }
        public abstract float MaxPos { get; }
        public abstract bool Looped { get; }
        public abstract int DistanceCacheSampleStepsPerSegment { get; }

        public virtual float StandardizePos(float pos)
        {
            if (Looped && MaxPos > 0f)
            {
                pos %= MaxPos;
                if (pos < 0f)
                    pos += MaxPos;
                return pos;
            }
            return Mathf.Clamp(pos, 0f, MaxPos);
        }

        public abstract Vector3 EvaluateLocalPosition(float pos);
        public abstract Vector3 EvaluateLocalTangent(float pos);
        public abstract Quaternion EvaluateLocalOrientation(float pos);

        public virtual Vector3 EvaluatePosition(float pos)
        {
            return transform.TransformPoint(EvaluateLocalPosition(pos));
        }

        public virtual Vector3 EvaluateTangent(float pos)
        {
            return transform.TransformDirection(EvaluateLocalTangent(pos));
        }

        public virtual Quaternion EvaluateOrientation(float pos)
        {
            return transform.rotation * EvaluateLocalOrientation(pos);
        }

        public virtual float FindClosestPoint(Vector3 p, int startSegment, int searchRadius, int stepsPerSegment)
        {
            float start = MinPos;
            float end = MaxPos;
            if (searchRadius >= 0)
            {
                if (Looped)
                {
                    int r = Mathf.Min(searchRadius, Mathf.FloorToInt((end - start) / 2f));
                    start = startSegment - r;
                    end = startSegment + r + 1;
                }
                else
                {
                    start = Mathf.Max(startSegment - searchRadius, MinPos);
                    end = Mathf.Min(startSegment + searchRadius + 1, MaxPos);
                }
            }

            stepsPerSegment = Mathf.RoundToInt(Mathf.Clamp(stepsPerSegment, 1f, 100f));
            float stepSize = 1f / stepsPerSegment;
            float bestPos = startSegment;
            float bestDistance = float.MaxValue;
            int iterations = (stepsPerSegment == 1) ? 1 : 3;

            for (int i = 0; i < iterations; ++i)
            {
                Vector3 v0 = EvaluatePosition(start);
                for (float f = start + stepSize; f <= end + UnityVectorExtensions.Epsilon; f += stepSize)
                {
                    Vector3 v = EvaluatePosition(f);
                    float t = p.ClosestPointOnSegment(v0, v);
                    float d = Vector3.SqrMagnitude(p - Vector3.Lerp(v0, v, t));
                    if (d < bestDistance)
                    {
                        bestDistance = d;
                        bestPos = f - (1f - t) * stepSize;
                    }
                    v0 = v;
                }
                start = bestPos - stepSize;
                end = bestPos + stepSize;
                stepSize /= stepsPerSegment;
            }
            return StandardizePos(bestPos);
        }

        public float MinUnit(PositionUnits units)
        {
            return 0f;
        }

        public float MaxUnit(PositionUnits units)
        {
            if (units == PositionUnits.Normalized)
                return 1f;
            if (units == PositionUnits.Distance)
                return PathLength;
            return MaxPos;
        }

        public virtual float StandardizeUnit(float pos, PositionUnits units)
        {
            if (units == PositionUnits.PathUnits)
                return StandardizePos(pos);
            if (units == PositionUnits.Distance)
                return StandardizePathDistance(pos);
            float len = PathLength;
            if (len < UnityVectorExtensions.Epsilon)
                return 0f;
            return StandardizePathDistance(pos * len) / len;
        }

        public Vector3 EvaluatePositionAtUnit(float pos, PositionUnits units)
        {
            return EvaluatePosition(ToNativePathUnits(pos, units));
        }

        public Vector3 EvaluateTangentAtUnit(float pos, PositionUnits units)
        {
            return EvaluateTangent(ToNativePathUnits(pos, units));
        }

        public Quaternion EvaluateOrientationAtUnit(float pos, PositionUnits units)
        {
            return EvaluateOrientation(ToNativePathUnits(pos, units));
        }

        public float PathLength
        {
            get
            {
                if (DistanceCacheSampleStepsPerSegment < 1)
                    return 0f;
                if (!DistanceCacheIsValid())
                    ResamplePath(DistanceCacheSampleStepsPerSegment);
                return m_PathLength;
            }
        }

        public float StandardizePathDistance(float distance)
        {
            float length = PathLength;
            if (length < UnityVectorExtensions.Epsilon)
                return 0f;
            if (Looped)
            {
                distance %= length;
                if (distance < 0f)
                    distance += length;
            }
            return Mathf.Clamp(distance, 0f, length);
        }

        public float ToNativePathUnits(float pos, PositionUnits units)
        {
            if (units == PositionUnits.PathUnits)
                return pos;
            if (DistanceCacheSampleStepsPerSegment < 1 || PathLength < UnityVectorExtensions.Epsilon)
                return MinPos;
            if (units == PositionUnits.Normalized)
                pos *= PathLength;
            pos = StandardizePathDistance(pos);
            float d = pos / m_cachedDistanceStepSize;
            int i = Mathf.FloorToInt(d);
            if (i >= m_DistanceToPos.Length - 1)
                return MaxPos;
            float t = d - i;
            return MinPos + Mathf.Lerp(m_DistanceToPos[i], m_DistanceToPos[i + 1], t);
        }

        public float FromPathNativeUnits(float pos, PositionUnits units)
        {
            if (units == PositionUnits.PathUnits)
                return pos;
            float length = PathLength;
            if (DistanceCacheSampleStepsPerSegment < 1 || length < UnityVectorExtensions.Epsilon)
                return 0f;
            pos = StandardizePos(pos);
            float d = pos / m_cachedPosStepSize;
            int i = Mathf.FloorToInt(d);
            if (i >= m_PosToDistance.Length - 1)
                pos = m_PathLength;
            else
            {
                float t = d - i;
                pos = Mathf.Lerp(m_PosToDistance[i], m_PosToDistance[i + 1], t);
            }
            if (units == PositionUnits.Normalized)
                pos /= length;
            return pos;
        }

        public virtual void InvalidateDistanceCache()
        {
            m_DistanceToPos = null;
            m_PosToDistance = null;
            m_CachedSampleSteps = 0;
            m_PathLength = 0f;
        }

        public bool DistanceCacheIsValid()
        {
            return MaxPos == MinPos
                || (m_DistanceToPos != null && m_PosToDistance != null
                    && m_CachedSampleSteps == DistanceCacheSampleStepsPerSegment
                    && m_CachedSampleSteps > 0);
        }

        private void ResamplePath(int stepsPerSegment)
        {
            InvalidateDistanceCache();
            float minPos = MinPos;
            float maxPos = MaxPos;
            float stepSize = 1f / Mathf.Max(1, stepsPerSegment);

            int numKeys = Mathf.RoundToInt((maxPos - minPos) / stepSize) + 1;
            m_PosToDistance = new float[numKeys];
            m_CachedSampleSteps = stepsPerSegment;
            m_cachedPosStepSize = stepSize;

            Vector3 p0 = EvaluateLocalPosition(0f);
            m_PosToDistance[0] = 0f;
            float pos = minPos;
            for (int i = 1; i < numKeys; ++i)
            {
                pos += stepSize;
                Vector3 p = EvaluateLocalPosition(pos);
                float d = Vector3.Distance(p0, p);
                m_PathLength += d;
                p0 = p;
                m_PosToDistance[i] = m_PathLength;
            }

            m_DistanceToPos = new float[numKeys];
            m_DistanceToPos[0] = 0f;
            if (numKeys > 1)
            {
                stepSize = m_PathLength / (numKeys - 1);
                m_cachedDistanceStepSize = stepSize;
                float distance = 0f;
                int posIndex = 1;
                for (int i = 1; i < numKeys; ++i)
                {
                    distance += stepSize;
                    float d = m_PosToDistance[posIndex];
                    while (d < distance && posIndex < numKeys - 1)
                        d = m_PosToDistance[++posIndex];
                    float d0 = m_PosToDistance[posIndex - 1];
                    float delta = d - d0;
                    float t = (delta > UnityVectorExtensions.Epsilon) ? (distance - d0) / delta : 0f;
                    m_DistanceToPos[i] = m_cachedPosStepSize * (t + posIndex - 1);
                }
            }
        }
    }
}
