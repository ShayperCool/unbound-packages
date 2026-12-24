using UnityEngine;

namespace UnityEditor.U2D.Common.Path
{
    internal class ScriptableData<T> : ScriptableObject
    {
        private T m_Data;
        private int m_Index;
        private UnityEngine.Object m_Owner;

        public T data
        {
            get => m_Data;
            set => m_Data = value;
        }

        public int index
        {
            get => m_Index;
            set => m_Index = value;
        }

        public UnityEngine.Object owner
        {
            get => m_Owner;
            set => m_Owner = value;
        }
    }
}
