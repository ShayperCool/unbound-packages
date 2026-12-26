// Clean-room Unbound Input System implementation.
using System;
using System.Collections.Generic;
using System.Text;

namespace UnityEngine.InputSystem.Utilities
{
    public unsafe partial struct NameAndParameters
    {
        public string name { get; set; }
        public ReadOnlyArray<NamedValue> parameters { get; set; }

        public static NameAndParameters Parse(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return default;
            var trimmed = text.Trim();
            int open = trimmed.IndexOf('(');
            if (open < 0)
                return new NameAndParameters { name = trimmed, parameters = default };
            int close = trimmed.LastIndexOf(')');
            if (close <= open)
                return new NameAndParameters { name = trimmed.Substring(0, open).Trim(), parameters = default };
            var n = trimmed.Substring(0, open).Trim();
            var paramStr = trimmed.Substring(open + 1, close - open - 1);
            var parsedParams = NamedValue.ParseMultiple(paramStr);
            return new NameAndParameters
            {
                name = n,
                parameters = new ReadOnlyArray<NamedValue>(parsedParams),
            };
        }

        public static IEnumerable<NameAndParameters> ParseMultiple(string text)
        {
            var list = new List<NameAndParameters>();
            if (string.IsNullOrWhiteSpace(text))
                return list;

            int start = 0;
            int parenDepth = 0;
            for (int i = 0; i <= text.Length; i++)
            {
                char c = i < text.Length ? text[i] : ';';
                if (c == '(') parenDepth++;
                else if (c == ')' && parenDepth > 0) parenDepth--;
                else if (i == text.Length || ((c == ',' || c == ';') && parenDepth == 0))
                {
                    var slice = text.Substring(start, i - start).Trim();
                    if (slice.Length > 0)
                        list.Add(Parse(slice));
                    start = i + 1;
                }
            }
            return list;
        }

        public override string ToString()
        {
            if (string.IsNullOrEmpty(name))
                return string.Empty;
            if (parameters.Count == 0)
                return name;
            var sb = new StringBuilder();
            sb.Append(name).Append('(');
            for (int i = 0; i < parameters.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(parameters[i].ToString());
            }
            sb.Append(')');
            return sb.ToString();
        }
    }
}
