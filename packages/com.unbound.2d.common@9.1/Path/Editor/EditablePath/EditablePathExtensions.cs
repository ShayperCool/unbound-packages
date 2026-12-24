using System;
using UnityEngine;

namespace UnityEditor.U2D.Common.Path
{
    internal static class EditablePathExtensions
    {
        public static Polygon ToPolygon(this IEditablePath path)
        {
            if (path == null || path.pointCount == 0)
                return Polygon.empty;

            int count = path.pointCount;
            var points = new Vector3[count];
            for (int i = 0; i < count; i++)
                points[i] = path.GetPoint(i).position;

            return new Polygon
            {
                isOpenEnded = path.isOpenEnded,
                points = points,
            };
        }

        public static Spline ToSpline(this IEditablePath path)
        {
            if (path == null || path.pointCount == 0)
                return Spline.empty;

            int count = path.pointCount;
            if (count == 1)
            {
                return new Spline
                {
                    isOpenEnded = path.isOpenEnded,
                    points = new[] { path.GetPoint(0).position },
                };
            }

            bool open = path.isOpenEnded;
            int total = open ? (3 * count - 2) : (3 * count);
            var points = new Vector3[total];
            int segments = open ? (count - 1) : count;

            int k = 0;
            for (int i = 0; i < segments; i++)
            {
                int nextIdx = (i + 1) % count;
                ControlPoint curr = path.GetPoint(i);
                points[k++] = curr.position;
                points[k++] = path.CalculateRightTangent(i);
                points[k++] = path.CalculateLeftTangent(nextIdx);
            }

            if (open)
                points[k] = path.GetPoint(count - 1).position;

            return new Spline
            {
                isOpenEnded = open,
                points = points,
            };
        }

        public static ControlPoint GetPrevPoint(this IEditablePath path, int index)
        {
            if (path == null || path.pointCount <= 0)
                return default;
            int prev = EditablePathUtility.Mod(index - 1, path.pointCount);
            return path.GetPoint(prev);
        }

        public static ControlPoint GetNextPoint(this IEditablePath path, int index)
        {
            if (path == null || path.pointCount <= 0)
                return default;
            int next = EditablePathUtility.Mod(index + 1, path.pointCount);
            return path.GetPoint(next);
        }

        public static Vector3 CalculateLocalLeftTangent(this IEditablePath path, int index)
        {
            ControlPoint point = path.GetPoint(index);
            if (path.isOpenEnded && index == 0)
                return Vector3.zero;
            if (point.localLeftTangent != Vector3.zero)
                return point.localLeftTangent;
            ControlPoint prev = path.GetPrevPoint(index);
            return (prev.position - point.position) / 3f;
        }

        public static Vector3 CalculateLeftTangent(this IEditablePath path, int index)
        {
            return path.GetPoint(index).position + path.CalculateLocalLeftTangent(index);
        }

        public static Vector3 CalculateLocalRightTangent(this IEditablePath path, int index)
        {
            ControlPoint point = path.GetPoint(index);
            if (path.isOpenEnded && index == path.pointCount - 1)
                return Vector3.zero;
            if (point.localRightTangent != Vector3.zero)
                return point.localRightTangent;
            ControlPoint next = path.GetNextPoint(index);
            return (next.position - point.position) / 3f;
        }

        public static Vector3 CalculateRightTangent(this IEditablePath path, int index)
        {
            return path.GetPoint(index).position + path.CalculateLocalRightTangent(index);
        }

        public static void SetTangentMode(this IEditablePath path, int index, TangentMode tangentMode)
        {
            ControlPoint cp = path.GetPoint(index);
            if (cp.tangentMode == tangentMode)
                return;

            cp.StoreTangents();
            cp.tangentMode = tangentMode;

            if (tangentMode == TangentMode.Linear)
            {
                cp.localLeftTangent = Vector3.zero;
                cp.localRightTangent = Vector3.zero;
            }
            else
            {
                cp.RestoreTangents();
                if (cp.localLeftTangent == Vector3.zero && cp.localRightTangent == Vector3.zero)
                {
                    Vector3 autoLeft = path.CalculateLocalLeftTangent(index);
                    Vector3 autoRight = path.CalculateLocalRightTangent(index);

                    if (tangentMode == TangentMode.Continuous)
                    {
                        Vector3 dir = autoRight - autoLeft;
                        if (dir.sqrMagnitude < 1e-8f)
                            dir = path.right;
                        dir = dir.normalized;
                        float leftLen = autoLeft.magnitude > 1e-5f ? autoLeft.magnitude : 1f;
                        float rightLen = autoRight.magnitude > 1e-5f ? autoRight.magnitude : 1f;
                        cp.localLeftTangent = -dir * leftLen;
                        cp.localRightTangent = dir * rightLen;
                    }
                    else
                    {
                        cp.localLeftTangent = autoLeft;
                        cp.localRightTangent = autoRight;
                    }
                }
                else if (tangentMode == TangentMode.Continuous)
                {
                    EnforceContinuous(ref cp);
                }
            }

            path.SetPoint(index, cp);
        }

        public static void UpdateTangentMode(this IEditablePath path, int index)
        {
            ControlPoint cp = path.GetPoint(index);
            if (cp.tangentMode == TangentMode.Linear)
            {
                cp.localLeftTangent = Vector3.zero;
                cp.localRightTangent = Vector3.zero;
            }
            else if (cp.tangentMode == TangentMode.Continuous)
            {
                EnforceContinuous(ref cp);
            }
            path.SetPoint(index, cp);
        }

        public static void UpdateTangentsFromMode(this IEditablePath path)
        {
            if (path == null)
                return;

            for (int i = 0; i < path.pointCount; i++)
                path.UpdateTangentMode(i);
        }

        public static void MirrorTangent(this IEditablePath path, int index)
        {
            ControlPoint cp = path.GetPoint(index);
            if (cp.mirrorLeft)
                cp.localLeftTangent = -cp.localRightTangent;
            else
                cp.localRightTangent = -cp.localLeftTangent;
            path.SetPoint(index, cp);
        }

        private static void EnforceContinuous(ref ControlPoint cp)
        {
            bool useRightAsSource = cp.mirrorLeft
                ? cp.localRightTangent.sqrMagnitude > 1e-8f
                : cp.localLeftTangent.sqrMagnitude <= 1e-8f && cp.localRightTangent.sqrMagnitude > 1e-8f;

            if (useRightAsSource)
            {
                float len = cp.localLeftTangent.magnitude > 1e-5f
                    ? cp.localLeftTangent.magnitude
                    : cp.localRightTangent.magnitude;
                cp.localLeftTangent = -cp.localRightTangent.normalized * len;
            }
            else if (cp.localLeftTangent.sqrMagnitude > 1e-8f)
            {
                float len = cp.localRightTangent.magnitude > 1e-5f
                    ? cp.localRightTangent.magnitude
                    : cp.localLeftTangent.magnitude;
                cp.localRightTangent = -cp.localLeftTangent.normalized * len;
            }
        }
    }
}
