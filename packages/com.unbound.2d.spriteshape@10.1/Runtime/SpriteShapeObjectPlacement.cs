using UnityEngine;

namespace UnityEngine.U2D
{
    public enum SpriteShapeObjectPlacementMode
    {
        Auto = 0,
        Manual = 1
    }

    [ExecuteInEditMode]
    [ExecuteAlways]
    public class SpriteShapeObjectPlacement : MonoBehaviour
    {
        private const float k_MinRatio = 0.0001f;
        private const float k_MaxRatio = 0.9999f;

        [SerializeField]
        private SpriteShapeController m_SpriteShapeController;

        [SerializeField]
        private bool m_SetNormal = true;

        [SerializeField]
        private SpriteShapeObjectPlacementMode m_Mode;

        [SerializeField]
        [Min(0)]
        private int m_StartPoint = 0;

        [SerializeField]
        [Min(0)]
        private int m_EndPoint = 1;

        [SerializeField]
        private float m_Ratio = 0.5f;

        private int m_ActiveHashCode;

        public bool setNormal
        {
            get => m_SetNormal;
            set => m_SetNormal = value;
        }

        public SpriteShapeObjectPlacementMode mode
        {
            get => m_Mode;
            set => m_Mode = value;
        }

        public float ratio
        {
            get => m_Ratio;
            set => m_Ratio = value;
        }

        public SpriteShapeController spriteShapeController
        {
            get => m_SpriteShapeController;
            set => m_SpriteShapeController = value;
        }

        public int startPoint
        {
            get => m_StartPoint;
            set => m_StartPoint = value;
        }

        public int endPoint
        {
            get => m_EndPoint;
            set => m_EndPoint = value;
        }

        private void Start()
        {
            Place();
        }

        private void Update()
        {
            Place();
        }

        private int ComputeStateHash()
        {
            unchecked
            {
                int hash = (int)2166136261u;
                var sc = m_SpriteShapeController;
                hash = (hash ^ sc.spline.GetHashCode()) * 16777619;
                hash = (hash ^ sc.spriteShapeHashCode) * 16777619;

                var scTransform = sc.transform;
                hash = (hash ^ scTransform.position.GetHashCode()) * 16777619;
                hash = (hash ^ scTransform.rotation.GetHashCode()) * 16777619;
                hash = (hash ^ scTransform.lossyScale.GetHashCode()) * 16777619;

                var myTransform = transform;
                hash = (hash ^ myTransform.position.GetHashCode()) * 16777619;
                hash = (hash ^ myTransform.rotation.GetHashCode()) * 16777619;

                hash = (hash ^ (m_SetNormal ? 1 : 0)) * 16777619;
                hash = (hash ^ (int)m_Mode) * 16777619;
                hash = (hash ^ m_StartPoint) * 16777619;
                hash = (hash ^ m_EndPoint) * 16777619;
                hash = (hash ^ m_Ratio.GetHashCode()) * 16777619;
                return hash == 0 ? 1 : hash;
            }
        }

        private static void GetSegmentBezier(
            Spline spline,
            int segIndex,
            int pointCount,
            out Vector3 p0,
            out Vector3 p1,
            out Vector3 p2,
            out Vector3 p3)
        {
            int i0 = segIndex % pointCount;
            int i1 = (segIndex + 1) % pointCount;
            p0 = spline.GetPosition(i0);
            p3 = spline.GetPosition(i1);
            p1 = p0 + spline.GetRightTangent(i0);
            p2 = p3 + spline.GetLeftTangent(i1);
        }

        private float GetNormalAngle(Spline spline, int segIndex, int pointCount, float t)
        {
            GetSegmentBezier(spline, segIndex, pointCount, out Vector3 p0, out Vector3 p1, out Vector3 p2, out Vector3 p3);
            float tc = Mathf.Clamp(t, 0.002f, 0.998f);
            Vector3 a = BezierUtility.BezierPoint(p1, p0, p3, p2, tc - 0.001f);
            Vector3 b = BezierUtility.BezierPoint(p1, p0, p3, p2, tc + 0.001f);
            Vector3 d = b - a;
            if (d.sqrMagnitude < 1e-10f)
                return 0f;
            return Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        }

        private void Place()
        {
            if (m_SpriteShapeController == null || m_SpriteShapeController.spline == null)
                return;

            Spline spline = m_SpriteShapeController.spline;
            int pointCount = spline.GetPointCount();
            if (pointCount < 2)
                return;

            int currentHash = ComputeStateHash();
            if (currentHash == m_ActiveHashCode)
                return;

            if (m_Mode == SpriteShapeObjectPlacementMode.Manual)
                PlaceManual(spline, pointCount);
            else
                PlaceAuto(spline, pointCount);

            m_ActiveHashCode = ComputeStateHash();
        }

        private void PlaceManual(Spline spline, int pointCount)
        {
            int maxIndex = spline.isOpenEnded ? pointCount - 1 : pointCount;
            int sp = Mathf.Clamp(m_StartPoint, 0, maxIndex);
            int ep = Mathf.Clamp(m_EndPoint, 0, maxIndex);

            if (sp >= ep)
            {
                ep = maxIndex;
                Debug.LogWarning("Invalid End point and it has been clamped", this);
                if (sp >= ep)
                    sp = Mathf.Max(0, ep - 1);
            }

            m_StartPoint = sp;
            m_EndPoint = ep;

            float r = Mathf.Clamp(m_Ratio, k_MinRatio, k_MaxRatio);
            int chosenSeg = sp;
            float chosenT = r;
            Vector3 localPos;

            if (ep - sp == 1)
            {
                GetSegmentBezier(spline, sp, pointCount, out Vector3 p0, out Vector3 p1, out Vector3 p2, out Vector3 p3);
                localPos = BezierUtility.BezierPoint(p1, p0, p3, p2, r);
            }
            else
            {
                // Arc-length proportional evaluation across [sp, ep) with zero allocations
                float totalLen = 0f;
                for (int s = sp; s < ep; s++)
                {
                    GetSegmentBezier(spline, s, pointCount, out Vector3 p0, out Vector3 p1, out Vector3 p2, out Vector3 p3);
                    totalLen += BezierUtility.EstimateCurveLength(p0, p1, p2, p3, 16);
                }

                float targetDist = r * totalLen;
                float accum = 0f;
                chosenSeg = ep - 1;
                chosenT = 1f;

                for (int s = sp; s < ep; s++)
                {
                    GetSegmentBezier(spline, s, pointCount, out Vector3 p0, out Vector3 p1, out Vector3 p2, out Vector3 p3);
                    float segLen = BezierUtility.EstimateCurveLength(p0, p1, p2, p3, 16);
                    if (accum + segLen >= targetDist || s == ep - 1)
                    {
                        chosenSeg = s;
                        chosenT = segLen > 1e-5f ? Mathf.Clamp01((targetDist - accum) / segLen) : 0.5f;
                        break;
                    }
                    accum += segLen;
                }

                GetSegmentBezier(spline, chosenSeg, pointCount, out Vector3 cp0, out Vector3 cp1, out Vector3 cp2, out Vector3 cp3);
                localPos = BezierUtility.BezierPoint(cp1, cp0, cp3, cp2, chosenT);
            }

            Vector3 worldPos = m_SpriteShapeController.transform.TransformPoint(localPos);
            transform.position = worldPos;

            if (m_SetNormal)
            {
                float angle = GetNormalAngle(spline, chosenSeg, pointCount, chosenT);
                transform.rotation = m_SpriteShapeController.transform.rotation * Quaternion.Euler(0f, 0f, angle);
            }
        }

        private void PlaceAuto(Spline spline, int pointCount)
        {
            int segCount = spline.isOpenEnded ? pointCount - 1 : pointCount;
            Vector3 worldSelf = transform.position;
            Transform ctrlTransform = m_SpriteShapeController.transform;

            int bestSeg = 0;
            float bestT = 0.5f;
            Vector3 bestWorldPos = worldSelf;
            float bestDistSq = float.MaxValue;
            bool foundXMatch = false;

            for (int s = 0; s < segCount; s++)
            {
                GetSegmentBezier(spline, s, pointCount, out Vector3 lp0, out Vector3 lp1, out Vector3 lp2, out Vector3 lp3);
                Vector3 wp0 = ctrlTransform.TransformPoint(lp0);
                Vector3 wp1 = ctrlTransform.TransformPoint(lp1);
                Vector3 wp2 = ctrlTransform.TransformPoint(lp2);
                Vector3 wp3 = ctrlTransform.TransformPoint(lp3);

                Vector3 candidate = BezierUtility.ClosestPointOnCurveByX(worldSelf.x, wp0, wp3, wp1, wp2, out float t, out float dx);
                float dSq = (candidate - worldSelf).sqrMagnitude;

                if (dx < 0.05f)
                {
                    if (!foundXMatch || dSq < bestDistSq)
                    {
                        foundXMatch = true;
                        bestDistSq = dSq;
                        bestSeg = s;
                        bestT = t;
                        bestWorldPos = candidate;
                    }
                }
                else if (!foundXMatch)
                {
                    Vector3 closest = BezierUtility.ClosestPointOnCurve(worldSelf, wp0, wp3, wp1, wp2, out float ct);
                    float cDistSq = (closest - worldSelf).sqrMagnitude;
                    if (cDistSq < bestDistSq)
                    {
                        bestDistSq = cDistSq;
                        bestSeg = s;
                        bestT = ct;
                        bestWorldPos = closest;
                    }
                }
            }

            m_StartPoint = bestSeg;
            m_EndPoint = bestSeg + 1;
            m_Ratio = bestT;

            transform.position = new Vector3(worldSelf.x, bestWorldPos.y, worldSelf.z);

            if (m_SetNormal)
            {
                float angle = GetNormalAngle(spline, bestSeg, pointCount, bestT);
                transform.rotation = ctrlTransform.rotation * Quaternion.Euler(0f, 0f, angle);
            }
        }
    }
}
