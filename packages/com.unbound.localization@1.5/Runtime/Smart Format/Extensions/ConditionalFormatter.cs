// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Globalization;
using UnityEngine.Localization.SmartFormat.Core.Extensions;

namespace UnityEngine.Localization.SmartFormat.Extensions
{
    [Serializable]
    public partial class ConditionalFormatter : FormatterBase, IFormatterLiteralExtractor
    {
        private static readonly string[] k_DefaultNames = { "conditional", "cond", "" };

        public override string[] DefaultNames => k_DefaultNames;

        public ConditionalFormatter() { }

        public override bool TryEvaluateFormat(IFormattingInfo formattingInfo)
        {
            var format = formattingInfo.Format;
            if (format == null)
                return false;

            var parameters = format.Split('|');
            if (parameters.Count == 1)
                return false;

            object current = formattingInfo.CurrentValue;
            bool isNumeric = PluralLocalizationFormatter.TryConvertToDecimal(current, out decimal numVal);

            // Check explicit conditional clauses with '?' (e.g. >=10?High|Low)
            bool hasComplex = false;
            for (int i = 0; i < parameters.Count; i++)
            {
                var p = parameters[i];
                int qIdx = p.IndexOf('?');
                if (qIdx >= 0)
                {
                    hasComplex = true;
                    string condExpr = p.Substring(0, qIdx).RawText.Trim();
                    if (isNumeric && EvaluateNumericCondition(numVal, condExpr))
                    {
                        formattingInfo.Write(p.Substring(qIdx + 1), current);
                        return true;
                    }
                    if (!isNumeric && EvaluateNonNumericCondition(current, condExpr))
                    {
                        formattingInfo.Write(p.Substring(qIdx + 1), current);
                        return true;
                    }
                }
                else if (hasComplex && i == parameters.Count - 1)
                {
                    // Else branch
                    formattingInfo.Write(p, current);
                    return true;
                }
            }

            if (hasComplex)
                return true;

            // Simple boolean / explicitly-named numeric conditional
            if (current is bool b)
            {
                formattingInfo.Write(b ? parameters[0] : parameters[1], current);
                return true;
            }

            bool isExplicitlyNamed = !string.IsNullOrEmpty(formattingInfo.Placeholder?.FormatterName);
            if (isNumeric && isExplicitlyNamed)
            {
                if (parameters.Count == 2)
                {
                    formattingInfo.Write(numVal == 0m ? parameters[1] : parameters[0], current);
                    return true;
                }
                if (parameters.Count == 3)
                {
                    int idx = numVal < 0m ? 0 : (numVal == 0m ? 1 : 2);
                    formattingInfo.Write(parameters[idx], current);
                    return true;
                }
            }

            return false;
        }

        private static bool EvaluateNonNumericCondition(object current, string expr)
        {
            if (string.IsNullOrEmpty(expr))
                return false;
            if (current is bool b)
                return string.Equals(expr, b ? "true" : "false", StringComparison.OrdinalIgnoreCase);
            if (current == null)
                return string.Equals(expr, "null", StringComparison.OrdinalIgnoreCase);
            return string.Equals(current.ToString(), expr, StringComparison.OrdinalIgnoreCase);
        }

        private static bool EvaluateNumericCondition(decimal value, string expr)
        {
            // Support OR ('/') and AND ('&')
            string[] orParts = expr.Split('/');
            for (int o = 0; o < orParts.Length; o++)
            {
                string[] andParts = orParts[o].Split('&');
                bool allTrue = true;
                for (int a = 0; a < andParts.Length; a++)
                {
                    if (!EvaluateSingleNumericClause(value, andParts[a].Trim()))
                    {
                        allTrue = false;
                        break;
                    }
                }
                if (allTrue)
                    return true;
            }
            return false;
        }

        private static bool EvaluateSingleNumericClause(decimal value, string clause)
        {
            if (string.IsNullOrEmpty(clause))
                return false;

            string op;
            string numStr;
            if (clause.StartsWith(">=", StringComparison.Ordinal) ||
                clause.StartsWith("<=", StringComparison.Ordinal) ||
                clause.StartsWith("!=", StringComparison.Ordinal) ||
                clause.StartsWith("==", StringComparison.Ordinal))
            {
                op = clause.Substring(0, 2);
                numStr = clause.Substring(2).Trim();
            }
            else if (clause[0] == '>' || clause[0] == '<' || clause[0] == '=')
            {
                op = clause.Substring(0, 1);
                numStr = clause.Substring(1).Trim();
            }
            else
            {
                op = "=";
                numStr = clause;
            }

            if (!decimal.TryParse(numStr, NumberStyles.Float, CultureInfo.InvariantCulture, out decimal rhs))
                return false;

            switch (op)
            {
                case ">=": return value >= rhs;
                case "<=": return value <= rhs;
                case "!=": return value != rhs;
                case ">": return value > rhs;
                case "<": return value < rhs;
                case "=":
                case "==": return value == rhs;
                default: return false;
            }
        }

        public void WriteAllLiterals(IFormattingInfo formattingInfo)
        {
            var format = formattingInfo.Format;
            if (format == null)
                return;
            var parts = format.Split('|');
            for (int i = 0; i < parts.Count; i++)
            {
                int q = parts[i].IndexOf('?');
                formattingInfo.Write(q >= 0 ? parts[i].Substring(q + 1) : parts[i], null);
            }
        }
    }
}
