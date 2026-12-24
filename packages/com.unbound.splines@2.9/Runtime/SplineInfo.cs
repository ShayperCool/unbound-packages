using System;
using Unity.Mathematics;

namespace UnityEngine.Splines
{
    [Serializable]
    public struct SplineInfo : IEquatable<SplineInfo>, ISerializationCallbackReceiver
    {
        [SerializeField]
        private Object m_Object;

        [SerializeReference]
        private ISplineContainer m_Container;

        [SerializeField]
        private int m_SplineIndex;

        public Object Object => m_Object != null ? m_Object : m_Container as Object;

        public ISplineContainer Container
        {
            get => m_Container ?? (m_Object as ISplineContainer);
            set
            {
                m_Container = value;
                m_Object = value as Object;
            }
        }

        public int Index
        {
            get => m_SplineIndex;
            set => m_SplineIndex = value;
        }

        public Transform Transform
        {
            get
            {
                var obj = Object;
                if (obj is Component comp)
                    return comp.transform;
                if (obj is GameObject go)
                    return go.transform;
                return null;
            }
        }

        public float4x4 LocalToWorld
        {
            get
            {
                var t = Transform;
                return t != null ? (float4x4)t.localToWorldMatrix : float4x4.identity;
            }
        }

        public Spline Spline
        {
            get
            {
                var c = Container;
                if (c == null || c.Splines == null || m_SplineIndex < 0 || m_SplineIndex >= c.Splines.Count)
                    return null;
                return c.Splines[m_SplineIndex];
            }
        }

        public SplineInfo(ISplineContainer container, int index)
        {
            m_Container = container;
            m_Object = container as Object;
            m_SplineIndex = index;
        }

        public void OnBeforeSerialize()
        {
            if (m_Container is Object obj)
            {
                m_Object = obj;
                m_Container = null;
            }
        }

        public void OnAfterDeserialize()
        {
            if (m_Container == null && m_Object is ISplineContainer container)
                m_Container = container;
        }

        public bool Equals(SplineInfo other)
        {
            return Equals(Container, other.Container) && m_SplineIndex == other.m_SplineIndex;
        }

        public override bool Equals(object obj)
        {
            return obj is SplineInfo other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                var c = Container;
                int hash = c != null ? c.GetHashCode() : 0;
                return (hash * 397) ^ m_SplineIndex;
            }
        }
    }
}
