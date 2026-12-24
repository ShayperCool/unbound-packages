// MIT License - Copyright (c) 2026 Unbound Contributors
using System;
using Cinemachine.Utility;
using UnityEngine;

namespace Cinemachine
{
    [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
    [AddComponentMenu("Cinemachine/CinemachinePath")]
    [SaveDuringPlay]
    [DisallowMultipleComponent]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.cinemachine@2.10/manual/CinemachineDolly.html")]
    public class CinemachinePath : CinemachinePathBase
    {
        [Serializable]
        [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
        public struct Waypoint
        {
            [Tooltip("Position in path-local space")]
            public Vector3 position;

            [Tooltip("Offset from the position, which defines the tangent of the curve at the waypoint. The length of the tangent encodes the strength of the bezier handle. The same handle is used symmetrically on both sides of the segment, to ensure smoothness.")]
            public Vector3 tangent;

            [Tooltip("Defines the roll of the path at this waypoint. The other orientation axes are inferred from the tangent and world up.")]
            public float roll;
        }

        [Tooltip("If checked, then the path ends are joined to form a continuous loop.")]
        public bool m_Looped;

        [Tooltip("The waypoints that define the path. They will be interpolated using a bezier curve.")]
        public Waypoint[] m_Waypoints = Array.Empty<Waypoint>();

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
                new Waypoint { position = new Vector3(0f, 0f, -5f), tangent = new Vector3(1f, 0f, 0f) },
                new Waypoint { position = new Vector3(0f, 0f, 5f), tangent = new Vector3(1f, 0f, 0f) }
            };
            m_Appearance = new Appearance();
            InvalidateDistanceCache();
        }

        private void OnValidate()
        {
            InvalidateDistanceCache();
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
            pos = GetBoundingIndices(pos, out int indexA, out int indexB);
            if (indexA == indexB)
                return m_Waypoints[indexA].position;
            Waypoint wpA = m_Waypoints[indexA];
            Waypoint wpB = m_Waypoints[indexB];
            return SplineHelpers.Bezier3(
                pos - indexA,
                wpA.position, wpA.position + wpA.tangent,
                wpB.position - wpB.tangent, wpB.position);
        }

        public override Vector3 EvaluateLocalTangent(float pos)
        {
            if (m_Waypoints == null || m_Waypoints.Length == 0)
                return Vector3.forward;
            pos = GetBoundingIndices(pos, out int indexA, out int indexB);
            if (indexA == indexB)
                return m_Waypoints[indexA].tangent;
            Waypoint wpA = m_Waypoints[indexA];
            Waypoint wpB = m_Waypoints[indexB];
            return SplineHelpers.BezierTangent3(
                pos - indexA,
                wpA.position, wpA.position + wpA.tangent,
                wpB.position - wpB.tangent, wpB.position);
        }

        public override Quaternion EvaluateLocalOrientation(float pos)
        {
            if (m_Waypoints == null || m_Waypoints.Length == 0)
                return Quaternion.identity;
            pos = GetBoundingIndices(pos, out int indexA, out int indexB);
            float roll = indexA == indexB
                ? m_Waypoints[indexA].roll
                : Mathf.Lerp(m_Waypoints[indexA].roll, m_Waypoints[indexB].roll, pos - indexA);

            Vector3 fwd = EvaluateLocalTangent(pos);
            if (fwd.AlmostZero())
                return Quaternion.identity;
            Quaternion q = Quaternion.LookRotation(fwd, Vector3.up);
            return q * Quaternion.AngleAxis(roll, Vector3.forward);
        }
    }
}
