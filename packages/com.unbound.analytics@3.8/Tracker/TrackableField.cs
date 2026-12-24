// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Reflection;

namespace UnityEngine.Analytics
{
    [Serializable]
    public abstract class TrackablePropertyBase
    {
        [SerializeField]
        protected Object m_Target;

        [SerializeField]
        protected string m_Path;

        protected TrackablePropertyBase()
        {
        }

        internal Object TargetObject
        {
            get => m_Target;
            set => m_Target = value;
        }

        internal string PropertyPath
        {
            get => m_Path;
            set => m_Path = value;
        }
    }

    [Serializable]
    public class TrackableField : TrackablePropertyBase
    {
        [SerializeField]
        private string[] m_ValidTypeNames;

        [SerializeField]
        private string m_Type;

        [SerializeField]
        private string m_EnumType;

        public TrackableField(params Type[] validTypes)
        {
            if (validTypes != null && validTypes.Length > 0)
            {
                m_ValidTypeNames = new string[validTypes.Length];
                for (int i = 0; i < validTypes.Length; i++)
                    m_ValidTypeNames[i] = validTypes[i] != null ? validTypes[i].AssemblyQualifiedName : string.Empty;
            }
            else
            {
                m_ValidTypeNames = Array.Empty<string>();
            }
        }

        internal string[] ValidTypeNames => m_ValidTypeNames;
        internal string TypeName => m_Type;
        internal string EnumTypeName => m_EnumType;

        public object GetValue()
        {
            if (m_Target == null)
                return null;

            if (string.IsNullOrEmpty(m_Path))
                return m_Target;

            object current = m_Target;
            string path = m_Path;
            int start = 0;
            int length = path.Length;

            while (start < length && current != null)
            {
                if (current is Object unityObj && unityObj == null)
                    return null;

                int dot = path.IndexOf('.', start);
                string segment = dot < 0
                    ? (start == 0 ? path : path.Substring(start))
                    : path.Substring(start, dot - start);

                PropertyInfo prop = FindReadableProperty(current.GetType(), segment);
                if (prop == null)
                    return current;

                current = prop.GetValue(current, null);

                if (dot < 0)
                    break;

                start = dot + 1;
            }

            if (current is Object finalObj && finalObj == null)
                return null;

            return current;
        }

        internal static PropertyInfo FindReadableProperty(Type type, string name)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly;
            for (Type cur = type; cur != null; cur = cur.BaseType)
            {
                PropertyInfo[] props = cur.GetProperties(flags);
                for (int i = 0; i < props.Length; i++)
                {
                    PropertyInfo p = props[i];
                    if (p.CanRead &&
                        p.GetIndexParameters().Length == 0 &&
                        string.Equals(p.Name, name, StringComparison.Ordinal))
                    {
                        return p;
                    }
                }
            }
            return null;
        }
    }

    [Serializable]
    public class TrackableTrigger
    {
        [SerializeField]
        private GameObject m_Target;

        [SerializeField]
        private string m_MethodPath;

        public TrackableTrigger()
        {
        }
    }

    public class TriggerMethod
    {
        public TriggerMethod()
        {
        }
    }
}
