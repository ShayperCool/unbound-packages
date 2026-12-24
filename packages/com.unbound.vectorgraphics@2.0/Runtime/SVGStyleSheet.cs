// Clean-room Unbound VectorGraphics CSS Stylesheet Parser (MIT License)
using System;
using System.Collections.Generic;

namespace Unity.VectorGraphics
{
    internal class SVGStyleSheet
    {
        private readonly Dictionary<string, Dictionary<string, string>> m_Rules =
            new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);

        public void ParseCss(string cssText)
        {
            if (string.IsNullOrWhiteSpace(cssText))
                return;

            // Strip /* ... */ comments
            string cleaned = StripComments(cssText);
            int pos = 0;
            int len = cleaned.Length;

            while (pos < len)
            {
                int braceOpen = cleaned.IndexOf('{', pos);
                if (braceOpen < 0)
                    break;
                int braceClose = cleaned.IndexOf('}', braceOpen + 1);
                if (braceClose < 0)
                    break;

                string selectorGroup = cleaned.Substring(pos, braceOpen - pos);
                string body = cleaned.Substring(braceOpen + 1, braceClose - braceOpen - 1);
                pos = braceClose + 1;

                var declarations = ParseDeclarations(body);
                if (declarations.Count == 0)
                    continue;

                string[] selectors = selectorGroup.Split(',');
                for (int i = 0; i < selectors.Length; i++)
                {
                    string sel = selectors[i].Trim();
                    if (string.IsNullOrEmpty(sel))
                        continue;

                    if (!m_Rules.TryGetValue(sel, out var existing))
                    {
                        existing = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        m_Rules[sel] = existing;
                    }

                    foreach (var kv in declarations)
                    {
                        existing[kv.Key] = kv.Value;
                    }
                }
            }
        }

        public bool TryGetRule(string selector, out Dictionary<string, string> properties)
        {
            return m_Rules.TryGetValue(selector, out properties);
        }

        public static Dictionary<string, string> ParseDeclarations(string declarationText)
        {
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(declarationText))
                return dict;

            int pos = 0;
            int len = declarationText.Length;
            while (pos < len)
            {
                int semi = declarationText.IndexOf(';', pos);
                int end = semi < 0 ? len : semi;
                int colon = declarationText.IndexOf(':', pos, end - pos);
                if (colon > pos)
                {
                    string key = declarationText.Substring(pos, colon - pos).Trim();
                    string val = declarationText.Substring(colon + 1, end - colon - 1).Trim();
                    if (key.Length > 0 && val.Length > 0)
                    {
                        dict[key] = val;
                    }
                }
                pos = end + 1;
            }
            return dict;
        }

        private static string StripComments(string text)
        {
            int start = text.IndexOf("/*", StringComparison.Ordinal);
            if (start < 0)
                return text;

            var sb = new System.Text.StringBuilder(text.Length);
            int pos = 0;
            while (pos < text.Length)
            {
                int open = text.IndexOf("/*", pos, StringComparison.Ordinal);
                if (open < 0)
                {
                    sb.Append(text, pos, text.Length - pos);
                    break;
                }
                sb.Append(text, pos, open - pos);
                int close = text.IndexOf("*/", open + 2, StringComparison.Ordinal);
                if (close < 0)
                    break;
                pos = close + 2;
            }
            return sb.ToString();
        }
    }
}
