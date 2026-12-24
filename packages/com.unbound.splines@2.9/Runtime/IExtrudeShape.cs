using System;
using Unity.Mathematics;

namespace UnityEngine.Splines
{
    public interface IExtrudeShape
    {
        int SideCount { get; }
        float2 GetPosition(float t, int index);
        void Setup(ISpline path, int segmentCount) { }
        void SetSegment(int index, float t, float3 position, float3 tangent, float3 up) { }
    }

    public struct ExtrudeSettings<T> where T : IExtrudeShape
    {
        internal const int MinSegmentCount = 2;
        internal const int MaxSegmentCount = 4096;
        internal const float MinRadius = 0.00001f;
        internal const float MaxRadius = 10000f;

        private int m_SegmentCount;
        private bool m_CapEnds;
        private float2 m_Range;
        private float m_Radius;
        private bool m_FlipNormals;
        private T m_Shape;

        public T Shape
        {
            get => m_Shape;
            set => m_Shape = value;
        }

        public int SegmentCount
        {
            get => math.clamp(m_SegmentCount, MinSegmentCount, MaxSegmentCount);
            set => m_SegmentCount = math.clamp(value, MinSegmentCount, MaxSegmentCount);
        }

        public bool CapEnds
        {
            get => m_CapEnds;
            set => m_CapEnds = value;
        }

        public float2 Range
        {
            get => m_Range;
            set => m_Range = value;
        }

        public float Radius
        {
            get => math.clamp(m_Radius, MinRadius, MaxRadius);
            set => m_Radius = math.clamp(value, MinRadius, MaxRadius);
        }

        public bool FlipNormals
        {
            get => m_FlipNormals;
            set => m_FlipNormals = value;
        }

        internal int SideCount => m_Shape != null ? m_Shape.SideCount : 0;

        public ExtrudeSettings(T shape)
            : this(16, true, new float2(0f, 1f), 0.5f, shape)
        {
        }

        public ExtrudeSettings(int segments, bool capped, float2 range, float radius, T shape)
        {
            m_SegmentCount = math.clamp(segments, MinSegmentCount, MaxSegmentCount);
            m_CapEnds = capped;
            m_Range = range;
            m_Radius = math.clamp(radius, MinRadius, MaxRadius);
            m_FlipNormals = false;
            m_Shape = shape;
        }
    }

    namespace ExtrusionShapes
    {
        [Serializable]
        public sealed class Circle : IExtrudeShape
        {
            private const int MinSides = 2;
            private const int MaxSides = 2084;

            [SerializeField, Min(2)]
            private int m_Sides = 8;

            [NonSerialized]
            private float m_Rads;

            public int SideCount
            {
                get => math.clamp(m_Sides, MinSides, MaxSides);
                set
                {
                    m_Sides = math.clamp(value, MinSides, MaxSides);
                    m_Rads = math.radians(360f / m_Sides);
                }
            }

            public Circle()
            {
                m_Rads = math.radians(360f / SideCount);
            }

            public void Setup(ISpline path, int segmentCount)
            {
                m_Rads = math.radians(360f / SideCount);
            }

            public float2 GetPosition(float t, int index)
            {
                if (m_Rads <= 0f)
                    m_Rads = math.radians(360f / SideCount);
                float angle = index * m_Rads;
                return new float2(math.cos(angle), math.sin(angle));
            }
        }

        [Serializable]
        public sealed class Square : IExtrudeShape
        {
            // CCW winding in (right, up) plane so Unity CW front-facing quads point outward
            private static readonly float2[] s_Template =
            {
                new float2(-0.5f, -0.5f),
                new float2(0.5f, -0.5f),
                new float2(0.5f, 0.5f),
                new float2(-0.5f, 0.5f)
            };

            public int SideCount => 4;

            public float2 GetPosition(float t, int index)
            {
                return s_Template[index % 4];
            }
        }

        [Serializable]
        public sealed class Road : IExtrudeShape
        {
            // Right-to-left in (right, up) plane so cross(b-a, forward) = cross(-X, +Z) = +Y (upward)
            private static readonly float2[] s_Template =
            {
                new float2(0.5f, 0f),
                new float2(-0.5f, 0f)
            };

            public int SideCount => 2;

            public float2 GetPosition(float t, int index)
            {
                return s_Template[index % 2];
            }
        }

        [Serializable]
        public class SplineShape : IExtrudeShape
        {
            public enum Axis
            {
                X = 0,
                Y = 1,
                Z = 2
            }

            [SerializeField]
            private SplineContainer m_Template;

            [SerializeField]
            private int m_SplineIndex;

            [SerializeField, Min(2)]
            private int m_SideCount = 12;

            [SerializeField]
            [Tooltip("The axis of the template spline to be used when winding the vertices along the extruded mesh.")]
            public Axis m_Axis = Axis.Y;

            public SplineContainer SplineContainer
            {
                get => m_Template;
                set => m_Template = value;
            }

            public int SplineIndex
            {
                get => m_SplineIndex;
                set => m_SplineIndex = value;
            }

            public int SideCount
            {
                get => math.max(2, m_SideCount);
                set => m_SideCount = math.max(2, value);
            }

            public Spline Spline
            {
                get
                {
                    if (m_Template == null || m_Template.Splines == null || m_SplineIndex < 0 || m_SplineIndex >= m_Template.Splines.Count)
                        return null;
                    return m_Template.Splines[m_SplineIndex];
                }
            }

            public float2 GetPosition(float t, int index)
            {
                var sp = Spline;
                if (sp == null || sp.Count == 0)
                    return float2.zero;

                int sides = SideCount;
                float u = sides > 1 ? index / (float)(sp.Closed ? sides : sides - 1) : 0f;
                float3 p = sp.EvaluatePosition(math.clamp(u, 0f, 1f));
                switch (m_Axis)
                {
                    case Axis.X: return new float2(p.y, p.z);
                    case Axis.Y: return new float2(p.x, p.z);
                    case Axis.Z:
                    default: return new float2(p.x, p.y);
                }
            }
        }
    }
}
