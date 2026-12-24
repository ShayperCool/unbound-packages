using System;
using UnityEngine;
using UnityEngine.Splines;

namespace UnityEditor.Splines
{
    [AttributeUsage(AttributeTargets.Class)]
    [Obsolete("Use SplineDataHandles.DataPointHandles instead and EditorTools to interact with SplineData.", false)]
    public class CustomSplineDataHandle : Attribute
    {
        internal readonly Type TargetType;

        public CustomSplineDataHandle(Type type)
        {
            TargetType = type;
        }
    }

    internal interface ISplineDataHandle
    {
        void SetAttribute(SplineDataHandleAttribute attribute);
    }

    [Obsolete("Use SplineDataHandles.DataPointHandles instead and EditorTools to interact with SplineData.", false)]
    public abstract class SplineDataHandle<T> : ISplineDataHandle
    {
        private SplineDataHandleAttribute m_Attribute;
        private int[] m_ControlIDs = Array.Empty<int>();

        public SplineDataHandleAttribute attribute => m_Attribute;
        public int[] controlIDs => m_ControlIDs;

        void ISplineDataHandle.SetAttribute(SplineDataHandleAttribute attribute)
        {
            m_Attribute = attribute;
        }

        public virtual void DrawSplineData(SplineData<T> splineData, Spline spline, Matrix4x4 localToWorld, Color color)
        {
            if (splineData == null || spline == null || spline.Count == 0)
                return;

            if (m_ControlIDs == null || m_ControlIDs.Length != splineData.Count)
                m_ControlIDs = new int[splineData.Count];

            for (int i = 0; i < splineData.Count; i++)
            {
                m_ControlIDs[i] = GUIUtility.GetControlID(FocusType.Passive);
                float t = splineData.GetNormalizedInterpolation(spline, splineData[i].Index);
                spline.Evaluate(t, out var pos, out var tan, out var up);
                Vector3 wp = localToWorld.MultiplyPoint3x4((Vector3)pos);
                Vector3 wd = localToWorld.MultiplyVector((Vector3)tan).normalized;
                Vector3 wu = localToWorld.MultiplyVector((Vector3)up).normalized;
                DrawDataPoint(m_ControlIDs[i], wp, wd, wu, splineData, i);
            }
        }

        public virtual void DrawDataPoint(
            int controlID,
            Vector3 position,
            Vector3 direction,
            Vector3 upDirection,
            SplineData<T> splineData,
            int dataPointIndex)
        {
        }
    }
}
