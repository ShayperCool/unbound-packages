// MIT License - Copyright (c) 2026 Unbound Contributors
using System;
using Cinemachine.Utility;
using UnityEngine;

namespace Cinemachine
{
    [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
    [AddComponentMenu("Cinemachine/CinemachineSmoothPath")]
    [SaveDuringPlay]
    [DisallowMultipleComponent]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.cinemachine@2.10/manual/CinemachineDolly.html")]
    public class CinemachineSmoothPath : CinemachinePathBase
    {
        [Serializable]
        [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
        public struct Waypoint
        {
            [Tooltip("Position in path-local space")]
            public Vector3 position;

            [Tooltip("Defines the roll of the path at this waypoint. The other orientation axes are inferred from the tangent and world up.")]
            public float roll;

            internal Vector4 AsVector4 => new Vector4(position.x, position.y, position.z, roll);

            internal static Waypoint FromVector4(Vector4 v)
            {
                return new Waypoint { position = new Vector3(v.x, v.y, v.z), roll = v.w };
            }
        }

        [Tooltip("If checked, then the path ends are joined to form a continuous loop.")]
        public bool m_Looped;

        [Tooltip("The waypoints that define the path. They will be interpolated using a bezier curve.")]
        public Waypoint[] m_Waypoints = Array.Empty<Waypoint>();

        private Waypoint[] m_ControlPoints1;
        private Waypoint[] m_ControlPoints2;
        private bool m_IsLoopedCache;

        public override float MinPos => 0f;

        public override float MaxPos
        {
            get
            {
                int count = m_Waypoints != null ? m_Waypoints.Length - 1 : 0;
                if (count < 1)
                    return 0f;
                return m_Looped ? count + 1 : count;
            }
        }

        public override bool Looped => m_Looped;

        public override int DistanceCacheSampleStepsPerSegment => m_Resolution;

        private void Reset()
        {
            m_Looped = false;
            m_Waypoints = new Waypoint[2]
            {
                new Waypoint { position = new Vector3(0f, 0f, -5f) },
                new Waypoint { position = new Vector3(0f, 0f, 5f) }
            };
            m_Appearance = new Appearance();
            InvalidateDistanceCache();
        }

        private void OnValidate()
        {
            InvalidateDistanceCache();
        }

        public override void InvalidateDistanceCache()
        {
            base.InvalidateDistanceCache();
            m_ControlPoints1 = null;
            m_ControlPoints2 = null;
        }

        private void UpdateControlPoints()
        {
            int numPoints = m_Waypoints != null ? m_Waypoints.Length : 0;
            if (numPoints > 1 && (Looped != m_IsLoopedCache || m_ControlPoints1 == null || m_ControlPoints1.Length != numPoints || m_ControlPoints2 == null || m_ControlPoints2.Length != numPoints))
            {
                Vector4[] p1 = new Vector4[numPoints];
                Vector4[] p2 = new Vector4[numPoints];
                Vector4[] K = new Vector4[numPoints];
                for (int i = 0; i < numPoints; ++i)
                    K[i] = m_Waypoints[i].AsVector4;

                if (Looped)
                    SplineHelpers.ComputeSmoothControlPointsLooped(ref K, ref p1, ref p2);
                else
                    SplineHelpers.ComputeSmoothControlPoints(ref K, ref p1, ref p2);

                m_ControlPoints1 = new Waypoint[numPoints];
                m_ControlPoints2 = new Waypoint[numPoints];
                for (int i = 0; i < numPoints; ++i)
                {
                    m_ControlPoints1[i] = Waypoint.FromVector4(p1[i]);
                    m_ControlPoints2[i] = Waypoint.FromVector4(p2[i]);
                }
                m_IsLoopedCache = Looped;
            }
        }

        private float GetBoundingIndices(float pos, out int indexA, out int indexB)
        {
            pos = StandardizePos(pos);
            int numWaypoints = m_Waypoints != null ? m_Waypoints.Length : 0;
            if (numWaypoints < 2)
            {
                indexA = indexB = 0;
                return 0f;
            }
            indexA = Mathf.FloorToInt(pos);
            if (indexA >= numWaypoints)
            {
                pos -= MaxPos;
                indexA = 0;
            }
            indexB = indexA + 1;
            if (indexB == numWaypoints)
            {
                if (Looped)
                {
                    indexB = 0;
                }
                else
                {
                    --indexB;
                    --indexA;
                }
            }
            return pos;
        }

        public override Vector3 EvaluateLocalPosition(float pos)
        {
            if (m_Waypoints == null || m_Waypoints.Length == 0)
                return Vector3.zero;
            UpdateControlPoints();
            pos = GetBoundingIndices(pos, out int indexA, out int indexB);
            if (indexA == indexB)
                return m_Waypoints[indexA].position;
            return SplineHelpers.Bezier3(
                pos - indexA,
                m_Waypoints[indexA].position, m_ControlPoints1[indexA].position,
                m_ControlPoints2[indexA].position, m_Waypoints[indexB].position);
        }

        public override Vector3 EvaluateLocalTangent(float pos)
        {
            if (m_Waypoints == null || m_Waypoints.Length == 0)
                return Vector3.forward;
            UpdateControlPoints();
            pos = GetBoundingIndices(pos, out int indexA, out int indexB);
            if (indexA == indexB)
                return Vector3.forward;
            return SplineHelpers.BezierTangent3(
                pos - indexA,
                m_Waypoints[indexA].position, m_ControlPoints1[indexA].position,
                m_ControlPoints2[indexA].position, m_Waypoints[indexB].position);
        }

        public override Quaternion EvaluateLocalOrientation(float pos)
        {
            if (m_Waypoints == null || m_Waypoints.Length == 0)
                return Quaternion.identity;
            UpdateControlPoints();
            pos = GetBoundingIndices(pos, out int indexA, out int indexB);
            float roll;
            if (indexA == indexB)
                roll = m_Waypoints[indexA].roll;
            else
                roll = SplineHelpers.Bezier1(
                    pos - indexA,
                    m_Waypoints[indexA].roll, m_ControlPoints1[indexA].roll,
                    m_ControlPoints2[indexA].roll, m_Waypoints[indexB].roll);

            Vector3 fwd = EvaluateLocalTangent(pos);
            if (fwd.AlmostZero())
                return Quaternion.identity;
            return Quaternion.LookRotation(fwd, Vector3.up) * Quaternion.AngleAxis(roll, Vector3.forward);
        }
    }
}
