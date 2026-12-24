using System;
using UnityEngine.Serialization;

namespace UnityEngine.Splines
{
    public interface IDataPoint
    {
        float Index { get; set; }
    }

    [Serializable]
    public struct DataPoint<TDataType> : IComparable<DataPoint<TDataType>>, IComparable<float>, IDataPoint
    {
        [FormerlySerializedAs("m_Time")]
        [SerializeField]
        private float m_Index;

        [SerializeField]
        private TDataType m_Value;

        public float Index
        {
            get => m_Index;
            set => m_Index = value;
        }

        public TDataType Value
        {
            get => m_Value;
            set => m_Value = value;
        }

        public DataPoint(float index, TDataType value)
        {
            m_Index = index;
            m_Value = value;
        }

        public int CompareTo(DataPoint<TDataType> other)
        {
            return m_Index.CompareTo(other.m_Index);
        }

        public int CompareTo(float other)
        {
            return m_Index.CompareTo(other);
        }

        public override string ToString()
        {
            return $"{m_Index} {m_Value}";
        }
    }
}
