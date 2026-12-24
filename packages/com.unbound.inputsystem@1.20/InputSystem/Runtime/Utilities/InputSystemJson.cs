// Clean-room lightweight, fast JSON parser and serializer for Input System assets & descriptions.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace UnityEngine.InputSystem
{
    internal static class InputSystemJson
    {
        internal static Dictionary<string, object> ParseObject(string json)
        {
            if (string.IsNullOrEmpty(json))
                return null;
            int idx = 0;
            SkipWhitespace(json, ref idx);
            if (idx >= json.Length || json[idx] != '{')
                return null;
            return ReadObject(json, ref idx);
        }

        private static void SkipWhitespace(string s, ref int i)
        {
            int len = s.Length;
            while (i < len)
            {
                char c = s[i];
                if (c == ' ' || c == '\t' || c == '\r' || c == '\n') i++;
                else break;
            }
        }

        private static object ReadValue(string s, ref int i)
        {
            SkipWhitespace(s, ref i);
            if (i >= s.Length) return null;
            char c = s[i];
            if (c == '"') return ReadString(s, ref i);
            if (c == '{') return ReadObject(s, ref i);
            if (c == '[') return ReadArray(s, ref i);
            if (c == 't' && i + 3 < s.Length && s[i + 1] == 'r' && s[i + 2] == 'u' && s[i + 3] == 'e') { i += 4; return true; }
            if (c == 'f' && i + 4 < s.Length && s[i + 1] == 'a' && s[i + 2] == 'l' && s[i + 3] == 's' && s[i + 4] == 'e') { i += 5; return false; }
            if (c == 'n' && i + 3 < s.Length && s[i + 1] == 'u' && s[i + 2] == 'l' && s[i + 3] == 'l') { i += 4; return null; }
            return ReadNumber(s, ref i);
        }

        private static Dictionary<string, object> ReadObject(string s, ref int i)
        {
            var dict = new Dictionary<string, object>(8, StringComparer.Ordinal);
            i++; // skip '{'
            SkipWhitespace(s, ref i);
            if (i < s.Length && s[i] == '}') { i++; return dict; }
            while (i < s.Length)
            {
                SkipWhitespace(s, ref i);
                if (i >= s.Length || s[i] != '"') break;
                string key = ReadString(s, ref i);
                SkipWhitespace(s, ref i);
                if (i < s.Length && s[i] == ':') i++;
                object val = ReadValue(s, ref i);
                dict[key] = val;
                SkipWhitespace(s, ref i);
                if (i < s.Length && s[i] == ',') { i++; continue; }
                if (i < s.Length && s[i] == '}') { i++; break; }
                break;
            }
            return dict;
        }

        private static List<object> ReadArray(string s, ref int i)
        {
            var list = new List<object>(4);
            i++; // skip '['
            SkipWhitespace(s, ref i);
            if (i < s.Length && s[i] == ']') { i++; return list; }
            while (i < s.Length)
            {
                list.Add(ReadValue(s, ref i));
                SkipWhitespace(s, ref i);
                if (i < s.Length && s[i] == ',') { i++; continue; }
                if (i < s.Length && s[i] == ']') { i++; break; }
                break;
            }
            return list;
        }

        private static string ReadString(string s, ref int i)
        {
            i++; // skip opening '"'
            int start = i;
            int len = s.Length;
            // Fast path: no escapes
            while (i < len)
            {
                char c = s[i];
                if (c == '"')
                {
                    string res = s.Substring(start, i - start);
                    i++;
                    return res;
                }
                if (c == '\\')
                    break;
                i++;
            }

            var sb = new StringBuilder(Math.Max(16, (i - start) + 16));
            if (i > start)
                sb.Append(s, start, i - start);
            while (i < len)
            {
                char c = s[i++];
                if (c == '"')
                    return sb.ToString();
                if (c == '\\' && i < len)
                {
                    char esc = s[i++];
                    switch (esc)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u':
                            if (i + 4 <= len && int.TryParse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int code))
                            {
                                sb.Append((char)code);
                                i += 4;
                            }
                            break;
                        default: sb.Append(esc); break;
                    }
                }
                else
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        private static object ReadNumber(string s, ref int i)
        {
            int start = i;
            bool isFloat = false;
            int len = s.Length;
            while (i < len)
            {
                char c = s[i];
                if ((c >= '0' && c <= '9') || c == '-' || c == '+') { i++; }
                else if (c == '.' || c == 'e' || c == 'E') { isFloat = true; i++; }
                else break;
            }
            string num = s.Substring(start, i - start);
            if (!isFloat && long.TryParse(num, NumberStyles.Integer, CultureInfo.InvariantCulture, out long l))
                return l;
            if (double.TryParse(num, NumberStyles.Float, CultureInfo.InvariantCulture, out double d))
                return d;
            return 0L;
        }

        internal static string GetString(Dictionary<string, object> obj, string key, string fallback = "")
        {
            if (obj != null && obj.TryGetValue(key, out var v) && v is string s)
                return s;
            return fallback;
        }

        internal static bool GetBool(Dictionary<string, object> obj, string key, bool fallback = false)
        {
            if (obj != null && obj.TryGetValue(key, out var v) && v is bool b)
                return b;
            return fallback;
        }

        internal static int GetInt(Dictionary<string, object> obj, string key, int fallback = 0)
        {
            if (obj != null && obj.TryGetValue(key, out var v))
            {
                if (v is long l) return (int)l;
                if (v is double d) return (int)d;
                if (v is int iv) return iv;
            }
            return fallback;
        }

        internal static List<object> GetArray(Dictionary<string, object> obj, string key)
        {
            if (obj != null && obj.TryGetValue(key, out var v) && v is List<object> list)
                return list;
            return null;
        }

        internal static void AppendEscapedString(StringBuilder sb, string value)
        {
            sb.Append('"');
            if (!string.IsNullOrEmpty(value))
            {
                for (int i = 0; i < value.Length; i++)
                {
                    char c = value[i];
                    switch (c)
                    {
                        case '"': sb.Append("\\\""); break;
                        case '\\': sb.Append("\\\\"); break;
                        case '\n': sb.Append("\\n"); break;
                        case '\r': sb.Append("\\r"); break;
                        case '\t': sb.Append("\\t"); break;
                        default: sb.Append(c); break;
                    }
                }
            }
            sb.Append('"');
        }
    }
}
