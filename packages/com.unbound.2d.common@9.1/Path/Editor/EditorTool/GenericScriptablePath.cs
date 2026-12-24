using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.U2D.Common.Path
{
    internal class GenericScriptablePath<T> : ScriptablePath
    {
        private readonly List<T> m_Data = new List<T>();

        public T[] data
        {
            get => m_Data.ToArray();
            set
            {
                ClearData();
                if (value == null) return;
                for (int i = 0; i < value.Length; i++)
                    m_Data.Add(value[i]);
            }
        }

        public T GetData(int index)
        {
            return m_Data[index];
        }

        public void SetData(int index, T data)
        {
            while (m_Data.Count <= index)
                m_Data.Add(Create());
            m_Data[index] = data;
        }

        public override void Clear()
        {
            base.Clear();
            ClearData();
        }

        public override void AddPoint(ControlPoint controlPoint)
        {
            base.AddPoint(controlPoint);
            m_Data.Add(Create());
        }

        public override void InsertPoint(int index, ControlPoint controlPoint)
        {
            base.InsertPoint(index, controlPoint);
            m_Data.Insert(index, Create());
        }

        public override void RemovePoint(int index)
        {
            base.RemovePoint(index);
            if (index >= 0 && index < m_Data.Count)
            {
                Destroy(m_Data[index]);
                m_Data.RemoveAt(index);
            }
        }

        protected virtual T Create()
        {
            return default(T);
        }

        protected virtual void Destroy(T data)
        {
        }

        private void ClearData()
        {
            for (int i = 0; i < m_Data.Count; i++)
                Destroy(m_Data[i]);
            m_Data.Clear();
        }
    }
}
