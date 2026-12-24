using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace UnityEditor.ShaderGraph.CodeGen
{
    internal enum JsonKind
    {
        Null,
        Bool,
        Number,
        String,
        Array,
        Object,
    }

    internal sealed class JsonNode
    {
        public JsonKind Kind;
        public bool BoolValue;
        public double NumberValue;
        public string StringValue;
        public List<JsonNode> ArrayValue;
        public Dictionary<string, JsonNode> ObjectValue;

        public JsonNode this[string key]
        {
            get
            {
                if (Kind == JsonKind.Object && ObjectValue != null && ObjectValue.TryGetValue(key, out var val))
                    return val;
                return null;
            }
        }

        public string AsString(string fallback = "")
        {
            if (Kind == JsonKind.String) return StringValue ?? fallback;
            if (Kind == JsonKind.Number) return NumberValue.ToString(CultureInfo.InvariantCulture);
            if (Kind == JsonKind.Bool) return BoolValue ? "true" : "false";
            return fallback;
        }

        public float AsFloat(float fallback = 0f)
        {
            if (Kind == JsonKind.Number) return (float)NumberValue;
            if (Kind == JsonKind.Bool) return BoolValue ? 1f : 0f;
            if (Kind == JsonKind.String && float.TryParse(StringValue, NumberStyles.Float, CultureInfo.InvariantCulture, out float v))
                return v;
            if (Kind == JsonKind.Object && ObjectValue != null)
            {
                if (ObjectValue.ContainsKey("e00")) return this["e00"]?.AsFloat(fallback) ?? fallback;
                if (ObjectValue.ContainsKey("x")) return this["x"]?.AsFloat(fallback) ?? fallback;
                if (ObjectValue.ContainsKey("r")) return this["r"]?.AsFloat(fallback) ?? fallback;
            }
            return fallback;
        }

        public int AsInt(int fallback = 0)
        {
            if (Kind == JsonKind.Number) return (int)Math.Round(NumberValue);
            if (Kind == JsonKind.Bool) return BoolValue ? 1 : 0;
            if (Kind == JsonKind.String && int.TryParse(StringValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v))
                return v;
            return fallback;
        }

        public bool AsBool(bool fallback = false)
        {
            if (Kind == JsonKind.Bool) return BoolValue;
            if (Kind == JsonKind.Number) return Math.Abs(NumberValue) > 1e-6;
            if (Kind == JsonKind.String)
            {
                if (string.Equals(StringValue, "true", StringComparison.OrdinalIgnoreCase)) return true;
                if (string.Equals(StringValue, "false", StringComparison.OrdinalIgnoreCase)) return false;
            }
            return fallback;
        }

        public string GetRefId(string fieldName)
        {
            var child = this[fieldName];
            if (child == null) return string.Empty;
            if (child.Kind == JsonKind.String) return child.StringValue ?? string.Empty;
            if (child.Kind == JsonKind.Object)
            {
                var id = child["m_Id"];
                if (id != null) return id.AsString();
            }
            return string.Empty;
        }

        public Vector4 AsVector4(Vector4 fallback)
        {
            if (Kind != JsonKind.Object || ObjectValue == null) return fallback;
            if (ObjectValue.ContainsKey("e00"))
            {
                return new Vector4(
                    this["e00"]?.AsFloat(fallback.x) ?? fallback.x,
                    this["e01"]?.AsFloat(fallback.y) ?? fallback.y,
                    this["e02"]?.AsFloat(fallback.z) ?? fallback.z,
                    this["e03"]?.AsFloat(fallback.w) ?? fallback.w);
            }
            if (ObjectValue.ContainsKey("r") || ObjectValue.ContainsKey("g") || ObjectValue.ContainsKey("b"))
            {
                return new Vector4(
                    this["r"]?.AsFloat(fallback.x) ?? fallback.x,
                    this["g"]?.AsFloat(fallback.y) ?? fallback.y,
                    this["b"]?.AsFloat(fallback.z) ?? fallback.z,
                    this["a"]?.AsFloat(fallback.w) ?? fallback.w);
            }
            return new Vector4(
                this["x"]?.AsFloat(fallback.x) ?? fallback.x,
                this["y"]?.AsFloat(fallback.y) ?? fallback.y,
                this["z"]?.AsFloat(fallback.z) ?? fallback.z,
                this["w"]?.AsFloat(fallback.w) ?? fallback.w);
        }
    }

    internal static class MiniJsonParser
    {
        public static List<JsonNode> ParseMultiJson(string text)
        {
            var results = new List<JsonNode>();
            if (string.IsNullOrEmpty(text))
                return results;

            int pos = 0;
            int len = text.Length;
            while (pos < len)
            {
                SkipWhitespace(text, ref pos, len);
                if (pos >= len)
                    break;
                if (text[pos] != '{')
                    break;
                var obj = ParseValue(text, ref pos, len, 0);
                if (obj == null || obj.Kind != JsonKind.Object)
                    break;
                results.Add(obj);
            }
            return results;
        }

        public static JsonNode ParseSingle(string text)
        {
            if (string.IsNullOrEmpty(text))
                return null;
            int pos = 0;
            int len = text.Length;
            SkipWhitespace(text, ref pos, len);
            if (pos >= len)
                return null;
            return ParseValue(text, ref pos, len, 0);
        }

        private static void SkipWhitespace(string s, ref int pos, int len)
        {
            while (pos < len)
            {
                char c = s[pos];
                if (c == ' ' || c == '\t' || c == '\r' || c == '\n' || c == '\uFEFF')
                    pos++;
                else
                    break;
            }
        }

        private static JsonNode ParseValue(string s, ref int pos, int len, int depth)
        {
            if (depth > 64)
                return null;
            SkipWhitespace(s, ref pos, len);
            if (pos >= len)
                return null;

            char c = s[pos];
            if (c == '{') return ParseObject(s, ref pos, len, depth + 1);
            if (c == '[') return ParseArray(s, ref pos, len, depth + 1);
            if (c == '"') return new JsonNode { Kind = JsonKind.String, StringValue = ParseString(s, ref pos, len) };
            if (c == 't' && pos + 4 <= len && string.CompareOrdinal(s, pos, "true", 0, 4) == 0)
            {
                pos += 4;
                return new JsonNode { Kind = JsonKind.Bool, BoolValue = true };
            }
            if (c == 'f' && pos + 5 <= len && string.CompareOrdinal(s, pos, "false", 0, 5) == 0)
            {
                pos += 5;
                return new JsonNode { Kind = JsonKind.Bool, BoolValue = false };
            }
            if (c == 'n' && pos + 4 <= len && string.CompareOrdinal(s, pos, "null", 0, 4) == 0)
            {
                pos += 4;
                return new JsonNode { Kind = JsonKind.Null };
            }
            if (c == '-' || (c >= '0' && c <= '9') || c == '+')
                return ParseNumber(s, ref pos, len);
            return null;
        }

        private static JsonNode ParseObject(string s, ref int pos, int len, int depth)
        {
            pos++; // '{'
            var dict = new Dictionary<string, JsonNode>(StringComparer.Ordinal);
            SkipWhitespace(s, ref pos, len);
            if (pos < len && s[pos] == '}')
            {
                pos++;
                return new JsonNode { Kind = JsonKind.Object, ObjectValue = dict };
            }

            while (pos < len)
            {
                SkipWhitespace(s, ref pos, len);
                if (pos >= len || s[pos] != '"')
                    break;
                string key = ParseString(s, ref pos, len);
                SkipWhitespace(s, ref pos, len);
                if (pos >= len || s[pos] != ':')
                    break;
                pos++;
                var val = ParseValue(s, ref pos, len, depth);
                if (val == null)
                    break;
                dict[key] = val;
                SkipWhitespace(s, ref pos, len);
                if (pos < len && s[pos] == ',')
                {
                    pos++;
                    continue;
                }
                if (pos < len && s[pos] == '}')
                {
                    pos++;
                    break;
                }
                break;
            }

            return new JsonNode { Kind = JsonKind.Object, ObjectValue = dict };
        }

        private static JsonNode ParseArray(string s, ref int pos, int len, int depth)
        {
            pos++; // '['
            var list = new List<JsonNode>();
            SkipWhitespace(s, ref pos, len);
            if (pos < len && s[pos] == ']')
            {
                pos++;
                return new JsonNode { Kind = JsonKind.Array, ArrayValue = list };
            }

            while (pos < len)
            {
                var val = ParseValue(s, ref pos, len, depth);
                if (val == null)
                    break;
                list.Add(val);
                SkipWhitespace(s, ref pos, len);
                if (pos < len && s[pos] == ',')
                {
                    pos++;
                    continue;
                }
                if (pos < len && s[pos] == ']')
                {
                    pos++;
                    break;
                }
                break;
            }

            return new JsonNode { Kind = JsonKind.Array, ArrayValue = list };
        }

        private static string ParseString(string s, ref int pos, int len)
        {
            pos++; // '"'
            int start = pos;
            bool hasEscape = false;
            while (pos < len)
            {
                char c = s[pos];
                if (c == '\\')
                {
                    hasEscape = true;
                    pos += 2;
                    continue;
                }
                if (c == '"')
                {
                    string raw = !hasEscape ? s.Substring(start, pos - start) : UnescapeString(s, start, pos);
                    pos++;
                    return raw;
                }
                pos++;
            }
            return string.Empty;
        }

        private static string UnescapeString(string s, int start, int end)
        {
            var sb = new StringBuilder(end - start);
            for (int i = start; i < end; i++)
            {
                char c = s[i];
                if (c == '\\' && i + 1 < end)
                {
                    i++;
                    char esc = s[i];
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
                            if (i + 4 < end && int.TryParse(s.Substring(i + 1, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int code))
                            {
                                sb.Append((char)code);
                                i += 4;
                            }
                            break;
                        default:
                            sb.Append(esc);
                            break;
                    }
                }
                else
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        private static JsonNode ParseNumber(string s, ref int pos, int len)
        {
            int start = pos;
            if (pos < len && (s[pos] == '-' || s[pos] == '+')) pos++;
            while (pos < len)
            {
                char c = s[pos];
                if ((c >= '0' && c <= '9') || c == '.' || c == 'e' || c == 'E' || c == '+' || c == '-')
                    pos++;
                else
                    break;
            }
            string numStr = s.Substring(start, pos - start);
            double.TryParse(numStr, NumberStyles.Float, CultureInfo.InvariantCulture, out double d);
            return new JsonNode { Kind = JsonKind.Number, NumberValue = d };
        }
    }

    internal enum ValueKind
    {
        Float1 = 1,
        Float2 = 2,
        Float3 = 3,
        Float4 = 4,
        Bool = 5,
        Matrix2 = 6,
        Matrix3 = 7,
        Matrix4 = 8,
        Texture2D = 9,
        Texture2DArray = 10,
        Texture3D = 11,
        Cubemap = 12,
        SamplerState = 13,
        Gradient = 14,
        Dynamic = 15,
    }

    internal enum TargetPipelineKind
    {
        Generic = 0,
        Universal = 1,
        BuiltIn = 2,
        Canvas = 3,
        Fullscreen = 4,
        VFX = 5,
        HDRP = 6,
    }

    internal enum SubTargetKind
    {
        Lit = 0,
        Unlit = 1,
        SpriteLit = 2,
        SpriteCustomLit = 3,
        SpriteUnlit = 4,
        Decal = 5,
        Fullscreen = 6,
        Canvas = 7,
        SixWay = 8,
    }

    internal sealed class ParsedTarget
    {
        public string ObjectId;
        public string TypeName;
        public string SubTargetTypeName;
        public TargetPipelineKind PipelineKind = TargetPipelineKind.Generic;
        public SubTargetKind SubTargetKind = SubTargetKind.Lit;
        public int SurfaceType;          // 0 = Opaque, 1 = Transparent
        public int BlendMode;            // 0 = Alpha, 1 = Premultiply, 2 = Additive, 3 = Multiply
        public int RenderFace = 2;       // 0 = Both, 1 = Back, 2 = Front
        public bool AlphaClip;
        public int ZWriteControl;        // 0 = Auto, 1 = ForceEnabled, 2 = ForceDisabled
        public int ZTestMode = 4;        // 4 = LEqual
        public bool ReceiveShadows = true;
        public bool CastShadows = true;
        public int WorkflowMode = 1;     // 0 = Specular, 1 = Metallic
        public int NormalDropOffSpace;   // 0 = Tangent, 1 = Object, 2 = World
        public int FragmentNormalSpace;  // 0 = Tangent, 1 = Object, 2 = World
        public bool ClearCoat;
        public int SortPriority;
        public int QueueOffset;
        public bool AllowMaterialOverride;
        public bool DisableTint;
        public bool SupportVFX;
        public bool SupportsLODCrossFade;
        public int AdditionalMotionVectorMode; // 0 = None, 1 = TimeBased, 2 = Custom
        public int FullscreenBlendMode;  // 0=Disabled, 1=Alpha, 2=Premultiply, 3=Additive, 4=Multiply, 5=Custom
        public bool FullscreenDepthWrite;

        public bool CanSupportVFX()
        {
            if (PipelineKind == TargetPipelineKind.VFX)
                return true;
            if (PipelineKind != TargetPipelineKind.Universal)
                return false;
            switch (SubTargetKind)
            {
                case SubTargetKind.Unlit:
                case SubTargetKind.SixWay:
                case SubTargetKind.Lit:
                case SubTargetKind.SpriteLit:
                case SubTargetKind.SpriteUnlit:
                case SubTargetKind.SpriteCustomLit:
                    return true;
                default:
                    return false;
            }
        }

        public bool SupportsVFX()
        {
            if (PipelineKind == TargetPipelineKind.VFX)
                return true;
            return CanSupportVFX() && SupportVFX;
        }
    }

    internal sealed class ParsedProperty
    {
        public string ObjectId;
        public string Guid;
        public string TypeName;
        public string DisplayName;
        public string ReferenceName;
        public ValueKind Kind;
        public bool Hidden;
        public bool GeneratePropertyBlock = true;
        public bool IsHdrColor;
        public int FloatType;       // 0 = Default, 1 = Slider, 2 = Integer, 3 = Enum
        public Vector2 RangeValues = new Vector2(0f, 1f);
        public float FloatValue;
        public bool BoolValue;
        public Color ColorValue = Color.white;
        public Vector4 VectorValue = Vector4.zero;
        public int DefaultTexType;  // 0 = White, 1 = Black, 2 = Grey, 3 = Bump, 4 = LinearGrey, 5 = Red
        public string DefaultTexGuid;
        public JsonNode GradientRaw;
    }

    internal sealed class ParsedKeyword
    {
        public string ObjectId;
        public string DisplayName;
        public string ReferenceName;
        public int KeywordType;       // 0 = Boolean, 1 = Enum
        public int KeywordDefinition; // 0 = ShaderFeature, 1 = MultiCompile, 2 = Predefined
        public int KeywordScope;      // 0 = Local, 1 = Global
        public int KeywordStages;     // 1 = Vertex, 2 = Fragment, 3 = All
        public int DefaultValue;
        public bool GeneratePropertyBlock = true;
        public readonly List<(int id, string displayName, string referenceName)> Entries = new List<(int, string, string)>();
    }

    internal sealed class ParsedDropdown
    {
        public string ObjectId;
        public string DisplayName;
        public string ReferenceName;
        public int DefaultValue;
        public readonly List<(int id, string displayName)> Entries = new List<(int, string)>();
    }

    internal sealed class ParsedSlot
    {
        public string ObjectId;
        public string TypeName;
        public int Id;
        public string DisplayName;
        public string ShaderOutputName;
        public int SlotType; // 0 = Input, 1 = Output
        public ValueKind Kind;
        public ValueKind DefaultValueKind = ValueKind.Float1;
        public bool HasExplicitValue;
        public Vector4 DefaultVector;
        public float DefaultFloat;
        public bool DefaultBool;
        public int Space;            // CoordinateSpace: 0=Object, 1=View, 2=World, 3=Tangent, 4=AbsoluteWorld
        public int Channel;          // UVChannel: 0..3
        public int ScreenSpaceType;  // 0=Default, 1=Raw, 2=Center, 3=Tiled, 4=Pixel
        public string TextureGuid;
        public int DefaultTexType;
        public JsonNode Raw;
    }

    internal sealed class ParsedNode
    {
        public string ObjectId;
        public string TypeName;
        public string ShortTypeName;
        public string Name;
        public string SerializedDescriptor; // for BlockNode: "VertexDescription.Position", "SurfaceDescription.BaseColor", etc.
        public string PropertyRefId;
        public string KeywordRefId;
        public string DropdownRefId;
        public readonly List<ParsedSlot> Slots = new List<ParsedSlot>();
        public readonly Dictionary<int, ParsedSlot> SlotsById = new Dictionary<int, ParsedSlot>();
        public JsonNode Raw;
    }

    internal sealed class ParsedEdge
    {
        public string OutNodeId;
        public int OutSlotId;
        public string InNodeId;
        public int InSlotId;
    }

    internal sealed class ParsedGraph
    {
        public string MenuPath = "Shader Graphs";
        public bool IsValid;
        public bool IsSubGraph;
        public string OutputNodeId;
        public string ActiveOutputNodeId;
        public readonly List<ParsedTarget> Targets = new List<ParsedTarget>();
        public readonly List<ParsedProperty> Properties = new List<ParsedProperty>();
        public readonly Dictionary<string, ParsedProperty> PropertiesById = new Dictionary<string, ParsedProperty>(StringComparer.Ordinal);
        public readonly Dictionary<string, ParsedProperty> PropertiesByRef = new Dictionary<string, ParsedProperty>(StringComparer.Ordinal);
        public readonly List<ParsedKeyword> Keywords = new List<ParsedKeyword>();
        public readonly Dictionary<string, ParsedKeyword> KeywordsById = new Dictionary<string, ParsedKeyword>(StringComparer.Ordinal);
        public readonly List<ParsedDropdown> Dropdowns = new List<ParsedDropdown>();
        public readonly Dictionary<string, ParsedDropdown> DropdownsById = new Dictionary<string, ParsedDropdown>(StringComparer.Ordinal);
        public readonly Dictionary<string, ParsedNode> NodesById = new Dictionary<string, ParsedNode>(StringComparer.Ordinal);
        public readonly List<ParsedNode> VertexBlocks = new List<ParsedNode>();
        public readonly List<ParsedNode> FragmentBlocks = new List<ParsedNode>();
        public readonly List<ParsedEdge> Edges = new List<ParsedEdge>();
        // Key: (inNodeId, inSlotId) -> (outNodeId, outSlotId)
        public readonly Dictionary<(string, int), (string outNodeId, int outSlotId)> IncomingEdges = new Dictionary<(string, int), (string, int)>();
        public readonly Dictionary<string, JsonNode> RawObjectsById = new Dictionary<string, JsonNode>(StringComparer.Ordinal);

        public static ParsedGraph Parse(string rawText)
        {
            var graph = new ParsedGraph();
            var objects = MiniJsonParser.ParseMultiJson(rawText);
            if (objects.Count == 0)
                return graph;

            JsonNode root = null;
            for (int i = 0; i < objects.Count; i++)
            {
                var obj = objects[i];
                string oid = obj["m_ObjectId"]?.AsString() ?? string.Empty;
                if (!string.IsNullOrEmpty(oid))
                    graph.RawObjectsById[oid] = obj;

                string typeName = obj["m_Type"]?.AsString() ?? string.Empty;
                if (root == null && (typeName == "UnityEditor.ShaderGraph.GraphData" || typeName == "UnityEditor.ShaderGraph.MaterialGraph"))
                    root = obj;
            }

            if (root == null)
            {
                // Accept first object if it has m_Type
                if (!string.IsNullOrEmpty(objects[0]["m_Type"]?.AsString()))
                {
                    root = objects[0];
                }
                else if (objects[0]["m_SerializableNodes"] != null ||
                         objects[0]["m_SerializedProperties"] != null ||
                         objects[0]["m_SerializableEdges"] != null)
                {
                    ParseLegacyGraph(graph, objects[0]);
                    return graph;
                }
                else
                {
                    return graph;
                }
            }

            graph.IsValid = true;
            string path = root["m_Path"]?.AsString() ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(path))
                graph.MenuPath = path.Trim('/');

            graph.OutputNodeId = root.GetRefId("m_OutputNode");
            graph.IsSubGraph = !string.IsNullOrEmpty(graph.OutputNodeId);

            // 1. Parse slots by ObjectId first
            var slotsById = new Dictionary<string, ParsedSlot>(StringComparer.Ordinal);
            for (int i = 0; i < objects.Count; i++)
            {
                var obj = objects[i];
                string typeName = obj["m_Type"]?.AsString() ?? string.Empty;
                if (typeName.EndsWith("MaterialSlot", StringComparison.Ordinal))
                {
                    var slot = ParseSlot(obj, typeName);
                    if (!string.IsNullOrEmpty(slot.ObjectId))
                        slotsById[slot.ObjectId] = slot;
                }
            }

            // 2. Parse Properties (preserving root m_Properties order when available)
            var propIds = new List<string>();
            var seenPropIds = new HashSet<string>(StringComparer.Ordinal);
            var rootProps = root["m_Properties"]?.ArrayValue;
            if (rootProps != null)
            {
                for (int i = 0; i < rootProps.Count; i++)
                {
                    string id = rootProps[i]?["m_Id"]?.AsString() ?? string.Empty;
                    if (!string.IsNullOrEmpty(id) && seenPropIds.Add(id))
                        propIds.Add(id);
                }
            }
            for (int i = 0; i < objects.Count; i++)
            {
                var obj = objects[i];
                string typeName = obj["m_Type"]?.AsString() ?? string.Empty;
                string oid = obj["m_ObjectId"]?.AsString() ?? string.Empty;
                if (typeName.EndsWith("ShaderProperty", StringComparison.Ordinal) && !string.IsNullOrEmpty(oid) && seenPropIds.Add(oid))
                    propIds.Add(oid);
            }
            for (int i = 0; i < propIds.Count; i++)
            {
                if (!graph.RawObjectsById.TryGetValue(propIds[i], out var obj))
                    continue;
                string typeName = obj["m_Type"]?.AsString() ?? string.Empty;
                var pp = ParseProperty(obj, typeName);
                graph.Properties.Add(pp);
                if (!string.IsNullOrEmpty(pp.ObjectId))
                    graph.PropertiesById[pp.ObjectId] = pp;
                if (!string.IsNullOrEmpty(pp.ReferenceName) && !graph.PropertiesByRef.ContainsKey(pp.ReferenceName))
                    graph.PropertiesByRef[pp.ReferenceName] = pp;
            }

            // 3. Parse Keywords
            var kwIds = new List<string>();
            var seenKwIds = new HashSet<string>(StringComparer.Ordinal);
            var rootKws = root["m_Keywords"]?.ArrayValue;
            if (rootKws != null)
            {
                for (int i = 0; i < rootKws.Count; i++)
                {
                    string id = rootKws[i]?["m_Id"]?.AsString() ?? string.Empty;
                    if (!string.IsNullOrEmpty(id) && seenKwIds.Add(id))
                        kwIds.Add(id);
                }
            }
            for (int i = 0; i < objects.Count; i++)
            {
                var obj = objects[i];
                string typeName = obj["m_Type"]?.AsString() ?? string.Empty;
                string oid = obj["m_ObjectId"]?.AsString() ?? string.Empty;
                if (typeName.EndsWith("ShaderKeyword", StringComparison.Ordinal) && !string.IsNullOrEmpty(oid) && seenKwIds.Add(oid))
                    kwIds.Add(oid);
            }
            for (int i = 0; i < kwIds.Count; i++)
            {
                if (!graph.RawObjectsById.TryGetValue(kwIds[i], out var obj))
                    continue;
                var kw = ParseKeyword(obj);
                graph.Keywords.Add(kw);
                if (!string.IsNullOrEmpty(kw.ObjectId))
                    graph.KeywordsById[kw.ObjectId] = kw;
            }

            // 4. Parse Dropdowns
            for (int i = 0; i < objects.Count; i++)
            {
                var obj = objects[i];
                string typeName = obj["m_Type"]?.AsString() ?? string.Empty;
                if (typeName.EndsWith("ShaderDropdown", StringComparison.Ordinal))
                {
                    var dd = ParseDropdown(obj);
                    graph.Dropdowns.Add(dd);
                    if (!string.IsNullOrEmpty(dd.ObjectId))
                        graph.DropdownsById[dd.ObjectId] = dd;
                }
            }

            // 5. Parse Nodes (use root m_Nodes set so nodes whose C# type does not end with "Node",
            //    such as UnityEditor.ShaderGraph.SampleGradient, are always included)
            var declaredNodeIds = new HashSet<string>(StringComparer.Ordinal);
            var rootNodesArr = root["m_Nodes"]?.ArrayValue;
            if (rootNodesArr != null)
            {
                for (int i = 0; i < rootNodesArr.Count; i++)
                {
                    string nid = rootNodesArr[i]?["m_Id"]?.AsString() ?? string.Empty;
                    if (!string.IsNullOrEmpty(nid))
                        declaredNodeIds.Add(nid);
                }
            }

            for (int i = 0; i < objects.Count; i++)
            {
                var obj = objects[i];
                string typeName = obj["m_Type"]?.AsString() ?? string.Empty;
                if (string.IsNullOrEmpty(typeName))
                    continue;
                string oid = obj["m_ObjectId"]?.AsString() ?? string.Empty;
                if ((!string.IsNullOrEmpty(oid) && declaredNodeIds.Contains(oid)) ||
                    typeName.EndsWith("Node", StringComparison.Ordinal) ||
                    typeName.EndsWith("RedirectNodeData", StringComparison.Ordinal))
                {
                    var node = ParseNode(obj, typeName, slotsById);
                    if (!string.IsNullOrEmpty(node.ObjectId))
                        graph.NodesById[node.ObjectId] = node;
                }
            }

            // 6. Parse VertexContext / FragmentContext Blocks
            CollectBlocks(root["m_VertexContext"], graph.NodesById, graph.VertexBlocks);
            CollectBlocks(root["m_FragmentContext"], graph.NodesById, graph.FragmentBlocks);

            // Fallback: if no context blocks were wired in root, scan BlockNodes directly
            if (graph.VertexBlocks.Count == 0 && graph.FragmentBlocks.Count == 0)
            {
                foreach (var kv in graph.NodesById)
                {
                    var node = kv.Value;
                    if (node.ShortTypeName == "BlockNode" && !string.IsNullOrEmpty(node.SerializedDescriptor))
                    {
                        if (node.SerializedDescriptor.StartsWith("VertexDescription.", StringComparison.Ordinal))
                            graph.VertexBlocks.Add(node);
                        else if (node.SerializedDescriptor.StartsWith("SurfaceDescription.", StringComparison.Ordinal))
                            graph.FragmentBlocks.Add(node);
                    }
                }
            }

            // 7. Parse Edges
            var edgesArr = root["m_Edges"]?.ArrayValue;
            if (edgesArr != null)
            {
                for (int i = 0; i < edgesArr.Count; i++)
                {
                    var e = edgesArr[i];
                    var outSlot = e?["m_OutputSlot"];
                    var inSlot = e?["m_InputSlot"];
                    if (outSlot == null || inSlot == null)
                        continue;
                    string outNodeId = outSlot.GetRefId("m_Node");
                    int outSlotId = outSlot["m_SlotId"]?.AsInt() ?? 0;
                    string inNodeId = inSlot.GetRefId("m_Node");
                    int inSlotId = inSlot["m_SlotId"]?.AsInt() ?? 0;
                    if (!string.IsNullOrEmpty(outNodeId) && !string.IsNullOrEmpty(inNodeId))
                    {
                        graph.Edges.Add(new ParsedEdge
                        {
                            OutNodeId = outNodeId,
                            OutSlotId = outSlotId,
                            InNodeId = inNodeId,
                            InSlotId = inSlotId,
                        });
                        graph.IncomingEdges[(inNodeId, inSlotId)] = (outNodeId, outSlotId);
                    }
                }
            }

            // 8. Parse Active Targets & SubTargets
            var targetIds = new List<string>();
            var seenTargets = new HashSet<string>(StringComparer.Ordinal);
            var activeTargets = root["m_ActiveTargets"]?.ArrayValue;
            if (activeTargets != null)
            {
                for (int i = 0; i < activeTargets.Count; i++)
                {
                    string id = activeTargets[i]?["m_Id"]?.AsString() ?? string.Empty;
                    if (!string.IsNullOrEmpty(id) && seenTargets.Add(id))
                        targetIds.Add(id);
                }
            }
            if (targetIds.Count == 0)
            {
                for (int i = 0; i < objects.Count; i++)
                {
                    var obj = objects[i];
                    string typeName = obj["m_Type"]?.AsString() ?? string.Empty;
                    string oid = obj["m_ObjectId"]?.AsString() ?? string.Empty;
                    if (typeName.EndsWith("Target", StringComparison.Ordinal) &&
                        !typeName.EndsWith("SubTarget", StringComparison.Ordinal) &&
                        !string.IsNullOrEmpty(oid) && seenTargets.Add(oid))
                    {
                        targetIds.Add(oid);
                    }
                }
            }

            for (int i = 0; i < targetIds.Count; i++)
            {
                if (!graph.RawObjectsById.TryGetValue(targetIds[i], out var tObj))
                    continue;
                var target = ParseTarget(tObj, graph.RawObjectsById);
                if (target != null)
                    graph.Targets.Add(target);
            }

            // Fallback: check legacy MasterNodes if no modern Target exists
            if (graph.Targets.Count == 0)
            {
                ParsedNode master = FindLegacyMasterNode(graph);
                if (master != null)
                    graph.Targets.Add(BuildTargetFromLegacyMasterNode(graph, master));
            }

            return graph;
        }

        internal static ParsedNode FindLegacyMasterNode(ParsedGraph graph)
        {
            if (graph == null)
                return null;
            if (!string.IsNullOrEmpty(graph.ActiveOutputNodeId) &&
                graph.NodesById.TryGetValue(graph.ActiveOutputNodeId, out var activeNode) &&
                activeNode.ShortTypeName.Contains("MasterNode"))
            {
                return activeNode;
            }
            foreach (var kv in graph.NodesById)
            {
                if (kv.Value.ShortTypeName.Contains("MasterNode"))
                    return kv.Value;
            }
            return null;
        }

        private static ParsedTarget BuildTargetFromLegacyMasterNode(ParsedGraph graph, ParsedNode n)
        {
            var t = new ParsedTarget
            {
                ObjectId = n.ObjectId,
                TypeName = n.TypeName,
                PipelineKind = TargetPipelineKind.Generic,
            };

            var subShaders = n.Raw?["m_SerializableSubShaders"]?.ArrayValue;
            if (subShaders != null)
            {
                for (int i = 0; i < subShaders.Count; i++)
                {
                    string subType = subShaders[i]?["typeInfo"]?["fullName"]?.AsString() ?? string.Empty;
                    if (subType.Contains("Universal"))
                    {
                        t.PipelineKind = TargetPipelineKind.Universal;
                        t.SubTargetTypeName = subType;
                        break;
                    }
                    if (subType.Contains("HighDefinition") || subType.Contains(".HD"))
                    {
                        t.PipelineKind = TargetPipelineKind.HDRP;
                        t.SubTargetTypeName = subType;
                    }
                }
            }

            if (n.ShortTypeName.Contains("SpriteLit"))
                t.SubTargetKind = SubTargetKind.SpriteLit;
            else if (n.ShortTypeName.Contains("SpriteUnlit"))
                t.SubTargetKind = SubTargetKind.SpriteUnlit;
            else if (n.ShortTypeName.Contains("Unlit"))
                t.SubTargetKind = SubTargetKind.Unlit;
            else
                t.SubTargetKind = SubTargetKind.Lit;

            if (n.Raw?["m_Model"] != null)
                t.WorkflowMode = n.Raw["m_Model"].AsInt(1); // 0 = Specular, 1 = Metallic

            t.SurfaceType = n.Raw?["m_SurfaceType"]?.AsInt(t.SubTargetKind >= SubTargetKind.SpriteLit ? 1 : 0) ?? 0;
            t.BlendMode = n.Raw?["m_AlphaMode"]?.AsInt(n.Raw?["m_BlendMode"]?.AsInt(0) ?? 0) ?? 0;
            bool explicitAlphaClip = n.Raw?["m_AlphaClip"]?.AsBool(false) ?? false;
            bool connectedAlphaClip = false;
            for (int i = 0; i < n.Slots.Count; i++)
            {
                var s = n.Slots[i];
                if (s.SlotType == 0 &&
                    (string.Equals(s.ShaderOutputName, "AlphaClipThreshold", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(s.DisplayName, "AlphaClipThreshold", StringComparison.OrdinalIgnoreCase)) &&
                    graph.IncomingEdges.ContainsKey((n.ObjectId, s.Id)))
                {
                    connectedAlphaClip = true;
                    break;
                }
            }
            t.AlphaClip = explicitAlphaClip || connectedAlphaClip;
            if (n.Raw?["m_TwoSided"]?.AsBool(false) == true)
                t.RenderFace = 0;

            if (t.SubTargetKind == SubTargetKind.SpriteLit ||
                t.SubTargetKind == SubTargetKind.SpriteCustomLit ||
                t.SubTargetKind == SubTargetKind.SpriteUnlit)
            {
                if (n.Raw?["m_SurfaceType"] == null)
                    t.SurfaceType = 1;
                if (n.Raw?["m_TwoSided"] == null)
                    t.RenderFace = 0;
                t.ZWriteControl = 2;
            }

            return t;
        }

        private static bool TryUnwrapLegacyEntry(JsonNode wrapper, out string typeName, out JsonNode dataObj)
        {
            typeName = string.Empty;
            dataObj = null;
            if (wrapper == null || wrapper.Kind != JsonKind.Object)
                return false;
            typeName = wrapper["typeInfo"]?["fullName"]?.AsString() ?? string.Empty;
            string jsonData = wrapper["JSONnodeData"]?.AsString();
            if (string.IsNullOrEmpty(jsonData))
                return false;
            dataObj = MiniJsonParser.ParseSingle(jsonData);
            return dataObj != null && dataObj.Kind == JsonKind.Object;
        }

        private static void ParseLegacyGraph(ParsedGraph graph, JsonNode root)
        {
            graph.IsValid = true;
            string path = root["m_Path"]?.AsString() ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(path))
                graph.MenuPath = path.Trim('/');

            graph.ActiveOutputNodeId = root["m_ActiveOutputNodeGuidSerialized"]?.AsString() ?? string.Empty;
            string legacySubOut = root["m_OutputNodeGuidSerialized"]?.AsString() ?? string.Empty;
            if (!string.IsNullOrEmpty(legacySubOut))
            {
                graph.OutputNodeId = legacySubOut;
                graph.IsSubGraph = true;
            }

            // 1. Legacy Properties (m_SerializedProperties)
            var propsArr = root["m_SerializedProperties"]?.ArrayValue;
            if (propsArr != null)
            {
                for (int i = 0; i < propsArr.Count; i++)
                {
                    if (!TryUnwrapLegacyEntry(propsArr[i], out string typeName, out var obj))
                        continue;
                    var pp = ParseProperty(obj, typeName);
                    if (string.IsNullOrEmpty(pp.ObjectId))
                        pp.ObjectId = pp.Guid;
                    graph.Properties.Add(pp);
                    if (!string.IsNullOrEmpty(pp.ObjectId))
                        graph.PropertiesById[pp.ObjectId] = pp;
                    if (!string.IsNullOrEmpty(pp.ReferenceName) && !graph.PropertiesByRef.ContainsKey(pp.ReferenceName))
                        graph.PropertiesByRef[pp.ReferenceName] = pp;
                }
            }

            // 2. Legacy Keywords (m_SerializedKeywords)
            var kwsArr = root["m_SerializedKeywords"]?.ArrayValue;
            if (kwsArr != null)
            {
                for (int i = 0; i < kwsArr.Count; i++)
                {
                    if (!TryUnwrapLegacyEntry(kwsArr[i], out _, out var obj))
                        continue;
                    var kw = ParseKeyword(obj);
                    if (string.IsNullOrEmpty(kw.ObjectId))
                        kw.ObjectId = obj["m_Guid"]?["m_GuidSerialized"]?.AsString() ?? string.Empty;
                    graph.Keywords.Add(kw);
                    if (!string.IsNullOrEmpty(kw.ObjectId))
                        graph.KeywordsById[kw.ObjectId] = kw;
                }
            }

            // 3. Legacy Nodes with embedded m_SerializableSlots
            var emptySlots = new Dictionary<string, ParsedSlot>(StringComparer.Ordinal);
            var nodesArr = root["m_SerializableNodes"]?.ArrayValue;
            if (nodesArr != null)
            {
                for (int i = 0; i < nodesArr.Count; i++)
                {
                    if (!TryUnwrapLegacyEntry(nodesArr[i], out string typeName, out var obj))
                        continue;
                    var node = ParseNode(obj, typeName, emptySlots);
                    if (string.IsNullOrEmpty(node.ObjectId))
                        continue;
                    graph.NodesById[node.ObjectId] = node;
                    graph.RawObjectsById[node.ObjectId] = obj;
                    if (node.ShortTypeName == "SubGraphOutputNode" && string.IsNullOrEmpty(graph.OutputNodeId))
                    {
                        graph.OutputNodeId = node.ObjectId;
                        graph.IsSubGraph = true;
                    }
                }
            }

            // 4. Legacy Edges (m_SerializableEdges)
            var edgesArr = root["m_SerializableEdges"]?.ArrayValue;
            if (edgesArr != null)
            {
                for (int i = 0; i < edgesArr.Count; i++)
                {
                    if (!TryUnwrapLegacyEntry(edgesArr[i], out _, out var e))
                        continue;
                    var outSlot = e["m_OutputSlot"];
                    var inSlot = e["m_InputSlot"];
                    if (outSlot == null || inSlot == null)
                        continue;
                    string outNodeId = outSlot["m_NodeGUIDSerialized"]?.AsString() ?? string.Empty;
                    if (string.IsNullOrEmpty(outNodeId))
                        outNodeId = outSlot.GetRefId("m_Node");
                    int outSlotId = outSlot["m_SlotId"]?.AsInt() ?? 0;

                    string inNodeId = inSlot["m_NodeGUIDSerialized"]?.AsString() ?? string.Empty;
                    if (string.IsNullOrEmpty(inNodeId))
                        inNodeId = inSlot.GetRefId("m_Node");
                    int inSlotId = inSlot["m_SlotId"]?.AsInt() ?? 0;

                    if (!string.IsNullOrEmpty(outNodeId) && !string.IsNullOrEmpty(inNodeId))
                    {
                        graph.Edges.Add(new ParsedEdge
                        {
                            OutNodeId = outNodeId,
                            OutSlotId = outSlotId,
                            InNodeId = inNodeId,
                            InSlotId = inSlotId,
                        });
                        graph.IncomingEdges[(inNodeId, inSlotId)] = (outNodeId, outSlotId);
                    }
                }
            }

            // 5. Target from legacy MasterNode (e.g. PBRMasterNode, UnlitMasterNode, SpriteLitMasterNode)
            var master = FindLegacyMasterNode(graph);
            if (master != null)
                graph.Targets.Add(BuildTargetFromLegacyMasterNode(graph, master));
        }

        private static void CollectBlocks(JsonNode contextNode, Dictionary<string, ParsedNode> nodesById, List<ParsedNode> target)
        {
            var blocks = contextNode?["m_Blocks"]?.ArrayValue;
            if (blocks == null) return;
            for (int i = 0; i < blocks.Count; i++)
            {
                string id = blocks[i]?["m_Id"]?.AsString() ?? string.Empty;
                if (!string.IsNullOrEmpty(id) && nodesById.TryGetValue(id, out var node))
                    target.Add(node);
            }
        }

        private static ParsedTarget ParseTarget(JsonNode tObj, Dictionary<string, JsonNode> rawById)
        {
            string typeName = tObj["m_Type"]?.AsString() ?? string.Empty;
            var t = new ParsedTarget
            {
                ObjectId = tObj["m_ObjectId"]?.AsString() ?? string.Empty,
                TypeName = typeName,
            };

            if (typeName.Contains("UniversalTarget"))
                t.PipelineKind = TargetPipelineKind.Universal;
            else if (typeName.Contains("HDTarget") || typeName.Contains("HighDefinition"))
                t.PipelineKind = TargetPipelineKind.HDRP;
            else if (typeName.Contains("BuiltInTarget"))
                t.PipelineKind = TargetPipelineKind.BuiltIn;
            else if (typeName.Contains("CanvasTarget"))
                t.PipelineKind = TargetPipelineKind.Canvas;
            else if (typeName.Contains("FullscreenTarget"))
                t.PipelineKind = TargetPipelineKind.Fullscreen;
            else if (typeName.Contains("VFXTarget"))
                t.PipelineKind = TargetPipelineKind.VFX;
            else
                t.PipelineKind = TargetPipelineKind.Generic;

            ReadSurfaceSettings(tObj, t);

            // Resolve m_ActiveSubTarget
            string subId = tObj.GetRefId("m_ActiveSubTarget");
            JsonNode subObj = null;
            if (!string.IsNullOrEmpty(subId))
                rawById.TryGetValue(subId, out subObj);

            if (subObj != null)
            {
                t.SubTargetTypeName = subObj["m_Type"]?.AsString() ?? string.Empty;
                ReadSurfaceSettings(subObj, t);
            }

            string st = t.SubTargetTypeName ?? string.Empty;
            if (st.Contains("SpriteCustomLit"))
                t.SubTargetKind = SubTargetKind.SpriteCustomLit;
            else if (st.Contains("SpriteLit"))
                t.SubTargetKind = SubTargetKind.SpriteLit;
            else if (st.Contains("SpriteUnlit"))
                t.SubTargetKind = SubTargetKind.SpriteUnlit;
            else if (st.Contains("Decal"))
                t.SubTargetKind = SubTargetKind.Decal;
            else if (st.Contains("Fullscreen"))
                t.SubTargetKind = SubTargetKind.Fullscreen;
            else if (st.Contains("Canvas"))
                t.SubTargetKind = SubTargetKind.Canvas;
            else if (st.Contains("SixWay"))
                t.SubTargetKind = SubTargetKind.SixWay;
            else if (st.Contains("Unlit"))
                t.SubTargetKind = SubTargetKind.Unlit;
            else
                t.SubTargetKind = SubTargetKind.Lit;

            // 2D Sprite targets ALWAYS default to Transparent, Cull Off, ZWrite Off in URP
            // (UniversalTarget serializes 3D defaults m_SurfaceType=0 / m_RenderFace=2 / m_ZWriteControl=0,
            // which Sprite subtargets intentionally ignore unless overridden on the SubTarget itself).
            if (t.SubTargetKind == SubTargetKind.SpriteLit ||
                t.SubTargetKind == SubTargetKind.SpriteCustomLit ||
                t.SubTargetKind == SubTargetKind.SpriteUnlit)
            {
                if (subObj == null || subObj["m_SurfaceType"] == null)
                    t.SurfaceType = 1;
                if (subObj == null || subObj["m_RenderFace"] == null)
                    t.RenderFace = 0; // Cull Off
                if (subObj == null || subObj["m_ZWriteControl"] == null)
                    t.ZWriteControl = 2; // ForceDisabled
            }

            // FullscreenData lives in targetObj.m_Datas (or subObj.m_FullscreenData / rawById)
            if (t.SubTargetKind == SubTargetKind.Fullscreen)
            {
                bool foundData = false;
                var datas = tObj["m_Datas"]?.ArrayValue;
                if (datas != null)
                {
                    for (int i = 0; i < datas.Count; i++)
                    {
                        string did = datas[i]?["m_Id"]?.AsString() ?? string.Empty;
                        if (!string.IsNullOrEmpty(did) && rawById.TryGetValue(did, out var dObj))
                        {
                            string tn = dObj?["m_Type"]?.AsString() ?? string.Empty;
                            if (tn.Contains("FullscreenData"))
                            {
                                t.FullscreenBlendMode = dObj["m_BlendMode"]?.AsInt(t.FullscreenBlendMode) ?? t.FullscreenBlendMode;
                                t.FullscreenDepthWrite = dObj["m_DepthWrite"]?.AsBool(t.FullscreenDepthWrite) ?? t.FullscreenDepthWrite;
                                foundData = true;
                            }
                        }
                    }
                }
                if (!foundData)
                {
                    foreach (var kv in rawById)
                    {
                        var obj = kv.Value;
                        string tn = obj?["m_Type"]?.AsString() ?? string.Empty;
                        if (tn.Contains("FullscreenData"))
                        {
                            t.FullscreenBlendMode = obj["m_BlendMode"]?.AsInt(t.FullscreenBlendMode) ?? t.FullscreenBlendMode;
                            t.FullscreenDepthWrite = obj["m_DepthWrite"]?.AsBool(t.FullscreenDepthWrite) ?? t.FullscreenDepthWrite;
                        }
                    }
                }
            }

            return t;
        }

        private static void ReadSurfaceSettings(JsonNode obj, ParsedTarget t)
        {
            if (obj == null) return;
            if (obj["m_SurfaceType"] != null) t.SurfaceType = obj["m_SurfaceType"].AsInt(t.SurfaceType);
            if (obj["m_BlendMode"] != null) t.BlendMode = obj["m_BlendMode"].AsInt(t.BlendMode);
            if (obj["m_AlphaMode"] != null) t.BlendMode = obj["m_AlphaMode"].AsInt(t.BlendMode);
            if (obj["m_RenderFace"] != null) t.RenderFace = obj["m_RenderFace"].AsInt(t.RenderFace);
            if (obj["m_TwoSided"] != null && obj["m_TwoSided"].AsBool()) t.RenderFace = 0;
            if (obj["m_AlphaClip"] != null) t.AlphaClip = obj["m_AlphaClip"].AsBool(t.AlphaClip);
            if (obj["m_ZWriteControl"] != null) t.ZWriteControl = obj["m_ZWriteControl"].AsInt(t.ZWriteControl);
            if (obj["m_ZTestMode"] != null) t.ZTestMode = obj["m_ZTestMode"].AsInt(t.ZTestMode);
            if (obj["m_ReceiveShadows"] != null) t.ReceiveShadows = obj["m_ReceiveShadows"].AsBool(t.ReceiveShadows);
            if (obj["m_CastShadows"] != null) t.CastShadows = obj["m_CastShadows"].AsBool(t.CastShadows);
            if (obj["m_WorkflowMode"] != null) t.WorkflowMode = obj["m_WorkflowMode"].AsInt(t.WorkflowMode);
            if (obj["m_NormalDropOffSpace"] != null) t.NormalDropOffSpace = obj["m_NormalDropOffSpace"].AsInt(t.NormalDropOffSpace);
            if (obj["m_FragmentNormalSpace"] != null) t.FragmentNormalSpace = obj["m_FragmentNormalSpace"].AsInt(t.FragmentNormalSpace);
            if (obj["m_ClearCoat"] != null) t.ClearCoat = obj["m_ClearCoat"].AsBool(t.ClearCoat);
            if (obj["m_SortPriority"] != null) t.SortPriority = obj["m_SortPriority"].AsInt(t.SortPriority);
            if (obj["m_QueueOffset"] != null) t.QueueOffset = obj["m_QueueOffset"].AsInt(t.QueueOffset);
            if (obj["m_AllowMaterialOverride"] != null) t.AllowMaterialOverride = obj["m_AllowMaterialOverride"].AsBool(t.AllowMaterialOverride);
            if (obj["m_DisableTint"] != null) t.DisableTint = obj["m_DisableTint"].AsBool(t.DisableTint);
            if (obj["m_SupportVFX"] != null) t.SupportVFX = obj["m_SupportVFX"].AsBool(t.SupportVFX);
            if (obj["m_SupportsLODCrossFade"] != null) t.SupportsLODCrossFade = obj["m_SupportsLODCrossFade"].AsBool(t.SupportsLODCrossFade);
            if (obj["m_AdditionalMotionVectorMode"] != null) t.AdditionalMotionVectorMode = obj["m_AdditionalMotionVectorMode"].AsInt(t.AdditionalMotionVectorMode);
        }

        private static ParsedProperty ParseProperty(JsonNode obj, string typeName)
        {
            var p = new ParsedProperty
            {
                ObjectId = obj["m_ObjectId"]?.AsString() ?? string.Empty,
                Guid = obj["m_Guid"]?["m_GuidSerialized"]?.AsString() ?? string.Empty,
                TypeName = typeName,
                DisplayName = obj["m_Name"]?.AsString("Property") ?? "Property",
                Hidden = obj["m_Hidden"]?.AsBool(false) ?? false,
                GeneratePropertyBlock = obj["m_GeneratePropertyBlock"]?.AsBool(true) ?? true,
            };

            string ovr = obj["m_OverrideReferenceName"]?.AsString() ?? string.Empty;
            string def = obj["m_DefaultReferenceName"]?.AsString() ?? string.Empty;
            string rawRef = !string.IsNullOrEmpty(ovr) ? ovr : (!string.IsNullOrEmpty(def) ? def : p.DisplayName);
            p.ReferenceName = SanitizeIdentifier(rawRef);

            if (typeName.Contains("ColorShaderProperty"))
            {
                p.Kind = ValueKind.Float4;
                p.IsHdrColor = (obj["m_ColorMode"]?.AsInt(0) ?? 0) == 1;
                Vector4 v = obj["m_Value"]?.AsVector4(new Vector4(1, 1, 1, 1)) ?? new Vector4(1, 1, 1, 1);
                p.ColorValue = new Color(v.x, v.y, v.z, v.w);
                p.VectorValue = v;
            }
            else if (typeName.Contains("BooleanShaderProperty"))
            {
                p.Kind = ValueKind.Bool;
                p.BoolValue = obj["m_Value"]?.AsBool(false) ?? false;
                p.FloatValue = p.BoolValue ? 1f : 0f;
            }
            else if (typeName.Contains("Vector1ShaderProperty") || typeName.Contains("IntegerShaderProperty"))
            {
                p.Kind = ValueKind.Float1;
                p.FloatValue = obj["m_Value"]?.AsFloat(0f) ?? 0f;
                p.FloatType = obj["m_FloatType"]?.AsInt(0) ?? 0;
                if (obj["m_RangeValues"] != null)
                {
                    var rv = obj["m_RangeValues"].AsVector4(new Vector4(0f, 1f, 0f, 0f));
                    p.RangeValues = new Vector2(rv.x, rv.y);
                }
            }
            else if (typeName.Contains("Vector2ShaderProperty"))
            {
                p.Kind = ValueKind.Float2;
                p.VectorValue = obj["m_Value"]?.AsVector4(Vector4.zero) ?? Vector4.zero;
            }
            else if (typeName.Contains("Vector3ShaderProperty"))
            {
                p.Kind = ValueKind.Float3;
                p.VectorValue = obj["m_Value"]?.AsVector4(Vector4.zero) ?? Vector4.zero;
            }
            else if (typeName.Contains("Vector4ShaderProperty"))
            {
                p.Kind = ValueKind.Float4;
                p.VectorValue = obj["m_Value"]?.AsVector4(Vector4.zero) ?? Vector4.zero;
            }
            else if (typeName.Contains("Texture2DArrayShaderProperty"))
            {
                p.Kind = ValueKind.Texture2DArray;
                p.DefaultTexGuid = ExtractSerializedTextureGuid(obj["m_Value"]);
            }
            else if (typeName.Contains("Texture3DShaderProperty"))
            {
                p.Kind = ValueKind.Texture3D;
                p.DefaultTexGuid = ExtractSerializedTextureGuid(obj["m_Value"]);
            }
            else if (typeName.Contains("CubemapShaderProperty"))
            {
                p.Kind = ValueKind.Cubemap;
                p.DefaultTexGuid = ExtractSerializedTextureGuid(obj["m_Value"]);
            }
            else if (typeName.Contains("Texture2DShaderProperty"))
            {
                p.Kind = ValueKind.Texture2D;
                p.DefaultTexType = obj["m_DefaultType"]?.AsInt(0) ?? 0;
                p.DefaultTexGuid = ExtractSerializedTextureGuid(obj["m_Value"]);
            }
            else if (typeName.Contains("SamplerStateShaderProperty"))
            {
                p.Kind = ValueKind.SamplerState;
            }
            else if (typeName.Contains("Matrix2ShaderProperty"))
            {
                p.Kind = ValueKind.Matrix2;
            }
            else if (typeName.Contains("Matrix3ShaderProperty"))
            {
                p.Kind = ValueKind.Matrix3;
            }
            else if (typeName.Contains("Matrix4ShaderProperty") || typeName.Contains("MatrixShaderProperty"))
            {
                p.Kind = ValueKind.Matrix4;
            }
            else if (typeName.Contains("GradientShaderProperty"))
            {
                p.Kind = ValueKind.Gradient;
                p.GradientRaw = obj["m_Value"];
            }
            else
            {
                p.Kind = ValueKind.Float4;
            }

            return p;
        }

        private static ParsedKeyword ParseKeyword(JsonNode obj)
        {
            var kw = new ParsedKeyword
            {
                ObjectId = obj["m_ObjectId"]?.AsString() ?? string.Empty,
                DisplayName = obj["m_Name"]?.AsString("Keyword") ?? "Keyword",
                KeywordType = obj["m_KeywordType"]?.AsInt(0) ?? 0,
                KeywordDefinition = obj["m_KeywordDefinition"]?.AsInt(0) ?? 0,
                KeywordScope = obj["m_KeywordScope"]?.AsInt(0) ?? 0,
                KeywordStages = obj["m_KeywordStages"]?.AsInt(3) ?? 3,
                DefaultValue = obj["m_Value"]?.AsInt(0) ?? 0,
                GeneratePropertyBlock = obj["m_GeneratePropertyBlock"]?.AsBool(true) ?? true,
            };
            string ovr = obj["m_OverrideReferenceName"]?.AsString() ?? string.Empty;
            string def = obj["m_DefaultReferenceName"]?.AsString() ?? string.Empty;
            kw.ReferenceName = SanitizeIdentifier(!string.IsNullOrEmpty(ovr) ? ovr : (!string.IsNullOrEmpty(def) ? def : kw.DisplayName));

            var entries = obj["m_Entries"]?.ArrayValue;
            if (entries != null)
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    var e = entries[i];
                    if (e == null) continue;
                    int eid = e["id"]?.AsInt(i + 1) ?? (i + 1);
                    string dn = e["displayName"]?.AsString($"Entry{i}") ?? $"Entry{i}";
                    string rn = SanitizeIdentifier(e["referenceName"]?.AsString(dn) ?? dn);
                    kw.Entries.Add((eid, dn, rn));
                }
            }
            return kw;
        }

        private static ParsedDropdown ParseDropdown(JsonNode obj)
        {
            var dd = new ParsedDropdown
            {
                ObjectId = obj["m_ObjectId"]?.AsString() ?? string.Empty,
                DisplayName = obj["m_Name"]?.AsString("Dropdown") ?? "Dropdown",
                DefaultValue = obj["m_Value"]?.AsInt(0) ?? 0,
            };
            string ovr = obj["m_OverrideReferenceName"]?.AsString() ?? string.Empty;
            string def = obj["m_DefaultReferenceName"]?.AsString() ?? string.Empty;
            dd.ReferenceName = SanitizeIdentifier(!string.IsNullOrEmpty(ovr) ? ovr : def);
            var entries = obj["m_Entries"]?.ArrayValue;
            if (entries != null)
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    var e = entries[i];
                    if (e == null) continue;
                    dd.Entries.Add((e["id"]?.AsInt(i + 1) ?? (i + 1), e["displayName"]?.AsString($"Entry{i}") ?? $"Entry{i}"));
                }
            }
            return dd;
        }

        private static ParsedSlot ParseSlot(JsonNode obj, string typeName)
        {
            var slot = new ParsedSlot
            {
                ObjectId = obj["m_ObjectId"]?.AsString() ?? string.Empty,
                TypeName = typeName,
                Id = obj["m_Id"]?.AsInt(0) ?? 0,
                DisplayName = obj["m_DisplayName"]?.AsString() ?? string.Empty,
                ShaderOutputName = obj["m_ShaderOutputName"]?.AsString() ?? string.Empty,
                SlotType = obj["m_SlotType"]?.AsInt(0) ?? 0,
                HasExplicitValue = obj["m_Value"] != null || obj["m_DefaultValue"] != null,
                Space = obj["m_Space"]?.AsInt(0) ?? 0,
                Channel = obj["m_Channel"]?.AsInt(0) ?? 0,
                ScreenSpaceType = obj["m_ScreenSpaceType"]?.AsInt(0) ?? 0,
                DefaultTexType = obj["m_DefaultType"]?.AsInt(0) ?? 0,
                Raw = obj,
            };

            string shortName = GetShortTypeName(typeName);
            if (shortName.StartsWith("Vector1", StringComparison.Ordinal))
            {
                slot.Kind = ValueKind.Float1;
                slot.DefaultFloat = obj["m_Value"]?.AsFloat(obj["m_DefaultValue"]?.AsFloat(0f) ?? 0f) ?? 0f;
                slot.DefaultVector = new Vector4(slot.DefaultFloat, 0f, 0f, 0f);
            }
            else if (shortName.StartsWith("Vector2", StringComparison.Ordinal) || shortName == "UVMaterialSlot")
            {
                slot.Kind = ValueKind.Float2;
                slot.DefaultVector = obj["m_Value"]?.AsVector4(obj["m_DefaultValue"]?.AsVector4(Vector4.zero) ?? Vector4.zero) ?? Vector4.zero;
            }
            else if (shortName.StartsWith("Vector3", StringComparison.Ordinal) ||
                     shortName == "ColorRGBMaterialSlot" ||
                     shortName == "PositionMaterialSlot" ||
                     shortName == "NormalMaterialSlot" ||
                     shortName == "TangentMaterialSlot" ||
                     shortName == "BitangentMaterialSlot" ||
                     shortName == "ViewDirectionMaterialSlot")
            {
                slot.Kind = ValueKind.Float3;
                Vector4 def = shortName == "ColorRGBMaterialSlot" ? new Vector4(0.5f, 0.5f, 0.5f, 1f) : Vector4.zero;
                slot.DefaultVector = obj["m_Value"]?.AsVector4(obj["m_DefaultValue"]?.AsVector4(def) ?? def) ?? def;
            }
            else if (shortName.StartsWith("Vector4", StringComparison.Ordinal) ||
                     shortName == "ColorRGBAMaterialSlot" ||
                     shortName == "VertexColorMaterialSlot" ||
                     shortName == "ScreenPositionMaterialSlot")
            {
                slot.Kind = ValueKind.Float4;
                Vector4 def = (shortName == "ColorRGBAMaterialSlot" || shortName == "VertexColorMaterialSlot")
                    ? new Vector4(1f, 1f, 1f, 1f) : Vector4.zero;
                slot.DefaultVector = obj["m_Value"]?.AsVector4(obj["m_DefaultValue"]?.AsVector4(def) ?? def) ?? def;
            }
            else if (shortName == "BooleanMaterialSlot")
            {
                slot.Kind = ValueKind.Bool;
                slot.DefaultBool = obj["m_Value"]?.AsBool(obj["m_DefaultValue"]?.AsBool(false) ?? false) ?? false;
                slot.DefaultFloat = slot.DefaultBool ? 1f : 0f;
            }
            else if (shortName.StartsWith("DynamicVector", StringComparison.Ordinal) || shortName.StartsWith("DynamicValue", StringComparison.Ordinal))
            {
                // Detect component width from m_Value if present
                slot.Kind = ValueKind.Dynamic;
                var valNode = obj["m_Value"] ?? obj["m_DefaultValue"];
                if (valNode != null)
                {
                    if (valNode.Kind == JsonKind.Number)
                    {
                        slot.DefaultFloat = valNode.AsFloat(0f);
                        slot.DefaultVector = new Vector4(slot.DefaultFloat, slot.DefaultFloat, slot.DefaultFloat, slot.DefaultFloat);
                    }
                    else if (valNode.Kind == JsonKind.Object)
                    {
                        slot.DefaultVector = valNode.AsVector4(Vector4.zero);
                        slot.DefaultFloat = slot.DefaultVector.x;
                        if (valNode["e00"] != null)
                            slot.DefaultValueKind = ValueKind.Float1;
                        else if (valNode["w"] != null)
                            slot.DefaultValueKind = ValueKind.Float4;
                        else if (valNode["z"] != null)
                            slot.DefaultValueKind = ValueKind.Float3;
                        else if (valNode["y"] != null)
                            slot.DefaultValueKind = ValueKind.Float2;
                        else
                            slot.DefaultValueKind = ValueKind.Float1;
                    }
                }
            }
            else if (shortName.StartsWith("Texture2DArray", StringComparison.Ordinal))
            {
                slot.Kind = ValueKind.Texture2DArray;
                slot.TextureGuid = ExtractSerializedTextureGuid(obj["m_TextureArray"] ?? obj["m_Texture"]);
            }
            else if (shortName.StartsWith("Texture3D", StringComparison.Ordinal))
            {
                slot.Kind = ValueKind.Texture3D;
                slot.TextureGuid = ExtractSerializedTextureGuid(obj["m_Texture"] ?? obj["m_Texture3D"]);
            }
            else if (shortName.StartsWith("Cubemap", StringComparison.Ordinal))
            {
                slot.Kind = ValueKind.Cubemap;
                slot.TextureGuid = ExtractSerializedTextureGuid(obj["m_Cubemap"] ?? obj["m_Texture"]);
            }
            else if (shortName.StartsWith("Texture2D", StringComparison.Ordinal))
            {
                slot.Kind = ValueKind.Texture2D;
                slot.TextureGuid = ExtractSerializedTextureGuid(obj["m_Texture"]);
            }
            else if (shortName.StartsWith("SamplerState", StringComparison.Ordinal))
            {
                slot.Kind = ValueKind.SamplerState;
            }
            else if (shortName.StartsWith("Matrix2", StringComparison.Ordinal))
            {
                slot.Kind = ValueKind.Matrix2;
            }
            else if (shortName.StartsWith("Matrix3", StringComparison.Ordinal))
            {
                slot.Kind = ValueKind.Matrix3;
            }
            else if (shortName.StartsWith("Matrix4", StringComparison.Ordinal) || shortName.StartsWith("DynamicMatrix", StringComparison.Ordinal))
            {
                slot.Kind = ValueKind.Matrix4;
            }
            else if (shortName.StartsWith("Gradient", StringComparison.Ordinal))
            {
                slot.Kind = ValueKind.Gradient;
            }
            else
            {
                slot.Kind = ValueKind.Float4;
                slot.DefaultVector = obj["m_Value"]?.AsVector4(Vector4.zero) ?? Vector4.zero;
                slot.DefaultFloat = obj["m_Value"]?.AsFloat(slot.DefaultVector.x) ?? 0f;
            }

            return slot;
        }

        private static ParsedNode ParseNode(JsonNode obj, string typeName, Dictionary<string, ParsedSlot> slotsById)
        {
            string objectId = obj["m_ObjectId"]?.AsString() ?? string.Empty;
            if (string.IsNullOrEmpty(objectId))
                objectId = obj["m_GuidSerialized"]?.AsString() ?? string.Empty;

            string propRef = obj.GetRefId("m_Property");
            if (string.IsNullOrEmpty(propRef))
                propRef = obj["m_PropertyGuidSerialized"]?.AsString() ?? string.Empty;

            string kwRef = obj.GetRefId("m_Keyword");
            if (string.IsNullOrEmpty(kwRef))
                kwRef = obj["m_KeywordGuidSerialized"]?.AsString() ?? string.Empty;

            string ddRef = obj.GetRefId("m_Dropdown");
            if (string.IsNullOrEmpty(ddRef))
                ddRef = obj["m_DropdownGuidSerialized"]?.AsString() ?? string.Empty;

            var node = new ParsedNode
            {
                ObjectId = objectId,
                TypeName = typeName,
                ShortTypeName = GetShortTypeName(typeName),
                Name = obj["m_Name"]?.AsString() ?? string.Empty,
                SerializedDescriptor = obj["m_SerializedDescriptor"]?.AsString() ?? string.Empty,
                PropertyRefId = propRef,
                KeywordRefId = kwRef,
                DropdownRefId = ddRef,
                Raw = obj,
            };

            var slotRefs = obj["m_Slots"]?.ArrayValue;
            if (slotRefs != null)
            {
                for (int i = 0; i < slotRefs.Count; i++)
                {
                    string sid = slotRefs[i]?["m_Id"]?.AsString() ?? string.Empty;
                    if (!string.IsNullOrEmpty(sid) && slotsById.TryGetValue(sid, out var slot))
                    {
                        node.Slots.Add(slot);
                        if (!node.SlotsById.ContainsKey(slot.Id))
                            node.SlotsById[slot.Id] = slot;
                    }
                }
            }
            else
            {
                var serSlots = obj["m_SerializableSlots"]?.ArrayValue;
                if (serSlots != null)
                {
                    for (int i = 0; i < serSlots.Count; i++)
                    {
                        if (!TryUnwrapLegacyEntry(serSlots[i], out string slotType, out var slotObj))
                            continue;
                        var slot = ParseSlot(slotObj, slotType);
                        node.Slots.Add(slot);
                        if (!node.SlotsById.ContainsKey(slot.Id))
                            node.SlotsById[slot.Id] = slot;
                    }
                }
            }

            return node;
        }

        internal static string ExtractSerializedTextureGuid(JsonNode texNode)
        {
            if (texNode == null) return string.Empty;
            string ser = texNode["m_SerializedTexture"]?.AsString()
                         ?? texNode["m_SerializedCubemap"]?.AsString()
                         ?? texNode["m_SerializedTextureArray"]?.AsString()
                         ?? string.Empty;
            if (!string.IsNullOrEmpty(ser))
            {
                var inner = MiniJsonParser.ParseSingle(ser);
                string g = inner?["texture"]?["guid"]?.AsString()
                           ?? inner?["cubemap"]?["guid"]?.AsString()
                           ?? inner?["textureArray"]?["guid"]?.AsString()
                           ?? inner?["texture3D"]?["guid"]?.AsString()
                           ?? inner?["guid"]?.AsString()
                           ?? string.Empty;
                if (!string.IsNullOrEmpty(g))
                    return g;
            }
            return texNode["m_Guid"]?.AsString() ?? string.Empty;
        }

        internal static string GetShortTypeName(string fullName)
        {
            if (string.IsNullOrEmpty(fullName)) return string.Empty;
            int dot = fullName.LastIndexOf('.');
            return dot >= 0 ? fullName.Substring(dot + 1) : fullName;
        }

        private static readonly HashSet<string> s_ReservedHlslKeywords = new HashSet<string>(StringComparer.Ordinal)
        {
            "in", "out", "inout", "sample", "point", "line", "half", "float", "int", "uint",
            "bool", "void", "matrix", "vector", "texture", "sampler", "pass", "struct",
            "cbuffer", "tbuffer", "discard", "return", "true", "false", "const", "static",
            "uniform", "if", "else", "for", "while", "do", "switch", "case", "default",
            "break", "continue", "inline", "double", "string", "stateblock", "technique",
        };

        internal static string SanitizeIdentifier(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return string.Empty;
            var sb = new StringBuilder(name.Length);
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_')
                    sb.Append(c);
                else
                    sb.Append('_');
            }
            if (sb.Length > 0 && sb[0] >= '0' && sb[0] <= '9')
                sb.Insert(0, '_');
            string result = sb.ToString();
            if (s_ReservedHlslKeywords.Contains(result))
                return "_" + result;
            return result;
        }
    }
}
