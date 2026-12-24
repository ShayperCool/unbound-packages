// Clean-room Unbound implementation of Purchasing.Common (MIT License)

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace UnityEngine.Purchasing
{
    public interface INativeStore
    {
        void RetrieveProducts(string json);
        void Purchase(string productJSON, string developerPayload);
        void FinishTransaction(string productJSON, string transactionID);
    }

    public class MiniJson
    {
        public MiniJson() { }

        public static string JsonEncode(object json)
        {
            return MiniJSON.Json.Serialize(json);
        }

        public static object JsonDecode(string json)
        {
            return MiniJSON.Json.Deserialize(json);
        }
    }
}

namespace UnityEngine.Purchasing.MiniJSON
{
    public static class Json
    {
        public static object Deserialize(string json)
        {
            if (string.IsNullOrEmpty(json))
                return null;
            return Parser.Parse(json);
        }

        public static string Serialize(object obj)
        {
            return Serializer.Serialize(obj);
        }

        private sealed class Parser : IDisposable
        {
            private const string WordBreak = "{}[],:\"";
            private StringReader m_Json;

            private Parser(string jsonString)
            {
                m_Json = new StringReader(jsonString);
            }

            public static object Parse(string jsonString)
            {
                using (var instance = new Parser(jsonString))
                {
                    return instance.ParseValue();
                }
            }

            public void Dispose()
            {
                m_Json?.Dispose();
                m_Json = null;
            }

            private enum Token
            {
                None,
                CurlyOpen,
                CurlyClose,
                SquaredOpen,
                SquaredClose,
                Colon,
                Comma,
                String,
                Number,
                True,
                False,
                Null
            }

            private Dictionary<string, object> ParseObject()
            {
                var table = new Dictionary<string, object>();
                m_Json.Read();

                while (true)
                {
                    Token nextToken = NextToken;
                    switch (nextToken)
                    {
                        case Token.None:
                            return null;
                        case Token.Comma:
                            continue;
                        case Token.CurlyClose:
                            return table;
                        case Token.String:
                            string name = ParseString();
                            if (name == null)
                                return null;
                            if (NextToken != Token.Colon)
                                return null;
                            m_Json.Read();
                            table[name] = ParseValue();
                            break;
                        default:
                            return null;
                    }
                }
            }

            private List<object> ParseArray()
            {
                var array = new List<object>();
                m_Json.Read();

                bool parsing = true;
                while (parsing)
                {
                    Token nextToken = NextToken;
                    switch (nextToken)
                    {
                        case Token.None:
                            return null;
                        case Token.Comma:
                            continue;
                        case Token.SquaredClose:
                            parsing = false;
                            break;
                        default:
                            array.Add(ParseByToken(nextToken));
                            break;
                    }
                }

                return array;
            }

            private object ParseValue()
            {
                return ParseByToken(NextToken);
            }

            private object ParseByToken(Token token)
            {
                switch (token)
                {
                    case Token.String: return ParseString();
                    case Token.Number: return ParseNumber();
                    case Token.CurlyOpen: return ParseObject();
                    case Token.SquaredOpen: return ParseArray();
                    case Token.True: return true;
                    case Token.False: return false;
                    case Token.Null: return null;
                    default: return null;
                }
            }

            private string ParseString()
            {
                var s = new StringBuilder();
                m_Json.Read();

                bool parsing = true;
                while (parsing)
                {
                    if (m_Json.Peek() == -1)
                        break;

                    char c = NextChar;
                    switch (c)
                    {
                        case '"':
                            parsing = false;
                            break;
                        case '\\':
                            if (m_Json.Peek() == -1)
                            {
                                parsing = false;
                                break;
                            }
                            c = NextChar;
                            switch (c)
                            {
                                case '"':
                                case '\\':
                                case '/':
                                    s.Append(c);
                                    break;
                                case 'b':
                                    s.Append('\b');
                                    break;
                                case 'f':
                                    s.Append('\f');
                                    break;
                                case 'n':
                                    s.Append('\n');
                                    break;
                                case 'r':
                                    s.Append('\r');
                                    break;
                                case 't':
                                    s.Append('\t');
                                    break;
                                case 'u':
                                    var hex = new char[4];
                                    bool ok = true;
                                    for (int i = 0; i < 4; i++)
                                    {
                                        if (m_Json.Peek() == -1)
                                        {
                                            ok = false;
                                            parsing = false;
                                            break;
                                        }
                                        hex[i] = NextChar;
                                    }
                                    if (ok && ushort.TryParse(new string(hex), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ushort code))
                                        s.Append((char)code);
                                    break;
                            }
                            break;
                        default:
                            s.Append(c);
                            break;
                    }
                }

                return s.ToString();
            }

            private object ParseNumber()
            {
                string number = NextWord;
                if (number.IndexOf('.') == -1 && number.IndexOf('e') == -1 && number.IndexOf('E') == -1)
                {
                    if (long.TryParse(number, NumberStyles.Integer, CultureInfo.InvariantCulture, out long parsedInt))
                        return parsedInt;
                }
                if (double.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsedDouble))
                    return parsedDouble;
                return 0L;
            }

            private void EatWhitespace()
            {
                while (m_Json.Peek() != -1 && char.IsWhiteSpace(PeekChar))
                    m_Json.Read();
            }

            private char PeekChar => Convert.ToChar(m_Json.Peek());
            private char NextChar => Convert.ToChar(m_Json.Read());

            private string NextWord
            {
                get
                {
                    var word = new StringBuilder();
                    while (m_Json.Peek() != -1 && !IsWordBreak(PeekChar))
                        word.Append(NextChar);
                    return word.ToString();
                }
            }

            private static bool IsWordBreak(char c)
            {
                return char.IsWhiteSpace(c) || WordBreak.IndexOf(c) != -1;
            }

            private Token NextToken
            {
                get
                {
                    EatWhitespace();
                    if (m_Json.Peek() == -1)
                        return Token.None;

                    switch (PeekChar)
                    {
                        case '{': return Token.CurlyOpen;
                        case '}': m_Json.Read(); return Token.CurlyClose;
                        case '[': return Token.SquaredOpen;
                        case ']': m_Json.Read(); return Token.SquaredClose;
                        case ',': m_Json.Read(); return Token.Comma;
                        case '"': return Token.String;
                        case ':': return Token.Colon;
                        case '0':
                        case '1':
                        case '2':
                        case '3':
                        case '4':
                        case '5':
                        case '6':
                        case '7':
                        case '8':
                        case '9':
                        case '-':
                            return Token.Number;
                    }

                    switch (NextWord)
                    {
                        case "false": return Token.False;
                        case "true": return Token.True;
                        case "null": return Token.Null;
                    }

                    return Token.None;
                }
            }
        }

        private sealed class Serializer
        {
            private readonly StringBuilder m_Builder = new StringBuilder();

            public static string Serialize(object obj)
            {
                var instance = new Serializer();
                instance.SerializeValue(obj);
                return instance.m_Builder.ToString();
            }

            private void SerializeValue(object value)
            {
                if (value == null)
                {
                    m_Builder.Append("null");
                }
                else if (value is string asStr)
                {
                    SerializeString(asStr);
                }
                else if (value is bool asBool)
                {
                    m_Builder.Append(asBool ? "true" : "false");
                }
                else if (value is IDictionary asDict)
                {
                    SerializeObject(asDict);
                }
                else if (value is IList asList)
                {
                    SerializeArray(asList);
                }
                else if (value is char asChar)
                {
                    SerializeString(asChar.ToString());
                }
                else
                {
                    SerializeOther(value);
                }
            }

            private void SerializeObject(IDictionary obj)
            {
                bool first = true;
                m_Builder.Append('{');
                foreach (object key in obj.Keys)
                {
                    if (!first)
                        m_Builder.Append(',');
                    SerializeString(key.ToString());
                    m_Builder.Append(':');
                    SerializeValue(obj[key]);
                    first = false;
                }
                m_Builder.Append('}');
            }

            private void SerializeArray(IList array)
            {
                m_Builder.Append('[');
                bool first = true;
                for (int i = 0; i < array.Count; i++)
                {
                    if (!first)
                        m_Builder.Append(',');
                    SerializeValue(array[i]);
                    first = false;
                }
                m_Builder.Append(']');
            }

            private void SerializeString(string str)
            {
                m_Builder.Append('"');
                for (int i = 0; i < str.Length; i++)
                {
                    char c = str[i];
                    switch (c)
                    {
                        case '"': m_Builder.Append("\\\""); break;
                        case '\\': m_Builder.Append("\\\\"); break;
                        case '\b': m_Builder.Append("\\b"); break;
                        case '\f': m_Builder.Append("\\f"); break;
                        case '\n': m_Builder.Append("\\n"); break;
                        case '\r': m_Builder.Append("\\r"); break;
                        case '\t': m_Builder.Append("\\t"); break;
                        default:
                            int code = c;
                            if (code >= 32 && code <= 126)
                            {
                                m_Builder.Append(c);
                            }
                            else
                            {
                                m_Builder.Append("\\u");
                                m_Builder.Append(code.ToString("x4", CultureInfo.InvariantCulture));
                            }
                            break;
                    }
                }
                m_Builder.Append('"');
            }

            private void SerializeOther(object value)
            {
                if (value is float f)
                    m_Builder.Append(f.ToString("R", CultureInfo.InvariantCulture));
                else if (value is int || value is uint || value is long || value is sbyte || value is byte || value is short || value is ushort || value is ulong)
                    m_Builder.Append(Convert.ToString(value, CultureInfo.InvariantCulture));
                else if (value is double d)
                    m_Builder.Append(d.ToString("R", CultureInfo.InvariantCulture));
                else if (value is decimal dec)
                    m_Builder.Append(dec.ToString(CultureInfo.InvariantCulture));
                else
                    SerializeString(value.ToString());
            }
        }
    }

    public static class MiniJsonExtensions
    {
        public static Dictionary<string, object> GetHash(this Dictionary<string, object> dic, string key)
        {
            if (dic != null && key != null && dic.TryGetValue(key, out object val) && val is Dictionary<string, object> nested)
                return nested;
            return null;
        }

        public static T GetEnum<T>(this Dictionary<string, object> dic, string key)
        {
            if (dic != null && key != null && dic.TryGetValue(key, out object val) && val != null)
            {
                if (val is string s && Enum.IsDefined(typeof(T), s))
                    return (T)Enum.Parse(typeof(T), s);
                try
                {
                    return (T)Enum.ToObject(typeof(T), Convert.ToInt64(val, CultureInfo.InvariantCulture));
                }
                catch
                {
                    return default;
                }
            }
            return default;
        }

        public static string GetString(this Dictionary<string, object> dic, string key, string defaultValue = "")
        {
            if (dic != null && key != null && dic.TryGetValue(key, out object val) && val != null)
                return val.ToString();
            return defaultValue;
        }

        public static long GetLong(this Dictionary<string, object> dic, string key)
        {
            if (dic != null && key != null && dic.TryGetValue(key, out object val) && val != null)
            {
                if (val is long l) return l;
                if (val is int i) return i;
                if (val is double d) return (long)d;
                if (long.TryParse(val.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out long parsed))
                    return parsed;
            }
            return 0L;
        }

        public static List<string> GetStringList(this Dictionary<string, object> dic, string key)
        {
            if (dic != null && key != null && dic.TryGetValue(key, out object val) && val is List<object> list)
            {
                var result = new List<string>(list.Count);
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i] != null)
                        result.Add(list[i].ToString());
                }
                return result;
            }
            return null;
        }

        public static bool GetBool(this Dictionary<string, object> dic, string key)
        {
            if (dic != null && key != null && dic.TryGetValue(key, out object val) && val != null)
            {
                if (val is bool b) return b;
                if (bool.TryParse(val.ToString(), out bool parsed)) return parsed;
            }
            return false;
        }

        public static T Get<T>(this Dictionary<string, object> dic, string key)
        {
            if (dic != null && key != null && dic.TryGetValue(key, out object val) && val is T typed)
                return typed;
            return default;
        }

        public static string toJson(this Dictionary<string, object> obj)
        {
            return Json.Serialize(obj);
        }

        public static string toJson(this Dictionary<string, string> obj)
        {
            return Json.Serialize(obj);
        }

        public static string toJson(this string[] array)
        {
            return Json.Serialize(array);
        }

        public static List<object> ArrayListFromJson(this string json)
        {
            return Json.Deserialize(json) as List<object>;
        }

        public static Dictionary<string, object> HashtableFromJson(this string json)
        {
            return Json.Deserialize(json) as Dictionary<string, object>;
        }
    }
}
