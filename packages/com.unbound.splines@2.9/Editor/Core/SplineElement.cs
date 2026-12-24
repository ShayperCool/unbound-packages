using System;
using Unity.Mathematics;
using UnityEngine.Splines;

namespace UnityEditor.Splines
{
    public enum HandleOrientation
    {
        Local = 0,
        Global = 1,
        Parent = 2,
        Element = 3
    }

    public interface ISelectableElement : IEquatable<ISelectableElement>
    {
        SplineInfo SplineInfo { get; }
        int KnotIndex { get; }
        float3 Position { get; set; }
        float3 LocalPosition { get; set; }
        bool IsValid();
    }

    public struct SelectableKnot : ISelectableElement, IEquatable<SelectableKnot>
    {
        private readonly SplineInfo m_SplineInfo;
        private readonly int m_KnotIndex;

        public readonly SplineInfo SplineInfo => m_SplineInfo;
        public readonly int KnotIndex => m_KnotIndex;

        public SelectableKnot(SplineInfo info, int index)
        {
            m_SplineInfo = info;
            m_KnotIndex = index;
        }

        public bool IsValid()
        {
            var spline = m_SplineInfo.Spline;
            return spline != null && m_KnotIndex >= 0 && m_KnotIndex < spline.Count;
        }

        public BezierKnot GetBezierKnot(bool worldSpace)
        {
            if (!IsValid())
                return default;
            BezierKnot knot = m_SplineInfo.Spline[m_KnotIndex];
            return worldSpace ? knot.Transform(m_SplineInfo.LocalToWorld) : knot;
        }

        public float3 LocalPosition
        {
            get => IsValid() ? m_SplineInfo.Spline[m_KnotIndex].Position : float3.zero;
            set
            {
                if (!IsValid())
                    return;
                var spline = m_SplineInfo.Spline;
                var knot = spline[m_KnotIndex];
                knot.Position = value;
                spline.SetKnot(m_KnotIndex, knot);
            }
        }

        public float3 Position
        {
            get => math.transform(m_SplineInfo.LocalToWorld, LocalPosition);
            set => LocalPosition = math.transform(math.inverse(m_SplineInfo.LocalToWorld), value);
        }

        public quaternion LocalRotation
        {
            get => IsValid() ? m_SplineInfo.Spline[m_KnotIndex].Rotation : quaternion.identity;
            set
            {
                if (!IsValid())
                    return;
                var spline = m_SplineInfo.Spline;
                var knot = spline[m_KnotIndex];
                knot.Rotation = value;
                spline.SetKnot(m_KnotIndex, knot);
            }
        }

        public quaternion Rotation
        {
            get
            {
                var tr = m_SplineInfo.Transform;
                quaternion parentRot = tr != null ? (quaternion)tr.rotation : quaternion.identity;
                return math.mul(parentRot, LocalRotation);
            }
            set
            {
                var tr = m_SplineInfo.Transform;
                quaternion parentRot = tr != null ? (quaternion)tr.rotation : quaternion.identity;
                LocalRotation = math.mul(math.inverse(parentRot), value);
            }
        }

        public TangentMode Mode
        {
            get => IsValid() ? m_SplineInfo.Spline.GetTangentMode(m_KnotIndex) : TangentMode.Broken;
            set
            {
                if (IsValid())
                    m_SplineInfo.Spline.SetTangentMode(m_KnotIndex, value);
            }
        }

        public float Tension
        {
            get => IsValid() ? m_SplineInfo.Spline.GetAutoSmoothTension(m_KnotIndex) : SplineUtility.DefaultTension;
            set
            {
                if (IsValid())
                    m_SplineInfo.Spline.SetAutoSmoothTension(m_KnotIndex, value);
            }
        }

        public SelectableTangent TangentIn => new SelectableTangent(m_SplineInfo, m_KnotIndex, BezierTangent.In);
        public SelectableTangent TangentOut => new SelectableTangent(m_SplineInfo, m_KnotIndex, BezierTangent.Out);

        public void SetTangentMode(TangentMode mode, BezierTangent main)
        {
            if (IsValid())
                m_SplineInfo.Spline.SetTangentMode(m_KnotIndex, mode, main);
        }

        public bool Equals(SelectableKnot other)
        {
            return m_SplineInfo.Equals(other.m_SplineInfo) && m_KnotIndex == other.m_KnotIndex;
        }

        public bool Equals(ISelectableElement other)
        {
            return other is SelectableKnot knot && Equals(knot);
        }

        public override bool Equals(object obj)
        {
            return obj is SelectableKnot other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (m_SplineInfo.GetHashCode() * 397) ^ m_KnotIndex;
            }
        }
    }

    public struct SelectableTangent : ISelectableElement, IEquatable<SelectableTangent>
    {
        private readonly SplineInfo m_SplineInfo;
        private readonly int m_KnotIndex;
        private readonly int m_TangentIndex;

        public readonly SplineInfo SplineInfo => m_SplineInfo;
        public readonly int KnotIndex => m_KnotIndex;
        public readonly int TangentIndex => m_TangentIndex;

        public SelectableKnot Owner => new SelectableKnot(m_SplineInfo, m_KnotIndex);

        public SelectableTangent OppositeTangent => new SelectableTangent(
            m_SplineInfo,
            m_KnotIndex,
            m_TangentIndex == (int)BezierTangent.In ? (int)BezierTangent.Out : (int)BezierTangent.In);

        public SelectableTangent(SplineInfo info, int knotIndex, int tangentIndex)
        {
            m_SplineInfo = info;
            m_KnotIndex = knotIndex;
            m_TangentIndex = tangentIndex;
        }

        public SelectableTangent(SplineInfo info, int knotIndex, BezierTangent tangent)
            : this(info, knotIndex, (int)tangent)
        {
        }

        public bool IsValid()
        {
            var spline = m_SplineInfo.Spline;
            return spline != null
                && m_KnotIndex >= 0
                && m_KnotIndex < spline.Count
                && (m_TangentIndex == (int)BezierTangent.In || m_TangentIndex == (int)BezierTangent.Out);
        }

        public float3 LocalDirection
        {
            get
            {
                if (!IsValid())
                    return float3.zero;
                var knot = m_SplineInfo.Spline[m_KnotIndex];
                float3 localTan = m_TangentIndex == (int)BezierTangent.In ? knot.TangentIn : knot.TangentOut;
                return math.rotate(knot.Rotation, localTan);
            }
            set
            {
                if (!IsValid())
                    return;
                var spline = m_SplineInfo.Spline;
                var knot = spline[m_KnotIndex];
                quaternion invRot = math.inverse(math.lengthsq(knot.Rotation.value) > 1e-12f ? knot.Rotation : quaternion.identity);
                float3 unrotated = math.rotate(invRot, value);
                if (m_TangentIndex == (int)BezierTangent.In)
                    knot.TangentIn = unrotated;
                else
                    knot.TangentOut = unrotated;
                spline.SetKnot(m_KnotIndex, knot, (BezierTangent)m_TangentIndex);
            }
        }

        public float3 Direction
        {
            get => math.rotate(m_SplineInfo.LocalToWorld, LocalDirection);
            set => LocalDirection = math.rotate(math.inverse(m_SplineInfo.LocalToWorld), value);
        }

        public float3 LocalPosition
        {
            get
            {
                if (!IsValid())
                    return float3.zero;
                return m_SplineInfo.Spline[m_KnotIndex].Position + LocalDirection;
            }
            set
            {
                if (!IsValid())
                    return;
                LocalDirection = value - m_SplineInfo.Spline[m_KnotIndex].Position;
            }
        }

        public float3 Position
        {
            get => math.transform(m_SplineInfo.LocalToWorld, LocalPosition);
            set => LocalPosition = math.transform(math.inverse(m_SplineInfo.LocalToWorld), value);
        }

        public bool Equals(SelectableTangent other)
        {
            return m_SplineInfo.Equals(other.m_SplineInfo)
                && m_KnotIndex == other.m_KnotIndex
                && m_TangentIndex == other.m_TangentIndex;
        }

        public bool Equals(ISelectableElement other)
        {
            return other is SelectableTangent t && Equals(t);
        }

        public override bool Equals(object obj)
        {
            return obj is SelectableTangent other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = m_SplineInfo.GetHashCode();
                hash = (hash * 397) ^ m_KnotIndex;
                hash = (hash * 397) ^ m_TangentIndex;
                return hash;
            }
        }
    }
}
