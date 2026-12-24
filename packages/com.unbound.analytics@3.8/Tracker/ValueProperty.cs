// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Globalization;

namespace UnityEngine.Analytics
{
    [Serializable]
    public class ValueProperty
    {
        public enum PropertyType
        {
            Disabled = 0,
            Static = 1,
            Dynamic = 2
        }

        [SerializeField]
        private bool m_EditingCustomValue;

        [SerializeField]
        private int m_PopupIndex;

        [SerializeField]
        private string m_CustomValue;

        [SerializeField]
        private bool m_FixedType;

        [SerializeField]
        private string m_EnumType;

        [SerializeField]
        private bool m_EnumTypeIsCustomizable;

        [SerializeField]
        private bool m_CanDisable;

        [SerializeField]
        private PropertyType m_PropertyType;

        [SerializeField]
        private string m_ValueType;

        [SerializeField]
        private string m_Value;

        [SerializeField]
        private TrackableField m_Target;

        public ValueProperty()
        {
        }

        internal PropertyType propertyType => m_PropertyType;

        public string propertyValue
        {
            get
            {
                switch (m_PropertyType)
                {
                    case PropertyType.Static:
                        return m_Value;
                    case PropertyType.Dynamic:
                        object resolved = m_Target != null ? m_Target.GetValue() : null;
                        return resolved != null ? resolved.ToString() : string.Empty;
                    default:
                        return null;
                }
            }
        }

        public string valueType
        {
            get => m_ValueType;
            set => m_ValueType = value;
        }

        public TrackableField target => m_Target;

        internal object ResolveRuntimeValue()
        {
            switch (m_PropertyType)
            {
                case PropertyType.Static:
                    return m_Value;
                case PropertyType.Dynamic:
                    return m_Target != null ? m_Target.GetValue() : null;
                default:
                    return null;
            }
        }

        public bool IsValid()
        {
            // Matches Unity contract: Type.GetType(null) throws ArgumentNullException when m_ValueType is null.
            Type resolvedType = Type.GetType(m_ValueType);
            if (resolvedType == null && !string.IsNullOrEmpty(m_ValueType))
                resolvedType = FindTypeInLoadedAssemblies(m_ValueType);

            switch (m_PropertyType)
            {
                case PropertyType.Static:
                    if (resolvedType == null)
                        return false;
                    return ValidateStaticValue(resolvedType, m_Value);

                case PropertyType.Dynamic:
                    return m_Target != null && m_Target.TargetObject != null && !string.IsNullOrEmpty(m_Target.PropertyPath);

                default:
                    return false;
            }
        }

        private static bool ValidateStaticValue(Type type, string raw)
        {
            if (type == typeof(string))
                return !string.IsNullOrEmpty(raw);

            if (string.IsNullOrEmpty(raw))
                return false;

            if (type == typeof(bool))
                return bool.TryParse(raw, out _);
            if (type == typeof(int))
                return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out _);
            if (type == typeof(long))
                return long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out _);
            if (type == typeof(short))
                return short.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out _);
            if (type == typeof(byte))
                return byte.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out _);
            if (type == typeof(sbyte))
                return sbyte.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out _);
            if (type == typeof(uint))
                return uint.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out _);
            if (type == typeof(ulong))
                return ulong.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out _);
            if (type == typeof(ushort))
                return ushort.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out _);
            if (type == typeof(float))
                return float.TryParse(raw, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out _);
            if (type == typeof(double))
                return double.TryParse(raw, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out _);
            if (type == typeof(decimal))
                return decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out _);
            if (type.IsEnum)
                return true;

            return true;
        }

        private static Type FindTypeInLoadedAssemblies(string fullName)
        {
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                Type t = assemblies[i].GetType(fullName, false);
                if (t != null)
                    return t;
            }
            return null;
        }
    }
}
