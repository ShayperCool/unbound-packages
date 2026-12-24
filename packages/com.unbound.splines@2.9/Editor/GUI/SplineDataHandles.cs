using UnityEngine;
using UnityEngine.Splines;

namespace UnityEditor.Splines
{
    public static class SplineDataHandles
    {
        public static void DataPointHandles<TSpline, TData>(
            this TSpline spline,
            SplineData<TData> splineData,
            bool useDefaultValueOnAdd = false)
            where TSpline : ISpline
        {
            DataPointHandles(spline, splineData, useDefaultValueOnAdd, 0);
        }

        public static void DataPointHandles<TSpline, TData>(
            this TSpline spline,
            SplineData<TData> splineData,
            bool useDefaultValueOnAdd,
            int splineID = 0)
            where TSpline : ISpline
        {
            if (spline == null || splineData == null || spline.Count == 0)
                return;

            for (int i = 0; i < splineData.Count; i++)
            {
                float t = splineData.GetNormalizedInterpolation(spline, splineData[i].Index);
                Vector3 pos = (Vector3)spline.EvaluatePosition(t);
                float size = HandleUtility.GetHandleSize(pos) * 0.08f;
                int id = GUIUtility.GetControlID(FocusType.Passive);
                Handles.DotHandleCap(id, pos, Quaternion.identity, size, Event.current != null ? Event.current.type : EventType.Repaint);
            }
        }
    }
}
