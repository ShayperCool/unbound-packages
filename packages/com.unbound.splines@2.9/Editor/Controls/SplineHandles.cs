using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

namespace UnityEditor.Splines
{
    public static class SplineHandles
    {
        private static readonly Color s_LineColor = new Color(0.2f, 0.75f, 1f, 1f);
        private static readonly Color s_LineBehindColor = new Color(0.2f, 0.75f, 1f, 0.25f);
        private static readonly Color s_TangentColor = new Color(0.8f, 0.8f, 0.8f, 0.9f);
        private static float s_PickingDistance = 10f;

        public static Color lineColor => s_LineColor;
        public static Color lineBehindColor => s_LineBehindColor;
        public static Color tangentColor => s_TangentColor;
        public static float pickingDistance => s_PickingDistance;

        public class SplineHandleScope : IDisposable
        {
            private readonly Color m_PrevColor;
            private readonly Matrix4x4 m_PrevMatrix;

            public SplineHandleScope()
            {
                m_PrevColor = Handles.color;
                m_PrevMatrix = Handles.matrix;
            }

            public void Dispose()
            {
                Handles.color = m_PrevColor;
                Handles.matrix = m_PrevMatrix;
            }
        }

        public static void DoCurve(BezierCurve curve)
        {
            DoCurve(GUIUtility.GetControlID(FocusType.Passive), curve);
        }

        public static void DoCurve(int controlID, BezierCurve curve)
        {
            Handles.DrawBezier(curve.P0, curve.P3, curve.P1, curve.P2, lineColor, null, 2f);
        }

        public static void DoSpline<T>(T spline) where T : ISpline
        {
            DoSpline(GUIUtility.GetControlID(FocusType.Passive), spline);
        }

        public static void DoSpline<T>(int controlID, T spline) where T : ISpline
        {
            if (spline == null || spline.Count < 2)
                return;
            int curveCount = spline.GetCurveCount();
            for (int i = 0; i < curveCount; i++)
                DoCurve(controlID, spline.GetCurve(i));
        }

        public static void DoHandles(IReadOnlyList<SplineInfo> splines)
        {
            if (splines == null)
                return;
            for (int i = 0; i < splines.Count; i++)
            {
                DoSegmentsHandles(splines[i]);
                DoKnotsAndTangentsHandles(splines[i]);
            }
        }

        public static void DoSegmentsHandles(SplineInfo splineInfo)
        {
            if (splineInfo.Spline == null)
                return;
            using (new Handles.DrawingScope(splineInfo.LocalToWorld))
                DoSpline(splineInfo.Spline);
        }

        public static void DoKnotsAndTangentsHandles(IReadOnlyList<SplineInfo> splines)
        {
            if (splines == null)
                return;
            for (int i = 0; i < splines.Count; i++)
                DoKnotsAndTangentsHandles(splines[i]);
        }

        public static void DoKnotsAndTangentsHandles(SplineInfo spline)
        {
            if (spline.Spline == null)
                return;
            for (int i = 0; i < spline.Spline.Count; i++)
                DoKnotWithTangentsHandles(new SelectableKnot(spline, i));
        }

        public static void DoKnotHandles(SelectableKnot knot)
        {
            if (!knot.IsValid())
                return;
            DrawKnot(knot, SplineSelection.Contains(knot), false);
        }

        public static void DoTangentsHandles(SelectableKnot knot)
        {
            if (!knot.IsValid())
                return;
            DrawTangent(knot.TangentIn, SplineSelection.Contains(knot.TangentIn), false);
            DrawTangent(knot.TangentOut, SplineSelection.Contains(knot.TangentOut), false);
        }

        public static void DoKnotWithTangentsHandles(SelectableKnot knot)
        {
            DoKnotHandles(knot);
            DoTangentsHandles(knot);
        }

        public static void DrawKnot(SelectableKnot knot, bool selected = false, bool hovered = false)
        {
            DrawKnot(GUIUtility.GetControlID(FocusType.Passive), knot, selected, hovered);
        }

        public static void DrawKnot(int controlID, SelectableKnot knot, bool selected = false, bool hovered = false)
        {
            if (!knot.IsValid())
                return;
            Vector3 pos = knot.Position;
            float size = HandleUtility.GetHandleSize(pos) * 0.08f;
            using (new Handles.DrawingScope(selected ? Color.yellow : (hovered ? Color.cyan : lineColor)))
                Handles.DotHandleCap(controlID, pos, Quaternion.identity, size, Event.current != null ? Event.current.type : EventType.Repaint);
        }

        public static void DrawTangent(SelectableTangent tangent, bool selected = false, bool hovered = false)
        {
            DrawTangent(GUIUtility.GetControlID(FocusType.Passive), tangent, selected, hovered);
        }

        public static void DrawTangent(int controlID, SelectableTangent tangent, bool selected = false, bool hovered = false)
        {
            if (!tangent.IsValid())
                return;
            Vector3 ownerPos = tangent.Owner.Position;
            Vector3 pos = tangent.Position;
            float size = HandleUtility.GetHandleSize(pos) * 0.06f;
            using (new Handles.DrawingScope(selected ? Color.yellow : (hovered ? Color.cyan : tangentColor)))
            {
                Handles.DrawLine(ownerPos, pos);
                Handles.DotHandleCap(controlID, pos, Quaternion.identity, size, Event.current != null ? Event.current.type : EventType.Repaint);
            }
        }
    }
}
