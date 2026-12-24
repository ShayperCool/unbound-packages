using System;
using UnityEngine;
using UnityEngine.Splines;

namespace UnityEditor.Splines
{
    public class SplineMeshHandle<T> : IDisposable where T : ISpline
    {
        private Mesh m_Mesh;
        private Material m_Material;

        public Material material
        {
            get => m_Material;
            set => m_Material = value;
        }

        public SplineMeshHandle()
        {
            m_Mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave };
        }

        public SplineMeshHandle(Material material)
            : this()
        {
            m_Material = material;
        }

        public void Do(T spline, float size, int resolution = SplineUtility.DrawResolutionDefault)
        {
            Do(GUIUtility.GetControlID(FocusType.Passive), spline, size, SplineHandles.lineColor, resolution);
        }

        public void Do(int controlID, T spline, float size, int resolution = SplineUtility.DrawResolutionDefault)
        {
            Do(controlID, spline, size, SplineHandles.lineColor, resolution);
        }

        public void Do(T spline, float size, Color color, int resolution = SplineUtility.DrawResolutionDefault)
        {
            Do(GUIUtility.GetControlID(FocusType.Passive), spline, size, color, resolution);
        }

        public void Do(int controlID, T spline, float size, Color color, int resolution = SplineUtility.DrawResolutionDefault)
        {
            if (spline == null || spline.Count < 2)
                return;
            int segments = Unity.Mathematics.math.max(2, resolution * spline.GetCurveCount());
            if (m_Mesh != null)
                SplineMesh.Extrude(spline, m_Mesh, size, 6, segments, false);
        }

        public void Dispose()
        {
            if (m_Mesh != null)
            {
                UnityEngine.Object.DestroyImmediate(m_Mesh);
                m_Mesh = null;
            }
        }
    }
}
