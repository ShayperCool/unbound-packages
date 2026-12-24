using System;
using Unity.Mathematics;

namespace UnityEngine.Splines
{
    [Serializable]
    public class EmbeddedSplineData
    {
        [SerializeField]
        private SplineContainer m_Container;

        [SerializeField]
        private int m_SplineIndex;

        [SerializeField]
        private EmbeddedSplineDataType m_Type;

        [SerializeField]
        private string m_Key;

        public SplineContainer Container
        {
            get => m_Container;
            set => m_Container = value;
        }

        public int SplineIndex
        {
            get => m_SplineIndex;
            set => m_SplineIndex = value;
        }

        public EmbeddedSplineDataType Type
        {
            get => m_Type;
            set => m_Type = value;
        }

        public string Key
        {
            get => m_Key;
            set => m_Key = value;
        }

        public EmbeddedSplineData()
        {
        }

        public EmbeddedSplineData(
            string key,
            EmbeddedSplineDataType type,
            SplineContainer container = null,
            int splineIndex = 0)
        {
            m_Key = key;
            m_Type = type;
            m_Container = container;
            m_SplineIndex = splineIndex;
        }

        public bool TryGetSpline(out Spline spline)
        {
            if (m_Container != null && m_SplineIndex >= 0 && m_SplineIndex < m_Container.Splines.Count)
            {
                spline = m_Container.Splines[m_SplineIndex];
                return spline != null;
            }
            spline = null;
            return false;
        }

        public bool TryGetFloatData(out SplineData<float> data)
        {
            if (TryGetSpline(out var spline) && !string.IsNullOrEmpty(m_Key))
                return spline.TryGetFloatData(m_Key, out data);
            data = null;
            return false;
        }

        public SplineData<float> GetOrCreateFloatData()
        {
            return TryGetSpline(out var spline) && !string.IsNullOrEmpty(m_Key)
                ? spline.GetOrCreateFloatData(m_Key)
                : null;
        }

        public bool TryGetFloat4Data(out SplineData<float4> data)
        {
            if (TryGetSpline(out var spline) && !string.IsNullOrEmpty(m_Key))
                return spline.TryGetFloat4Data(m_Key, out data);
            data = null;
            return false;
        }

        public SplineData<float4> GetOrCreateFloat4Data()
        {
            return TryGetSpline(out var spline) && !string.IsNullOrEmpty(m_Key)
                ? spline.GetOrCreateFloat4Data(m_Key)
                : null;
        }

        public bool TryGetIntData(out SplineData<int> data)
        {
            if (TryGetSpline(out var spline) && !string.IsNullOrEmpty(m_Key))
                return spline.TryGetIntData(m_Key, out data);
            data = null;
            return false;
        }

        public SplineData<int> GetOrCreateIntData()
        {
            return TryGetSpline(out var spline) && !string.IsNullOrEmpty(m_Key)
                ? spline.GetOrCreateIntData(m_Key)
                : null;
        }

        public bool TryGetObjectData(out SplineData<Object> data)
        {
            if (TryGetSpline(out var spline) && !string.IsNullOrEmpty(m_Key))
                return spline.TryGetObjectData(m_Key, out data);
            data = null;
            return false;
        }

        public SplineData<Object> GetOrCreateObjectData()
        {
            return TryGetSpline(out var spline) && !string.IsNullOrEmpty(m_Key)
                ? spline.GetOrCreateObjectData(m_Key)
                : null;
        }
    }
}
