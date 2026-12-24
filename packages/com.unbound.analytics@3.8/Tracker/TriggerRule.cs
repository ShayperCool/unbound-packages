// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;

namespace UnityEngine.Analytics
{
    [Serializable]
    public class TriggerRule
    {
        private const int k_MaxEnumCacheTypes = 256;

        private static readonly ConcurrentDictionary<Type, Dictionary<string, object>> s_FormattedEnumMap =
            new ConcurrentDictionary<Type, Dictionary<string, object>>();

        [SerializeField]
        private TrackableField m_Target;

        [SerializeField]
        private TriggerOperator m_Operator;

        [SerializeField]
        private ValueProperty m_Value;

        [SerializeField]
        private ValueProperty m_Value2;

        public TriggerRule()
        {
        }

        public bool Test()
        {
            return Test(out _, out _);
        }

        public bool Test(out bool error, out string message)
        {
            if (m_Target == null)
            {
                error = true;
                message = "rule target is not set";
                return false;
            }

            object targetVal = m_Target.GetValue();
            if (targetVal == null)
            {
                error = true;
                message = "rule target is not set";
                return false;
            }

            if (!TryResolveValue(m_Value, out object val1))
            {
                error = true;
                message = "rule value is not set";
                return false;
            }

            bool needsSecond = m_Operator == TriggerOperator.IsBetween || m_Operator == TriggerOperator.IsBetweenOrEqualTo;
            object val2 = null;
            if (needsSecond && !TryResolveValue(m_Value2, out val2))
            {
                error = true;
                message = "rule value is not set";
                return false;
            }

            // Promote numeric comparisons cleanly (preserving precision and handling NaN without rounding floats into ints).
            if (IsNumericType(targetVal.GetType()))
            {
                return EvaluateNumeric(targetVal, val1, val2, needsSecond, out error, out message);
            }

            Type targetType = targetVal.GetType();
            if (!TryConvertOperand(val1, targetType, out object converted1))
            {
                error = true;
                message = "rule value type mismatch";
                return false;
            }

            object converted2 = null;
            if (needsSecond && !TryConvertOperand(val2, targetType, out converted2))
            {
                error = true;
                message = "rule value type mismatch";
                return false;
            }

            error = false;
            message = string.Empty;

            switch (m_Operator)
            {
                case TriggerOperator.Equals:
                    return AreEqual(targetVal, converted1);

                case TriggerOperator.DoesNotEqual:
                    return !AreEqual(targetVal, converted1);

                case TriggerOperator.IsGreaterThan:
                    return CompareValues(targetVal, converted1, out int gt) && gt > 0;

                case TriggerOperator.IsGreaterThanOrEqualTo:
                    return CompareValues(targetVal, converted1, out int ge) && ge >= 0;

                case TriggerOperator.IsLessThan:
                    return CompareValues(targetVal, converted1, out int lt) && lt < 0;

                case TriggerOperator.IsLessThanOrEqualTo:
                    return CompareValues(targetVal, converted1, out int le) && le <= 0;

                case TriggerOperator.IsBetween:
                    return CompareValues(targetVal, converted1, out int bLow)
                        && CompareValues(targetVal, converted2, out int bHigh)
                        && bLow > 0 && bHigh < 0;

                case TriggerOperator.IsBetweenOrEqualTo:
                    return CompareValues(targetVal, converted1, out int beLow)
                        && CompareValues(targetVal, converted2, out int beHigh)
                        && beLow >= 0 && beHigh <= 0;

                default:
                    return false;
            }
        }

        private bool EvaluateNumeric(
            object targetVal,
            object val1,
            object val2,
            bool needsSecond,
            out bool error,
            out string message)
        {
            // Use decimal when all operands are exact integer/decimal types to avoid 64-bit integer precision loss.
            decimal d2 = 0m;
            if (IsExactIntegerOrDecimal(targetVal)
                && TryToDecimalExact(targetVal, out decimal td)
                && TryToDecimalExact(val1, out decimal d1)
                && (!needsSecond || TryToDecimalExact(val2, out d2)))
            {
                error = false;
                message = string.Empty;
                switch (m_Operator)
                {
                    case TriggerOperator.Equals:
                        return td == d1;
                    case TriggerOperator.DoesNotEqual:
                        return td != d1;
                    case TriggerOperator.IsGreaterThan:
                        return td > d1;
                    case TriggerOperator.IsGreaterThanOrEqualTo:
                        return td >= d1;
                    case TriggerOperator.IsLessThan:
                        return td < d1;
                    case TriggerOperator.IsLessThanOrEqualTo:
                        return td <= d1;
                    case TriggerOperator.IsBetween:
                        return td > d1 && td < d2;
                    case TriggerOperator.IsBetweenOrEqualTo:
                        return td >= d1 && td <= d2;
                    default:
                        return false;
                }
            }

            if (!TryToDouble(targetVal, out double t) || !TryToDouble(val1, out double v1))
            {
                error = true;
                message = "rule value type mismatch";
                return false;
            }

            double v2 = 0.0;
            if (needsSecond && !TryToDouble(val2, out v2))
            {
                error = true;
                message = "rule value type mismatch";
                return false;
            }

            error = false;
            message = string.Empty;

            if (double.IsNaN(t) || double.IsNaN(v1) || (needsSecond && double.IsNaN(v2)))
                return m_Operator == TriggerOperator.DoesNotEqual;

            switch (m_Operator)
            {
                case TriggerOperator.Equals:
                    return t == v1;
                case TriggerOperator.DoesNotEqual:
                    return t != v1;
                case TriggerOperator.IsGreaterThan:
                    return t > v1;
                case TriggerOperator.IsGreaterThanOrEqualTo:
                    return t >= v1;
                case TriggerOperator.IsLessThan:
                    return t < v1;
                case TriggerOperator.IsLessThanOrEqualTo:
                    return t <= v1;
                case TriggerOperator.IsBetween:
                    return t > v1 && t < v2;
                case TriggerOperator.IsBetweenOrEqualTo:
                    return t >= v1 && t <= v2;
                default:
                    return false;
            }
        }

        private static bool IsNumericType(Type t)
        {
            if (t == null || t.IsEnum)
                return false;
            switch (Type.GetTypeCode(t))
            {
                case TypeCode.SByte:
                case TypeCode.Byte:
                case TypeCode.Int16:
                case TypeCode.UInt16:
                case TypeCode.Int32:
                case TypeCode.UInt32:
                case TypeCode.Int64:
                case TypeCode.UInt64:
                case TypeCode.Single:
                case TypeCode.Double:
                case TypeCode.Decimal:
                    return true;
                default:
                    return false;
            }
        }

        private static bool IsExactIntegerOrDecimal(object val)
        {
            if (val == null || val is float || val is double)
                return false;
            switch (Type.GetTypeCode(val.GetType()))
            {
                case TypeCode.SByte:
                case TypeCode.Byte:
                case TypeCode.Int16:
                case TypeCode.UInt16:
                case TypeCode.Int32:
                case TypeCode.UInt32:
                case TypeCode.Int64:
                case TypeCode.UInt64:
                case TypeCode.Decimal:
                    return true;
                default:
                    return false;
            }
        }

        private static bool TryToDecimalExact(object val, out decimal result)
        {
            result = 0m;
            if (val == null || val is float || val is double)
                return false;
            if (val is string s)
                return decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out result);
            if (!IsExactIntegerOrDecimal(val))
                return false;
            try
            {
                result = Convert.ToDecimal(val, CultureInfo.InvariantCulture);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static bool TryToDouble(object val, out double result)
        {
            result = 0.0;
            if (val == null)
                return false;
            if (val is double d)
            {
                result = d;
                return true;
            }
            if (val is float f)
            {
                result = f;
                return true;
            }
            if (val is string s)
                return double.TryParse(s, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out result);
            if (!IsNumericType(val.GetType()))
                return false;
            try
            {
                result = Convert.ToDouble(val, CultureInfo.InvariantCulture);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static bool TryResolveValue(ValueProperty prop, out object resolved)
        {
            resolved = null;
            if (prop == null)
                return false;

            switch (prop.propertyType)
            {
                case ValueProperty.PropertyType.Static:
                    resolved = prop.propertyValue;
                    return resolved != null;

                case ValueProperty.PropertyType.Dynamic:
                    if (prop.target == null)
                        return false;
                    resolved = prop.target.GetValue();
                    return resolved != null;

                default:
                    return false;
            }
        }

        private static bool TryConvertOperand(object operand, Type targetType, out object converted)
        {
            converted = null;
            if (operand == null)
                return false;

            if (targetType.IsInstanceOfType(operand))
            {
                converted = operand;
                return true;
            }

            if (targetType == typeof(string))
            {
                converted = operand.ToString();
                return true;
            }

            if (targetType.IsEnum)
            {
                if (operand is string s)
                {
                    if (TryParseEnumWithCase(targetType, s, out converted))
                        return true;
                    return false;
                }
                try
                {
                    converted = Enum.ToObject(targetType, operand);
                    return true;
                }
                catch
                {
                    return false;
                }
            }

            if (targetType == typeof(bool) && operand is string boolStr)
            {
                if (bool.TryParse(boolStr, out bool b))
                {
                    converted = b;
                    return true;
                }
                return false;
            }

            try
            {
                converted = Convert.ChangeType(operand, targetType, CultureInfo.InvariantCulture);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static bool TryParseEnumWithCase(Type enumType, string text, out object parsed)
        {
            parsed = null;
            if (string.IsNullOrEmpty(text))
                return false;

            try
            {
                parsed = Enum.Parse(enumType, text, true);
                return true;
            }
            catch
            {
                // Fall back to [EnumCase]-formatted names (e.g., "main_menu" -> ScreenName.MainMenu).
            }

            Dictionary<string, object> map = GetFormattedEnumLookup(enumType);
            return map.TryGetValue(text, out parsed);
        }

        private static Dictionary<string, object> GetFormattedEnumLookup(Type enumType)
        {
            if (s_FormattedEnumMap.TryGetValue(enumType, out Dictionary<string, object> cached))
                return cached;

            var attr = enumType.GetCustomAttribute<EnumCase>(false);
            EnumCase.Styles style = attr != null ? attr.Style : EnumCase.Styles.None;

            Array values = Enum.GetValues(enumType);
            var map = new Dictionary<string, object>(values.Length, StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < values.Length; i++)
            {
                object val = values.GetValue(i);
                string raw = val.ToString();
                string formatted = FormatEnumName(raw, style);
                if (!map.ContainsKey(formatted))
                    map[formatted] = val;
            }

            if (s_FormattedEnumMap.Count < k_MaxEnumCacheTypes)
                s_FormattedEnumMap.TryAdd(enumType, map);

            return map;
        }

        private static string FormatEnumName(string name, EnumCase.Styles style)
        {
            switch (style)
            {
                case EnumCase.Styles.Lower:
                    return name.ToLowerInvariant();
                case EnumCase.Styles.Snake:
                    var sb = new StringBuilder(name.Length + 4);
                    for (int i = 0; i < name.Length; i++)
                    {
                        char c = name[i];
                        if (char.IsUpper(c))
                        {
                            if (i > 0 && name[i - 1] != '_')
                            {
                                bool prevUpper = char.IsUpper(name[i - 1]);
                                bool nextLower = (i + 1 < name.Length) && char.IsLower(name[i + 1]);
                                if (!prevUpper || nextLower)
                                    sb.Append('_');
                            }
                            sb.Append(char.ToLowerInvariant(c));
                        }
                        else
                        {
                            sb.Append(c);
                        }
                    }
                    return sb.ToString();
                default:
                    return name;
            }
        }

        private static bool AreEqual(object a, object b)
        {
            if (a is IComparable cmp)
            {
                try
                {
                    return cmp.CompareTo(b) == 0;
                }
                catch
                {
                    return Equals(a, b);
                }
            }
            return Equals(a, b);
        }

        private static bool CompareValues(object a, object b, out int comparison)
        {
            if (a is IComparable cmp)
            {
                try
                {
                    comparison = cmp.CompareTo(b);
                    return true;
                }
                catch
                {
                    comparison = 0;
                    return false;
                }
            }
            comparison = 0;
            return false;
        }
    }
}
