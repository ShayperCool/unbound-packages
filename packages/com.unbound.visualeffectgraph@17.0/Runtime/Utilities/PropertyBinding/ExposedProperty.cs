using System;

namespace UnityEngine.VFX.Utility
{
    [Serializable]
    public class ExposedProperty
    {
        [SerializeField]
        private string m_Name;

        [NonSerialized]
        private int m_Id;

        public ExposedProperty()
        {
            m_Id = -1;
        }

        private ExposedProperty(string name)
        {
            m_Name = name;
            m_Id = -1;
        }

        public static implicit operator ExposedProperty(string name)
        {
            return new ExposedProperty(name);
        }

        public static explicit operator string(ExposedProperty parameter)
        {
            return parameter.m_Name;
        }

        public static implicit operator int(ExposedProperty parameter)
        {
            if (parameter.m_Id == -1)
                parameter.m_Id = Shader.PropertyToID(parameter.m_Name ?? string.Empty);
            return parameter.m_Id;
        }

        public static ExposedProperty operator +(ExposedProperty self, ExposedProperty other)
        {
            return new ExposedProperty((self?.m_Name ?? string.Empty) + (other?.m_Name ?? string.Empty));
        }

        public override string ToString()
        {
            return m_Name;
        }
    }
}
