using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace UnityEditor.ShaderGraph.CodeGen
{
    internal enum EvalStage
    {
        Vertex = 0,
        Fragment = 1,
    }

    internal struct EvalValue
    {
        public string Expr;
        public ValueKind Kind;
        // For Texture/Sampler references:
        public string TextureName;
        public string SamplerName;

        public static EvalValue FromExpr(string expr, ValueKind kind)
            => new EvalValue { Expr = expr, Kind = kind };
    }

    internal sealed class EvalContext
    {
        public readonly ParsedGraph Graph;
        public readonly EvalStage Stage;
        public readonly string VarPrefix;
        public readonly HashSet<string> RequiredHelperBlocks = new HashSet<string>(StringComparer.Ordinal);
        public readonly HashSet<string> RequiredInlineSamplers = new HashSet<string>(StringComparer.Ordinal);
        public readonly HashSet<string> RequiredCustomIncludes = new HashSet<string>(StringComparer.Ordinal);
        public readonly List<ParsedKeyword> RequiredSubGraphKeywords = new List<ParsedKeyword>();
        public readonly HashSet<string> RequiredSubGraphKeywordRefs = new HashSet<string>(StringComparer.Ordinal);
        public readonly Dictionary<string, (string guid, ValueKind kind)> InlineTextureProps = new Dictionary<string, (string, ValueKind)>(StringComparer.Ordinal);
        public readonly Dictionary<string, (string fieldName, ValueKind kind)> CustomInterpolators;
        public readonly List<string> CustomFunctionDefs = new List<string>();
        public readonly HashSet<string> EmittedCustomFuncKeys = new HashSet<string>(StringComparer.Ordinal);
        public readonly List<string> Statements = new List<string>();
        public readonly Dictionary<string, EvalValue> PropertyOverrides;
        public readonly HashSet<string> ConnectedOverrideKeys;
        public readonly Action<string> OnSourceDependency;
        public readonly int Depth;
        public readonly string TimeParametersVar;

        public bool NeedsFrontFace;
        public bool NeedsScreenPos;
        public bool NeedsSceneColor;
        public bool NeedsSceneDepth;
        public bool NeedsSceneNormals;
        public bool NeedsSortingLayerTex;
        public bool NeedsBlitTexture;
        public bool NeedsUv2;
        public bool NeedsUv3;

        private int m_NextVar;
        private readonly Dictionary<(string nodeId, int slotId), EvalValue> m_Memo = new Dictionary<(string, int), EvalValue>();
        private readonly HashSet<string> m_ActiveStack = new HashSet<string>(StringComparer.Ordinal);

        public EvalContext(
            ParsedGraph graph,
            EvalStage stage,
            string varPrefix = "sg",
            Dictionary<string, EvalValue> propertyOverrides = null,
            Action<string> onSourceDependency = null,
            int depth = 0,
            HashSet<string> connectedOverrideKeys = null,
            Dictionary<string, (string fieldName, ValueKind kind)> customInterpolators = null,
            string timeParametersVar = "_TimeParameters")
        {
            Graph = graph;
            Stage = stage;
            VarPrefix = varPrefix;
            PropertyOverrides = propertyOverrides;
            ConnectedOverrideKeys = connectedOverrideKeys;
            CustomInterpolators = customInterpolators;
            OnSourceDependency = onSourceDependency;
            Depth = depth;
            TimeParametersVar = string.IsNullOrEmpty(timeParametersVar) ? "_TimeParameters" : timeParametersVar;
        }

        public string NextTemp(string hint = "v")
        {
            return $"{VarPrefix}_{hint}_{m_NextVar++}";
        }

        public string RegisterInlineTexture(string guid, ValueKind kind, string nodeId)
        {
            if (string.IsNullOrEmpty(guid)) return string.Empty;
            foreach (var kv in InlineTextureProps)
            {
                if (kv.Value.guid == guid && kv.Value.kind == kind)
                    return kv.Key;
            }
            string shortGuid = guid.Length > 12 ? guid.Substring(0, 12) : guid;
            string propName = "_SGInlineTex_" + ParsedGraph.SanitizeIdentifier(shortGuid);
            InlineTextureProps[propName] = (guid, kind);
            return propName;
        }

        public void MergeFlagsFrom(EvalContext child)
        {
            if (child == null) return;
            foreach (var h in child.RequiredHelperBlocks) RequiredHelperBlocks.Add(h);
            foreach (var s in child.RequiredInlineSamplers) RequiredInlineSamplers.Add(s);
            foreach (var inc in child.RequiredCustomIncludes) RequiredCustomIncludes.Add(inc);
            for (int i = 0; i < child.RequiredSubGraphKeywords.Count; i++)
            {
                var kw = child.RequiredSubGraphKeywords[i];
                if (kw != null && !string.IsNullOrEmpty(kw.ReferenceName) && RequiredSubGraphKeywordRefs.Add(kw.ReferenceName))
                    RequiredSubGraphKeywords.Add(kw);
            }
            foreach (var kv in child.InlineTextureProps)
            {
                if (!InlineTextureProps.ContainsKey(kv.Key))
                    InlineTextureProps[kv.Key] = kv.Value;
            }
            foreach (var k in child.EmittedCustomFuncKeys)
            {
                if (EmittedCustomFuncKeys.Add(k))
                {
                    // Definitions are appended below by index alignment; just copy all unique defs.
                }
            }
            for (int i = 0; i < child.CustomFunctionDefs.Count; i++)
                CustomFunctionDefs.Add(child.CustomFunctionDefs[i]);
            NeedsFrontFace |= child.NeedsFrontFace;
            NeedsScreenPos |= child.NeedsScreenPos;
            NeedsSceneColor |= child.NeedsSceneColor;
            NeedsSceneDepth |= child.NeedsSceneDepth;
            NeedsSceneNormals |= child.NeedsSceneNormals;
            NeedsSortingLayerTex |= child.NeedsSortingLayerTex;
            NeedsBlitTexture |= child.NeedsBlitTexture;
            NeedsUv2 |= child.NeedsUv2;
            NeedsUv3 |= child.NeedsUv3;
        }

        public bool TryGetMemo(string nodeId, int slotId, out EvalValue val)
            => m_Memo.TryGetValue((nodeId, slotId), out val);

        public void SetMemo(string nodeId, int slotId, EvalValue val)
            => m_Memo[(nodeId, slotId)] = val;

        public bool EnterNode(string nodeId) => m_ActiveStack.Add(nodeId);
        public void LeaveNode(string nodeId) => m_ActiveStack.Remove(nodeId);
    }

    internal static class ShaderGraphEvaluator
    {
        public static string Fmt(float v)
        {
            if (float.IsNaN(v) || float.IsInfinity(v)) v = 0f;
            string s = v.ToString("0.######", CultureInfo.InvariantCulture);
            if (!s.Contains(".") && !s.Contains("e") && !s.Contains("E"))
                s += ".0";
            return s;
        }

        public static string HlslType(ValueKind k)
        {
            switch (k)
            {
                case ValueKind.Float1: return "float";
                case ValueKind.Float2: return "float2";
                case ValueKind.Float3: return "float3";
                case ValueKind.Float4: return "float4";
                case ValueKind.Bool: return "bool";
                case ValueKind.Matrix2: return "float2x2";
                case ValueKind.Matrix3: return "float3x3";
                case ValueKind.Matrix4: return "float4x4";
                case ValueKind.Gradient: return "Gradient";
                default: return "float4";
            }
        }

        public static int ComponentCount(ValueKind k)
        {
            switch (k)
            {
                case ValueKind.Float1: return 1;
                case ValueKind.Float2: return 2;
                case ValueKind.Float3: return 3;
                case ValueKind.Float4: return 4;
                case ValueKind.Bool: return 1;
                default: return 1;
            }
        }

        public static ValueKind KindFromCount(int c)
        {
            if (c <= 1) return ValueKind.Float1;
            if (c == 2) return ValueKind.Float2;
            if (c == 3) return ValueKind.Float3;
            return ValueKind.Float4;
        }

        public static ValueKind MaxVectorKind(params EvalValue[] vals)
        {
            int max = 1;
            for (int i = 0; i < vals.Length; i++)
            {
                int c = ComponentCount(vals[i].Kind);
                if (c > max) max = c;
            }
            return KindFromCount(max);
        }

        public static string SplatLiteral(float val, ValueKind target)
        {
            string s = Fmt(val);
            switch (target)
            {
                case ValueKind.Float2: return $"float2({s}, {s})";
                case ValueKind.Float3: return $"float3({s}, {s}, {s})";
                case ValueKind.Float4: return $"float4({s}, {s}, {s}, {s})";
                default: return s;
            }
        }

        public static string Cast(EvalValue v, ValueKind target)
        {
            if (v.Kind >= ValueKind.Texture2D && target <= ValueKind.Matrix4)
                return ZeroLiteral(target);

            string e = string.IsNullOrEmpty(v.Expr) ? "0.0" : v.Expr;
            if (v.Kind == target)
                return e;

            if (target == ValueKind.Bool)
            {
                if (v.Kind == ValueKind.Bool) return e;
                return $"(({Cast(v, ValueKind.Float1)}) != 0.0)";
            }

            if (v.Kind == ValueKind.Bool)
            {
                string f = $"(({e}) ? 1.0 : 0.0)";
                return Cast(EvalValue.FromExpr(f, ValueKind.Float1), target);
            }

            if (target == ValueKind.Float1)
            {
                switch (v.Kind)
                {
                    case ValueKind.Float2:
                    case ValueKind.Float3:
                    case ValueKind.Float4:
                        return $"({e}).x";
                    default:
                        return e;
                }
            }

            if (target == ValueKind.Float2)
            {
                switch (v.Kind)
                {
                    case ValueKind.Float1: return $"float2({e}, {e})";
                    case ValueKind.Float3:
                    case ValueKind.Float4: return $"({e}).xy";
                    default: return $"float2({e}, {e})";
                }
            }

            if (target == ValueKind.Float3)
            {
                switch (v.Kind)
                {
                    case ValueKind.Float1: return $"float3({e}, {e}, {e})";
                    case ValueKind.Float2: return $"float3(({e}).xy, 0.0)";
                    case ValueKind.Float4: return $"({e}).xyz";
                    default: return $"float3({e}, {e}, {e})";
                }
            }

            if (target == ValueKind.Float4)
            {
                switch (v.Kind)
                {
                    case ValueKind.Float1: return $"float4({e}, {e}, {e}, {e})";
                    case ValueKind.Float2: return $"float4(({e}).xy, 0.0, 0.0)";
                    case ValueKind.Float3: return $"float4(({e}).xyz, 1.0)";
                    default: return $"float4({e}, {e}, {e}, {e})";
                }
            }

            if (target == ValueKind.Matrix4)
                return v.Kind == ValueKind.Matrix4 ? e : "float4x4(1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1)";
            if (target == ValueKind.Matrix3)
                return v.Kind == ValueKind.Matrix3 ? e : (v.Kind == ValueKind.Matrix4 ? $"((float3x3)({e}))" : "float3x3(1,0,0, 0,1,0, 0,0,1)");
            if (target == ValueKind.Matrix2)
                return v.Kind == ValueKind.Matrix2 ? e : "float2x2(1,0, 0,1)";

            return e;
        }

        public static EvalValue EmitVar(EvalContext ctx, ValueKind kind, string expr, string hint = "v")
        {
            string name = ctx.NextTemp(hint);
            ctx.Statements.Add($"{HlslType(kind)} {name} = {expr};");
            return EvalValue.FromExpr(name, kind);
        }

        public static EvalValue EvaluateBlockInput(EvalContext ctx, ParsedNode blockNode, ValueKind desiredKind, EvalValue fallback)
        {
            if (blockNode == null)
                return fallback;

            ParsedSlot slot = null;
            if (blockNode.Slots.Count > 0)
                slot = blockNode.Slots[0];
            if (slot == null)
                return fallback;

            if (!IsSlotConnected(ctx, blockNode, slot.Id) && !slot.HasExplicitValue)
                return fallback;

            var val = EvaluateInputSlot(ctx, blockNode, slot.Id, desiredKind);
            return EvalValue.FromExpr(Cast(val, desiredKind), desiredKind);
        }

        public static bool IsSlotConnected(EvalContext ctx, ParsedNode node, int slotId)
        {
            return node != null && ctx.Graph.IncomingEdges.ContainsKey((node.ObjectId, slotId));
        }

        public static EvalValue EvaluateInputSlot(EvalContext ctx, ParsedNode node, int slotId, ValueKind? preferredKind = null)
        {
            if (node != null && ctx.Graph.IncomingEdges.TryGetValue((node.ObjectId, slotId), out var src))
            {
                if (ctx.Graph.NodesById.TryGetValue(src.outNodeId, out var srcNode))
                {
                    var val = EvaluateNodeOutput(ctx, srcNode, src.outSlotId);
                    if (preferredKind.HasValue && preferredKind.Value < ValueKind.Texture2D &&
                        val.Kind != ValueKind.Texture2D && val.Kind != ValueKind.Texture2DArray &&
                        val.Kind != ValueKind.Texture3D && val.Kind != ValueKind.Cubemap &&
                        val.Kind != ValueKind.SamplerState && val.Kind != ValueKind.Gradient)
                    {
                        return EvalValue.FromExpr(Cast(val, preferredKind.Value), preferredKind.Value);
                    }
                    return val;
                }
            }

            // Unconnected slot -> use slot's implicit stage input or serialized default value
            ParsedSlot slot = null;
            if (node != null && !node.SlotsById.TryGetValue(slotId, out slot))
            {
                for (int i = 0; i < node.Slots.Count; i++)
                {
                    if (node.Slots[i].SlotType == 0 && node.Slots[i].Id == slotId)
                    {
                        slot = node.Slots[i];
                        break;
                    }
                }
            }

            if (slot != null)
                return EvaluateUnconnectedSlotDefault(ctx, slot, preferredKind);

            ValueKind k = preferredKind ?? ValueKind.Float1;
            if (k == ValueKind.Gradient)
                return EmitGradientFromObject(ctx, null);
            return EvalValue.FromExpr(ZeroLiteral(k), k);
        }

        private static EvalValue EvaluateInputByNameOrId(EvalContext ctx, ParsedNode node, string name, int fallbackId, ValueKind? preferredKind = null)
        {
            if (node != null)
            {
                if (node.SlotsById.ContainsKey(fallbackId))
                    return EvaluateInputSlot(ctx, node, fallbackId, preferredKind);
                for (int i = 0; i < node.Slots.Count; i++)
                {
                    var s = node.Slots[i];
                    if (s.SlotType == 0 &&
                        (string.Equals(s.ShaderOutputName, name, StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(s.DisplayName, name, StringComparison.OrdinalIgnoreCase)))
                    {
                        return EvaluateInputSlot(ctx, node, s.Id, preferredKind);
                    }
                }
            }
            return EvaluateInputSlot(ctx, node, fallbackId, preferredKind);
        }

        private static bool IsVectorKind(ValueKind k)
            => k == ValueKind.Float1 || k == ValueKind.Float2 || k == ValueKind.Float3 || k == ValueKind.Float4;

        private static ValueKind? DynamicCompatKind(ValueKind k)
        {
            if (k == ValueKind.Matrix4) return ValueKind.Float4;
            if (k == ValueKind.Matrix3) return ValueKind.Float3;
            if (k == ValueKind.Matrix2) return ValueKind.Float2;
            return IsVectorKind(k) ? k : (ValueKind?)null;
        }

        private static (EvalValue a, EvalValue b, ValueKind k) EvaluateDynamicPair(EvalContext ctx, ParsedNode node, int id0, int id1)
        {
            bool c0 = IsSlotConnected(ctx, node, id0);
            bool c1 = IsSlotConnected(ctx, node, id1);
            EvalValue a = c0 ? EvaluateInputSlot(ctx, node, id0) : default;
            EvalValue b = c1 ? EvaluateInputSlot(ctx, node, id1) : default;
            ValueKind? pref = null;
            if (c0 && c1)
                pref = MaxVectorKind(a, b);
            else if (c0)
                pref = DynamicCompatKind(a.Kind);
            else if (c1)
                pref = DynamicCompatKind(b.Kind);
            if (!c0) a = EvaluateInputSlot(ctx, node, id0, pref);
            if (!c1) b = EvaluateInputSlot(ctx, node, id1, pref);
            return (a, b, MaxVectorKind(a, b));
        }

        private static (EvalValue a, EvalValue b, EvalValue c, ValueKind k) EvaluateDynamicTriple(EvalContext ctx, ParsedNode node, int id0, int id1, int id2)
        {
            bool c0 = IsSlotConnected(ctx, node, id0);
            bool c1 = IsSlotConnected(ctx, node, id1);
            bool c2 = IsSlotConnected(ctx, node, id2);
            EvalValue a = c0 ? EvaluateInputSlot(ctx, node, id0) : default;
            EvalValue b = c1 ? EvaluateInputSlot(ctx, node, id1) : default;
            EvalValue c = c2 ? EvaluateInputSlot(ctx, node, id2) : default;
            ValueKind? pref = null;
            void Acc(EvalValue v)
            {
                var ck = DynamicCompatKind(v.Kind);
                if (!ck.HasValue) return;
                pref = pref.HasValue ? MaxVectorKind(EvalValue.FromExpr(string.Empty, pref.Value), EvalValue.FromExpr(string.Empty, ck.Value)) : ck.Value;
            }
            if (c0) Acc(a);
            if (c1) Acc(b);
            if (c2) Acc(c);
            if (!c0) a = EvaluateInputSlot(ctx, node, id0, pref);
            if (!c1) b = EvaluateInputSlot(ctx, node, id1, pref);
            if (!c2) c = EvaluateInputSlot(ctx, node, id2, pref);
            return (a, b, c, MaxVectorKind(a, b, c));
        }

        private static EvalValue EvaluateUnconnectedSlotDefault(EvalContext ctx, ParsedSlot slot, ValueKind? preferredKind)
        {
            string shortType = ParsedGraph.GetShortTypeName(slot.TypeName);

            // Implicit mesh/stage inputs on specialized slots (UV, Position, Normal, Tangent, ViewDirection, ScreenPosition, VertexColor)
            if (shortType == "UVMaterialSlot")
                return EvalValue.FromExpr(GetUvExpr(ctx, slot.Channel) + ".xy", ValueKind.Float2);
            if (shortType == "PositionMaterialSlot")
                return EvalValue.FromExpr(GetPositionExpr(ctx, slot.Space), ValueKind.Float3);
            if (shortType == "NormalMaterialSlot")
                return EvalValue.FromExpr(GetNormalExpr(ctx, slot.Space), ValueKind.Float3);
            if (shortType == "TangentMaterialSlot")
                return EvalValue.FromExpr(GetTangentExpr(ctx, slot.Space), ValueKind.Float3);
            if (shortType == "BitangentMaterialSlot")
                return EvalValue.FromExpr(GetBitangentExpr(ctx, slot.Space), ValueKind.Float3);
            if (shortType == "ViewDirectionMaterialSlot")
                return EvalValue.FromExpr(GetViewDirExpr(ctx, slot.Space), ValueKind.Float3);
            if (shortType == "ScreenPositionMaterialSlot")
                return EvalValue.FromExpr(GetScreenPosExpr(ctx, slot.ScreenSpaceType), ValueKind.Float4);
            if (shortType == "VertexColorMaterialSlot")
                return EvalValue.FromExpr("sg_VertexColor", ValueKind.Float4);

            if (slot.Kind == ValueKind.Texture2D || slot.Kind == ValueKind.Cubemap ||
                slot.Kind == ValueKind.Texture3D || slot.Kind == ValueKind.Texture2DArray)
            {
                if (!string.IsNullOrEmpty(slot.TextureGuid))
                {
                    string texName = ctx.RegisterInlineTexture(slot.TextureGuid, slot.Kind, slot.ObjectId ?? string.Empty);
                    return new EvalValue { Expr = texName, Kind = slot.Kind, TextureName = texName, SamplerName = "sampler" + texName };
                }
                return new EvalValue { Expr = "float4(1.0, 1.0, 1.0, 1.0)", Kind = slot.Kind, TextureName = string.Empty, SamplerName = string.Empty };
            }
            if (slot.Kind == ValueKind.SamplerState)
                return new EvalValue { Expr = string.Empty, Kind = ValueKind.SamplerState, SamplerName = string.Empty };
            if (slot.Kind == ValueKind.Gradient)
                return EmitGradientFromObject(ctx, slot.Raw?["m_Value"] ?? slot.Raw?["m_DefaultValue"]);

            ValueKind kind = slot.Kind;
            if (kind == ValueKind.Dynamic)
                kind = preferredKind.HasValue && preferredKind.Value != ValueKind.Dynamic ? preferredKind.Value : slot.DefaultValueKind;
            if (kind == ValueKind.Gradient)
                return EmitGradientFromObject(ctx, slot.Raw?["m_Value"] ?? slot.Raw?["m_DefaultValue"]);

            switch (kind)
            {
                case ValueKind.Bool:
                    return EvalValue.FromExpr(slot.DefaultBool ? "true" : "false", ValueKind.Bool);
                case ValueKind.Float1:
                    return EvalValue.FromExpr(Fmt(slot.DefaultFloat), ValueKind.Float1);
                case ValueKind.Float2:
                    return EvalValue.FromExpr($"float2({Fmt(slot.DefaultVector.x)}, {Fmt(slot.DefaultVector.y)})", ValueKind.Float2);
                case ValueKind.Float3:
                    return EvalValue.FromExpr($"float3({Fmt(slot.DefaultVector.x)}, {Fmt(slot.DefaultVector.y)}, {Fmt(slot.DefaultVector.z)})", ValueKind.Float3);
                case ValueKind.Float4:
                    return EvalValue.FromExpr($"float4({Fmt(slot.DefaultVector.x)}, {Fmt(slot.DefaultVector.y)}, {Fmt(slot.DefaultVector.z)}, {Fmt(slot.DefaultVector.w)})", ValueKind.Float4);
                case ValueKind.Matrix2:
                    return EvalValue.FromExpr("float2x2(1,0, 0,1)", ValueKind.Matrix2);
                case ValueKind.Matrix3:
                    return EvalValue.FromExpr("float3x3(1,0,0, 0,1,0, 0,0,1)", ValueKind.Matrix3);
                case ValueKind.Matrix4:
                    return EvalValue.FromExpr("float4x4(1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1)", ValueKind.Matrix4);
                default:
                    return EvalValue.FromExpr(ZeroLiteral(kind), kind);
            }
        }

        public static string ZeroLiteral(ValueKind k)
        {
            switch (k)
            {
                case ValueKind.Bool: return "false";
                case ValueKind.Float1: return "0.0";
                case ValueKind.Float2: return "float2(0.0, 0.0)";
                case ValueKind.Float3: return "float3(0.0, 0.0, 0.0)";
                case ValueKind.Float4: return "float4(0.0, 0.0, 0.0, 1.0)";
                case ValueKind.Matrix2: return "float2x2(1,0, 0,1)";
                case ValueKind.Matrix3: return "float3x3(1,0,0, 0,1,0, 0,0,1)";
                case ValueKind.Matrix4: return "float4x4(1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1)";
                default: return "0.0";
            }
        }

        private static string GetUvExpr(EvalContext ctx, int channel)
        {
            if (channel == 1) return "sg_UV1";
            if (channel == 2) { ctx.NeedsUv2 = true; return "sg_UV2"; }
            if (channel == 3) { ctx.NeedsUv3 = true; return "sg_UV3"; }
            return "sg_UV0";
        }

        private static string GetPositionExpr(EvalContext ctx, int space)
        {
            // 0=Object, 1=View, 2=World, 3=Tangent, 4=AbsoluteWorld
            switch (space)
            {
                case 0: return "sg_PositionOS";
                case 1: return "TransformWorldToView(sg_PositionWS)";
                case 3: return "TransformWorldToTangent(sg_PositionWS, sg_TangentToWorld)";
                case 4: return "sg_PositionWS";
                default: return "sg_PositionWS";
            }
        }

        private static string GetNormalExpr(EvalContext ctx, int space)
        {
            switch (space)
            {
                case 0: return "sg_NormalOS";
                case 1: return "TransformWorldToViewDir(sg_NormalWS, true)";
                case 3: return "float3(0.0, 0.0, 1.0)";
                default: return "sg_NormalWS";
            }
        }

        private static string GetTangentExpr(EvalContext ctx, int space)
        {
            switch (space)
            {
                case 0: return "sg_TangentOS";
                case 1: return "TransformWorldToViewDir(sg_TangentWS, true)";
                case 3: return "float3(1.0, 0.0, 0.0)";
                default: return "sg_TangentWS";
            }
        }

        private static string GetBitangentExpr(EvalContext ctx, int space)
        {
            switch (space)
            {
                case 0: return "SafeNormalize(cross(sg_NormalOS, sg_TangentOS))";
                case 1: return "TransformWorldToViewDir(sg_BitangentWS, true)";
                case 3: return "float3(0.0, 1.0, 0.0)";
                default: return "sg_BitangentWS";
            }
        }

        private static string GetViewDirExpr(EvalContext ctx, int space)
        {
            switch (space)
            {
                case 0: return "TransformWorldToObjectDir(sg_ViewDirWS, true)";
                case 1: return "TransformWorldToViewDir(sg_ViewDirWS, true)";
                case 3: return "TransformWorldToTangentDir(sg_ViewDirWS, sg_TangentToWorld, true)";
                default: return "sg_ViewDirWS";
            }
        }

        private static string GetScreenPosExpr(EvalContext ctx, int screenSpaceType)
        {
            ctx.NeedsScreenPos = true;
            // 0=Default(NDC), 1=Raw, 2=Center, 3=Tiled, 4=Pixel
            switch (screenSpaceType)
            {
                case 1: return "sg_ScreenPosRaw";
                case 2: return "float4(sg_NDCPos.xy * 2.0 - 1.0, 0.0, 0.0)";
                case 3: return "frac(float4((sg_NDCPos.x * 2.0 - 1.0) * (_ScreenParams.x / _ScreenParams.y), sg_NDCPos.y * 2.0 - 1.0, 0.0, 0.0))";
                case 4: return "float4(sg_PixelPos.xy, 0.0, 0.0)";
                default: return "float4(sg_NDCPos.xy, 0.0, 0.0)";
            }
        }

        public static EvalValue EvaluateNodeOutput(EvalContext ctx, ParsedNode node, int outSlotId)
        {
            if (node == null)
                return EvalValue.FromExpr("0.0", ValueKind.Float1);

            if (ctx.TryGetMemo(node.ObjectId, outSlotId, out var cached))
                return cached;

            if (!ctx.EnterNode(node.ObjectId))
                return EvalValue.FromExpr("0.0", ValueKind.Float1); // cycle guard

            EvalValue result;
            try
            {
                result = EvaluateNodeCore(ctx, node, outSlotId);
            }
            finally
            {
                ctx.LeaveNode(node.ObjectId);
            }

            ctx.SetMemo(node.ObjectId, outSlotId, result);
            return result;
        }

        private static EvalValue EvaluateNodeCore(EvalContext ctx, ParsedNode node, int outSlotId)
        {
            string t = node.ShortTypeName;

            // 1. Passthrough nodes
            if (t == "RedirectNodeData" || t == "PreviewNode")
            {
                int inId = FindFirstInputSlotId(node, 0);
                return EvaluateInputSlot(ctx, node, inId);
            }

            // 2. Properties
            if (t == "PropertyNode")
                return EvalPropertyNode(ctx, node);

            // 3. SubGraph inlining
            if (t == "SubGraphNode")
                return EvalSubGraphNode(ctx, node, outSlotId);

            // 4. CustomFunctionNode (String or File)
            if (t == "CustomFunctionNode")
                return EvalCustomFunctionNode(ctx, node, outSlotId);

            // 5. Keywords & Dropdowns
            if (t == "KeywordNode")
                return EvalKeywordNode(ctx, node, outSlotId);
            if (t == "DropdownNode")
                return EvalDropdownNode(ctx, node);

            // 6. Texture & Sampler Sampling
            switch (t)
            {
                case "SampleTexture2DNode": return EvalSampleTexture2D(ctx, node, outSlotId, useLod: false);
                case "SampleTexture2DLODNode": return EvalSampleTexture2D(ctx, node, outSlotId, useLod: true);
                case "TriplanarNode": return EvalTriplanarNode(ctx, node);
                case "SampleTexture2DArrayNode": return EvalSampleTexture2DArray(ctx, node, outSlotId);
                case "SampleTexture3DNode": return EvalSampleTexture3D(ctx, node, outSlotId);
                case "SampleCubemapNode":
                case "SampleRawCubemapNode": return EvalSampleCubemap(ctx, node, outSlotId);
                case "SamplerStateNode": return EvalSamplerStateNode(ctx, node);
                case "Texture2DAssetNode": return EvalTextureAssetNode(ctx, node, ValueKind.Texture2D);
                case "Texture2DArrayAssetNode": return EvalTextureAssetNode(ctx, node, ValueKind.Texture2DArray);
                case "Texture3DAssetNode": return EvalTextureAssetNode(ctx, node, ValueKind.Texture3D);
                case "CubemapAssetNode": return EvalTextureAssetNode(ctx, node, ValueKind.Cubemap);
                case "Texture2DPropertiesNode":
                case "SplitTextureTransformNode":
                    return EvalTexture2DProperties(ctx, node, outSlotId);
                case "URPSampleBufferNode":
                    return EvalUrpSampleBuffer(ctx, node);
            }

            // 7. Geometry / Scene / Built-in Inputs
            switch (t)
            {
                case "UVNode":
                {
                    int ch = node.Raw["m_OutputChannel"]?.AsInt(0) ?? 0;
                    return EvalValue.FromExpr(GetUvExpr(ctx, ch), ValueKind.Float4);
                }
                case "PositionNode":
                {
                    int sp = ReadNodeSpace(node, 2);
                    return EvalValue.FromExpr(GetPositionExpr(ctx, sp), ValueKind.Float3);
                }
                case "NormalVectorNode":
                {
                    int sp = ReadNodeSpace(node, 2);
                    return EvalValue.FromExpr(GetNormalExpr(ctx, sp), ValueKind.Float3);
                }
                case "TangentVectorNode":
                {
                    int sp = ReadNodeSpace(node, 2);
                    return EvalValue.FromExpr(GetTangentExpr(ctx, sp), ValueKind.Float3);
                }
                case "BitangentVectorNode":
                {
                    int sp = ReadNodeSpace(node, 2);
                    return EvalValue.FromExpr(GetBitangentExpr(ctx, sp), ValueKind.Float3);
                }
                case "ViewDirectionNode":
                case "ViewVectorNode":
                {
                    int sp = ReadNodeSpace(node, 2);
                    return EvalValue.FromExpr(GetViewDirExpr(ctx, sp), ValueKind.Float3);
                }
                case "ScreenPositionNode":
                {
                    int sst = node.Raw["m_ScreenSpaceType"]?.AsInt(0) ?? 0;
                    return EvalValue.FromExpr(GetScreenPosExpr(ctx, sst), ValueKind.Float4);
                }
                case "VertexColorNode":
                    return EvalValue.FromExpr("sg_VertexColor", ValueKind.Float4);
                case "TimeNode":
                    return EvalTimeNode(ctx, outSlotId);
                case "ObjectNode":
                    return EvalObjectNode(outSlotId);
                case "CameraNode":
                    return EvalCameraNode(outSlotId);
                case "ScreenNode":
                    return outSlotId == 1
                        ? EvalValue.FromExpr("_ScreenParams.y", ValueKind.Float1)
                        : EvalValue.FromExpr("_ScreenParams.x", ValueKind.Float1);
                case "IsFrontFaceNode":
                    ctx.NeedsFrontFace = true;
                    return EvalValue.FromExpr("sg_IsFrontFace", ValueKind.Bool);
                case "SceneColorNode":
                case "HDSceneColorNode":
                {
                    ctx.NeedsSceneColor = true;
                    ctx.NeedsScreenPos = true;
                    string uvExpr = EvaluateScreenUvInput(ctx, node, 1);
                    return EmitVar(ctx, ValueKind.Float3, $"SHADERGRAPH_SAMPLE_SCENE_COLOR(({uvExpr}))", "sc");
                }
                case "CustomInterpolatorNode":
                {
                    string ciName = node.Raw?["customBlockNodeName"]?.AsString() ?? string.Empty;
                    if (string.IsNullOrEmpty(ciName) && node.SlotsById.TryGetValue(outSlotId, out var ciSlot))
                        ciName = !string.IsNullOrEmpty(ciSlot.ShaderOutputName) ? ciSlot.ShaderOutputName : (ciSlot.DisplayName ?? string.Empty);
                    if (!string.IsNullOrEmpty(ciName) && ctx.CustomInterpolators != null &&
                        ctx.CustomInterpolators.TryGetValue(ciName, out var ci))
                    {
                        return EvalValue.FromExpr(ci.fieldName, ci.kind);
                    }
                    // Semantic fallback if vertex block wasn't present
                    if (ciName.IndexOf("Normal", StringComparison.OrdinalIgnoreCase) >= 0)
                        return EvalValue.FromExpr("sg_NormalWS", ValueKind.Float3);
                    if (ciName.IndexOf("Bitangent", StringComparison.OrdinalIgnoreCase) >= 0)
                        return EvalValue.FromExpr("sg_BitangentWS", ValueKind.Float3);
                    if (ciName.IndexOf("Tangent", StringComparison.OrdinalIgnoreCase) >= 0)
                        return EvalValue.FromExpr("sg_TangentWS", ValueKind.Float3);
                    return EvalValue.FromExpr("float4(0.0, 0.0, 0.0, 0.0)", ValueKind.Float4);
                }
                case "SceneDepthNode":
                {
                    ctx.NeedsSceneDepth = true;
                    ctx.NeedsScreenPos = true;
                    string uvExpr = EvaluateScreenUvInput(ctx, node, 1);
                    int mode = node.Raw["m_DepthSamplingMode"]?.AsInt(0) ?? 0;
                    string rawExpr = $"SHADERGRAPH_SAMPLE_SCENE_DEPTH(({uvExpr}))";
                    if (mode == 1) // Raw
                        return EmitVar(ctx, ValueKind.Float1, rawExpr, "sd");
                    if (mode == 2) // Eye
                        return EmitVar(ctx, ValueKind.Float1, $"LinearEyeDepth({rawExpr}, _ZBufferParams)", "sd");
                    return EmitVar(ctx, ValueKind.Float1, $"Linear01Depth({rawExpr}, _ZBufferParams)", "sd");
                }
                case "SceneDepthDifferenceNode":
                {
                    ctx.NeedsSceneDepth = true;
                    ctx.NeedsScreenPos = true;
                    string uvExpr = EvaluateScreenUvInput(ctx, node, 1);
                    return EmitVar(ctx, ValueKind.Float1, $"max(0.0, LinearEyeDepth(SHADERGRAPH_SAMPLE_SCENE_DEPTH(({uvExpr})), _ZBufferParams) - sg_ScreenPosRaw.w)", "sdd");
                }
                case "MainLightDirectionNode":
                    return EvalValue.FromExpr("_MainLightPosition.xyz", ValueKind.Float3);
                case "AmbientNode":
                    if (outSlotId == 1) return EvalValue.FromExpr("unity_AmbientEquator.rgb", ValueKind.Float3);
                    if (outSlotId == 2) return EvalValue.FromExpr("unity_AmbientGround.rgb", ValueKind.Float3);
                    return EvalValue.FromExpr("unity_AmbientSky.rgb", ValueKind.Float3);
                case "FogNode":
                    if (outSlotId == 1) return EvalValue.FromExpr("unity_FogColor", ValueKind.Float4);
                    return EvalValue.FromExpr("sg_FogFactor", ValueKind.Float1);
                case "BakedGINode":
                    return EvalValue.FromExpr("SampleSH((half3)sg_NormalWS)", ValueKind.Float3);
                case "TransformationMatrixNode":
                    return EvalTransformationMatrix(node);
            }

            // 8. Constant / Literal Nodes
            switch (t)
            {
                case "Vector1Node":
                {
                    if (IsSlotConnected(ctx, node, 1))
                        return EvaluateInputSlot(ctx, node, 1, ValueKind.Float1);
                    if (node.SlotsById.TryGetValue(1, out var v1Slot) && v1Slot.HasExplicitValue)
                        return EvalValue.FromExpr(Fmt(v1Slot.DefaultFloat), ValueKind.Float1);
                    if (node.Raw["m_Value"] != null)
                        return EvalValue.FromExpr(Fmt(node.Raw["m_Value"].AsFloat(0f)), ValueKind.Float1);
                    return EvalValue.FromExpr("0.0", ValueKind.Float1);
                }
                case "IntegerNode":
                {
                    if (IsSlotConnected(ctx, node, 1))
                        return EvaluateInputSlot(ctx, node, 1, ValueKind.Float1);
                    if (node.Raw["m_Value"] != null)
                        return EvalValue.FromExpr(Fmt(node.Raw["m_Value"].AsFloat(0f)), ValueKind.Float1);
                    if (node.SlotsById.TryGetValue(1, out var intSlot) && intSlot.HasExplicitValue)
                        return EvalValue.FromExpr(Fmt(intSlot.DefaultFloat), ValueKind.Float1);
                    return EvalValue.FromExpr("0.0", ValueKind.Float1);
                }
                case "SliderNode":
                {
                    var vec = node.Raw["m_Value"]?.AsVector4(Vector4.zero) ?? Vector4.zero;
                    float f = node.Raw["m_Value"]?.Kind == JsonKind.Number ? node.Raw["m_Value"].AsFloat(0f) : vec.x;
                    return EvalValue.FromExpr(Fmt(f), ValueKind.Float1);
                }
                case "Vector2Node":
                {
                    var nodeVec = node.Raw["m_Value"]?.AsVector4(Vector4.zero) ?? Vector4.zero;
                    string x = (IsSlotConnected(ctx, node, 1) || (node.SlotsById.TryGetValue(1, out var s1) && s1.HasExplicitValue))
                        ? Cast(EvaluateInputSlot(ctx, node, 1, ValueKind.Float1), ValueKind.Float1) : Fmt(nodeVec.x);
                    string y = (IsSlotConnected(ctx, node, 2) || (node.SlotsById.TryGetValue(2, out var s2) && s2.HasExplicitValue))
                        ? Cast(EvaluateInputSlot(ctx, node, 2, ValueKind.Float1), ValueKind.Float1) : Fmt(nodeVec.y);
                    return EmitVar(ctx, ValueKind.Float2, $"float2({x}, {y})", "v2");
                }
                case "Vector3Node":
                {
                    var nodeVec = node.Raw["m_Value"]?.AsVector4(Vector4.zero) ?? Vector4.zero;
                    string x = (IsSlotConnected(ctx, node, 1) || (node.SlotsById.TryGetValue(1, out var s1) && s1.HasExplicitValue))
                        ? Cast(EvaluateInputSlot(ctx, node, 1, ValueKind.Float1), ValueKind.Float1) : Fmt(nodeVec.x);
                    string y = (IsSlotConnected(ctx, node, 2) || (node.SlotsById.TryGetValue(2, out var s2) && s2.HasExplicitValue))
                        ? Cast(EvaluateInputSlot(ctx, node, 2, ValueKind.Float1), ValueKind.Float1) : Fmt(nodeVec.y);
                    string z = (IsSlotConnected(ctx, node, 3) || (node.SlotsById.TryGetValue(3, out var s3) && s3.HasExplicitValue))
                        ? Cast(EvaluateInputSlot(ctx, node, 3, ValueKind.Float1), ValueKind.Float1) : Fmt(nodeVec.z);
                    return EmitVar(ctx, ValueKind.Float3, $"float3({x}, {y}, {z})", "v3");
                }
                case "Vector4Node":
                {
                    var nodeVec = node.Raw["m_Value"]?.AsVector4(Vector4.zero) ?? Vector4.zero;
                    string x = (IsSlotConnected(ctx, node, 1) || (node.SlotsById.TryGetValue(1, out var s1) && s1.HasExplicitValue))
                        ? Cast(EvaluateInputSlot(ctx, node, 1, ValueKind.Float1), ValueKind.Float1) : Fmt(nodeVec.x);
                    string y = (IsSlotConnected(ctx, node, 2) || (node.SlotsById.TryGetValue(2, out var s2) && s2.HasExplicitValue))
                        ? Cast(EvaluateInputSlot(ctx, node, 2, ValueKind.Float1), ValueKind.Float1) : Fmt(nodeVec.y);
                    string z = (IsSlotConnected(ctx, node, 3) || (node.SlotsById.TryGetValue(3, out var s3) && s3.HasExplicitValue))
                        ? Cast(EvaluateInputSlot(ctx, node, 3, ValueKind.Float1), ValueKind.Float1) : Fmt(nodeVec.z);
                    string w = (IsSlotConnected(ctx, node, 4) || (node.SlotsById.TryGetValue(4, out var s4) && s4.HasExplicitValue))
                        ? Cast(EvaluateInputSlot(ctx, node, 4, ValueKind.Float1), ValueKind.Float1) : Fmt(nodeVec.w);
                    return EmitVar(ctx, ValueKind.Float4, $"float4({x}, {y}, {z}, {w})", "v4");
                }
                case "ColorNode":
                {
                    var col = node.Raw["m_Color"]?["color"]?.AsVector4(new Vector4(1, 1, 1, 1))
                              ?? node.Raw["m_Color"]?.AsVector4(new Vector4(1, 1, 1, 1))
                              ?? new Vector4(1, 1, 1, 1);
                    return EvalValue.FromExpr($"float4({Fmt(col.x)}, {Fmt(col.y)}, {Fmt(col.z)}, {Fmt(col.w)})", ValueKind.Float4);
                }
                case "BooleanNode":
                {
                    bool b = (node.Raw["m_Predicate"] ?? node.Raw["m_Value"])?.AsBool(false) ?? false;
                    return EvalValue.FromExpr(b ? "true" : "false", ValueKind.Bool);
                }
                case "ConstantNode":
                {
                    int ct = node.Raw["m_Constant"]?.AsInt(0) ?? 0;
                    float cv = ct == 1 ? 6.2831853f : (ct == 2 ? 1.618034f : (ct == 3 ? 2.7182818f : (ct == 4 ? 1.4142135f : 3.1415927f)));
                    return EvalValue.FromExpr(Fmt(cv), ValueKind.Float1);
                }
                case "Matrix2Node":
                case "Matrix3Node":
                case "Matrix4Node":
                    return EvalMatrixLiteral(node, t);
            }

            // 9. Math / Arithmetic / Interpolation / Vector / Trig / Derivatives
            switch (t)
            {
                case "AddNode": return EvalBinaryOp(ctx, node, "+", "add");
                case "SubtractNode": return EvalBinaryOp(ctx, node, "-", "sub");
                case "MultiplyNode": return EvalMultiplyNode(ctx, node);
                case "DivideNode": return EvalDivideNode(ctx, node);
                case "PowerNode": return EvalPowerNode(ctx, node);
                case "ModuloNode": return EvalBinaryFunc(ctx, node, "fmod", "mod");
                case "MinimumNode": return EvalBinaryFunc(ctx, node, "min", "min");
                case "MaximumNode": return EvalBinaryFunc(ctx, node, "max", "max");
                case "StepNode": return EvalStepNode(ctx, node);
                case "LerpNode": return EvalLerpNode(ctx, node);
                case "InverseLerpNode": return EvalInverseLerpNode(ctx, node);
                case "SmoothstepNode": return EvalSmoothstepNode(ctx, node);
                case "ClampNode": return EvalClampNode(ctx, node);
                case "RemapNode": return EvalRemapNode(ctx, node);
                case "SaturateNode": return EvalUnaryFunc(ctx, node, "saturate", "sat");
                case "AbsoluteNode": return EvalUnaryFunc(ctx, node, "abs", "abs");
                case "FloorNode": return EvalUnaryFunc(ctx, node, "floor", "flr");
                case "CeilingNode": return EvalUnaryFunc(ctx, node, "ceil", "ceil");
                case "RoundNode": return EvalUnaryFunc(ctx, node, "round", "rnd");
                case "TruncateNode": return EvalUnaryFunc(ctx, node, "trunc", "trnc");
                case "FractionNode": return EvalUnaryFunc(ctx, node, "frac", "frac");
                case "SignNode": return EvalUnaryFunc(ctx, node, "sign", "sgn");
                case "SquareRootNode": return EvalSafeSqrt(ctx, node);
                case "ReciprocalSquareRootNode": return EvalSafeRsqrt(ctx, node);
                case "ReciprocalNode": return EvalReciprocal(ctx, node);
                case "NegateNode": return EvalUnaryExpr(ctx, node, e => $"-({e})", "neg");
                case "OneMinusNode": return EvalUnaryExpr(ctx, node, e => $"(1.0 - ({e}))", "om");
                case "ExponentialNode":
                {
                    int b = (node.Raw["m_ExponentialBase"] ?? node.Raw["m_Base"])?.AsInt(0) ?? 0;
                    return EvalUnaryFunc(ctx, node, b == 1 ? "exp2" : "exp", "exp");
                }
                case "LogNode":
                {
                    int b = (node.Raw["m_LogBase"] ?? node.Raw["m_Base"])?.AsInt(0) ?? 0;
                    string fn = b == 1 ? "log2" : (b == 2 ? "log10" : "log");
                    var a = EvaluateInputSlot(ctx, node, 0);
                    return EmitVar(ctx, a.Kind, $"{fn}(max({a.Expr}, {SplatLiteral(1e-6f, a.Kind)}))", "log");
                }
                case "SineNode": return EvalUnaryFunc(ctx, node, "sin", "sin");
                case "CosineNode": return EvalUnaryFunc(ctx, node, "cos", "cos");
                case "TangentNode": return EvalUnaryFunc(ctx, node, "tan", "tan");
                case "ArcsineNode":
                {
                    var a = EvaluateInputSlot(ctx, node, 0);
                    return EmitVar(ctx, a.Kind, $"asin(clamp({a.Expr}, {SplatLiteral(-1f, a.Kind)}, {SplatLiteral(1f, a.Kind)}))", "asin");
                }
                case "ArccosineNode":
                {
                    var a = EvaluateInputSlot(ctx, node, 0);
                    return EmitVar(ctx, a.Kind, $"acos(clamp({a.Expr}, {SplatLiteral(-1f, a.Kind)}, {SplatLiteral(1f, a.Kind)}))", "acos");
                }
                case "ArctangentNode": return EvalUnaryFunc(ctx, node, "atan", "atan");
                case "Arctangent2Node": return EvalBinaryFunc(ctx, node, "atan2", "atan2");
                case "HyperbolicSineNode": return EvalUnaryFunc(ctx, node, "sinh", "sinh");
                case "HyperbolicCosineNode": return EvalUnaryFunc(ctx, node, "cosh", "cosh");
                case "HyperbolicTangentNode": return EvalUnaryFunc(ctx, node, "tanh", "tanh");
                case "DegreesToRadiansNode": return EvalUnaryFunc(ctx, node, "radians", "rad");
                case "RadiansToDegreesNode": return EvalUnaryFunc(ctx, node, "degrees", "deg");
                case "DotProductNode":
                {
                    var (a, b, k) = EvaluateDynamicPair(ctx, node, 0, 1);
                    return EmitVar(ctx, ValueKind.Float1, $"dot({Cast(a, k)}, {Cast(b, k)})", "dp");
                }
                case "CrossProductNode":
                {
                    var a = EvaluateInputSlot(ctx, node, 0, ValueKind.Float3);
                    var b = EvaluateInputSlot(ctx, node, 1, ValueKind.Float3);
                    return EmitVar(ctx, ValueKind.Float3, $"cross({Cast(a, ValueKind.Float3)}, {Cast(b, ValueKind.Float3)})", "cp");
                }
                case "NormalizeNode":
                {
                    var a = EvaluateInputSlot(ctx, node, 0);
                    return EmitVar(ctx, a.Kind, a.Kind == ValueKind.Float1 ? "sign(" + a.Expr + ")" : $"({a.Expr}) / max(length({a.Expr}), 1e-5)", "nrm");
                }
                case "LengthNode":
                {
                    var a = EvaluateInputSlot(ctx, node, 0);
                    return EmitVar(ctx, ValueKind.Float1, a.Kind == ValueKind.Float1 ? $"abs({a.Expr})" : $"length({a.Expr})", "len");
                }
                case "DistanceNode":
                {
                    var (a, b, k) = EvaluateDynamicPair(ctx, node, 0, 1);
                    return EmitVar(ctx, ValueKind.Float1, $"distance({Cast(a, k)}, {Cast(b, k)})", "dist");
                }
                case "ReflectionNode":
                {
                    var (i, n, k) = EvaluateDynamicPair(ctx, node, 0, 1);
                    return EmitVar(ctx, k, $"reflect({Cast(i, k)}, {Cast(n, k)})", "refl");
                }
                case "RefractNode":
                {
                    var (i, n, k) = EvaluateDynamicPair(ctx, node, 0, 1);
                    var ior = EvaluateInputSlot(ctx, node, 2, ValueKind.Float1);
                    return EmitVar(ctx, k, $"refract({Cast(i, k)}, {Cast(n, k)}, {Cast(ior, ValueKind.Float1)})", "refr");
                }
                case "ProjectionNode":
                {
                    var (a, b, k) = EvaluateDynamicPair(ctx, node, 0, 1);
                    string ae = Cast(a, k), be = Cast(b, k);
                    return EmitVar(ctx, k, $"({be} * (dot({ae}, {be}) / max(dot({be}, {be}), 1e-5)))", "proj");
                }
                case "RejectionNode":
                {
                    var (a, b, k) = EvaluateDynamicPair(ctx, node, 0, 1);
                    string ae = Cast(a, k), be = Cast(b, k);
                    return EmitVar(ctx, k, $"({ae} - {be} * (dot({ae}, {be}) / max(dot({be}, {be}), 1e-5)))", "rej");
                }
                case "RotateAboutAxisNode":
                    return EvalRotateAboutAxis(ctx, node);
                case "TransformNode":
                    return EvalTransformNode(ctx, node);
                case "DDXNode":
                {
                    var a = EvaluateInputSlot(ctx, node, 0);
                    return ctx.Stage == EvalStage.Fragment
                        ? EmitVar(ctx, a.Kind, $"ddx({a.Expr})", "ddx")
                        : EvalValue.FromExpr(ZeroLiteral(a.Kind), a.Kind);
                }
                case "DDYNode":
                {
                    var a = EvaluateInputSlot(ctx, node, 0);
                    return ctx.Stage == EvalStage.Fragment
                        ? EmitVar(ctx, a.Kind, $"ddy({a.Expr})", "ddy")
                        : EvalValue.FromExpr(ZeroLiteral(a.Kind), a.Kind);
                }
                case "DDXYNode":
                {
                    var a = EvaluateInputSlot(ctx, node, 0);
                    return ctx.Stage == EvalStage.Fragment
                        ? EmitVar(ctx, a.Kind, $"(abs(ddx({a.Expr})) + abs(ddy({a.Expr})))", "ddxy")
                        : EvalValue.FromExpr(ZeroLiteral(a.Kind), a.Kind);
                }
                case "FresnelNode":
                {
                    string nv = IsSlotConnected(ctx, node, 0) ? Cast(EvaluateInputSlot(ctx, node, 0, ValueKind.Float3), ValueKind.Float3) : "sg_NormalWS";
                    string vv = IsSlotConnected(ctx, node, 1) ? Cast(EvaluateInputSlot(ctx, node, 1, ValueKind.Float3), ValueKind.Float3) : "sg_ViewDirWS";
                    string pv = (IsSlotConnected(ctx, node, 2) || (node.SlotsById.TryGetValue(2, out var sp2) && sp2.HasExplicitValue))
                        ? Cast(EvaluateInputSlot(ctx, node, 2, ValueKind.Float1), ValueKind.Float1) : "1.0";
                    return EmitVar(ctx, ValueKind.Float1,
                        $"pow(saturate(1.0 - saturate(dot(SafeNormalize({nv}), SafeNormalize({vv})))), max({pv}, 0.0001))",
                        "fresnel");
                }
                case "PosterizeNode":
                {
                    var (a, steps, k) = EvaluateDynamicPair(ctx, node, 0, 1);
                    string st = $"max({Cast(steps, k)}, {SplatLiteral(1e-5f, k)})";
                    return EmitVar(ctx, k, $"(floor({Cast(a, k)} / (1.0 / {st})) * (1.0 / {st}))", "post");
                }
                case "SphereMaskNode":
                {
                    var (coords, center, k) = EvaluateDynamicPair(ctx, node, 0, 1);
                    var radius = EvaluateInputSlot(ctx, node, 2, ValueKind.Float1);
                    var hardness = EvaluateInputSlot(ctx, node, 3, ValueKind.Float1);
                    string r = Cast(radius, ValueKind.Float1);
                    string h = Cast(hardness, ValueKind.Float1);
                    return EmitVar(ctx, ValueKind.Float1,
                        $"saturate(1.0 - saturate((distance({Cast(coords, k)}, {Cast(center, k)}) - {r}) / max(1.0 - {h}, 1e-5)))",
                        "smask");
                }
                case "DitherNode":
                    return EvalDitherNode(ctx, node);
            }

            // 10. Channel Operations
            switch (t)
            {
                case "SplitNode": return EvalSplitNode(ctx, node, outSlotId);
                case "CombineNode": return EvalCombineNode(ctx, node, outSlotId);
                case "SwizzleNode": return EvalSwizzleNode(ctx, node);
                case "ChannelMaskNode": return EvalChannelMaskNode(ctx, node);
                case "FlipNode": return EvalFlipNode(ctx, node);
            }

            // 11. UV Operations
            switch (t)
            {
                case "TilingAndOffsetNode":
                {
                    string uv = IsSlotConnected(ctx, node, 0) ? Cast(EvaluateInputSlot(ctx, node, 0, ValueKind.Float2), ValueKind.Float2) : "sg_UV0.xy";
                    string tiling = (IsSlotConnected(ctx, node, 1) || (node.SlotsById.TryGetValue(1, out var st1) && st1.HasExplicitValue))
                        ? Cast(EvaluateInputSlot(ctx, node, 1, ValueKind.Float2), ValueKind.Float2) : "float2(1.0, 1.0)";
                    string offset = (IsSlotConnected(ctx, node, 2) || (node.SlotsById.TryGetValue(2, out var st2) && st2.HasExplicitValue))
                        ? Cast(EvaluateInputSlot(ctx, node, 2, ValueKind.Float2), ValueKind.Float2) : "float2(0.0, 0.0)";
                    return EmitVar(ctx, ValueKind.Float2, $"({uv} * {tiling} + {offset})", "tuv");
                }
                case "RotateNode": return EvalRotateUvNode(ctx, node);
                case "FlipbookNode": return EvalFlipbookNode(ctx, node);
                case "PolarCoordinatesNode": return EvalPolarCoordinatesNode(ctx, node);
                case "RadialShearNode": return EvalRadialShearNode(ctx, node);
                case "TwirlNode": return EvalTwirlNode(ctx, node);
                case "SpherizeNode": return EvalSpherizeNode(ctx, node);
            }

            // 12. Logic / Branch / Comparison
            switch (t)
            {
                case "BranchNode":
                {
                    var pred = EvaluateInputSlot(ctx, node, 0, ValueKind.Bool);
                    var (tVal, fVal, k) = EvaluateDynamicPair(ctx, node, 1, 2);
                    return EmitVar(ctx, k, $"(({Cast(pred, ValueKind.Bool)}) ? ({Cast(tVal, k)}) : ({Cast(fVal, k)}))", "br");
                }
                case "ComparisonNode": return EvalComparisonNode(ctx, node);
                case "AndNode":
                {
                    var a = EvaluateInputSlot(ctx, node, 0, ValueKind.Bool);
                    var b = EvaluateInputSlot(ctx, node, 1, ValueKind.Bool);
                    return EmitVar(ctx, ValueKind.Bool, $"(({Cast(a, ValueKind.Bool)}) && ({Cast(b, ValueKind.Bool)}))", "and");
                }
                case "OrNode":
                {
                    var a = EvaluateInputSlot(ctx, node, 0, ValueKind.Bool);
                    var b = EvaluateInputSlot(ctx, node, 1, ValueKind.Bool);
                    return EmitVar(ctx, ValueKind.Bool, $"(({Cast(a, ValueKind.Bool)}) || ({Cast(b, ValueKind.Bool)}))", "or");
                }
                case "NandNode":
                {
                    var a = EvaluateInputSlot(ctx, node, 0, ValueKind.Bool);
                    var b = EvaluateInputSlot(ctx, node, 1, ValueKind.Bool);
                    return EmitVar(ctx, ValueKind.Bool, $"!(({Cast(a, ValueKind.Bool)}) && ({Cast(b, ValueKind.Bool)}))", "nand");
                }
                case "NotNode":
                {
                    var a = EvaluateInputSlot(ctx, node, 0, ValueKind.Bool);
                    return EmitVar(ctx, ValueKind.Bool, $"!({Cast(a, ValueKind.Bool)})", "not");
                }
                case "AllNode":
                {
                    var a = EvaluateInputSlot(ctx, node, 0);
                    return EmitVar(ctx, ValueKind.Bool, $"all({a.Expr})", "all");
                }
                case "AnyNode":
                {
                    var a = EvaluateInputSlot(ctx, node, 0);
                    return EmitVar(ctx, ValueKind.Bool, $"any({a.Expr})", "any");
                }
                case "IsNanNode":
                {
                    var a = EvaluateInputSlot(ctx, node, 0, ValueKind.Float1);
                    return EmitVar(ctx, ValueKind.Bool, $"isnan({Cast(a, ValueKind.Float1)})", "isnan");
                }
                case "IsInfiniteNode":
                {
                    var a = EvaluateInputSlot(ctx, node, 0, ValueKind.Float1);
                    return EmitVar(ctx, ValueKind.Bool, $"isinf({Cast(a, ValueKind.Float1)})", "isinf");
                }
            }

            // 13. Procedural Noise & Shapes & Waves
            switch (t)
            {
                case "NoiseNode": return EvalSimpleNoise(ctx, node);
                case "GradientNoiseNode": return EvalGradientNoise(ctx, node);
                case "VoronoiNode": return EvalVoronoi(ctx, node, outSlotId);
                case "RandomRangeNode": return EvalRandomRange(ctx, node);
                case "CheckerboardNode": return EvalCheckerboard(ctx, node);
                case "EllipseNode": return EvalEllipse(ctx, node);
                case "RectangleNode":
                case "RoundedRectangleNode": return EvalRectangle(ctx, node);
                case "NoiseSineWaveNode":
                case "SawtoothWaveNode":
                case "SquareWaveNode":
                case "TriangleWaveNode":
                    return EvalWaveNode(ctx, node, t);
            }

            // 14. Color & Artistic Nodes
            switch (t)
            {
                case "BlendNode": return EvalBlendNode(ctx, node);
                case "SaturationNode": return EvalSaturationNode(ctx, node);
                case "ContrastNode": return EvalContrastNode(ctx, node);
                case "HueNode": return EvalHueNode(ctx, node);
                case "InvertColorsNode": return EvalInvertColorsNode(ctx, node);
                case "ReplaceColorNode": return EvalReplaceColorNode(ctx, node);
                case "ColorMaskNode": return EvalColorMaskNode(ctx, node);
                case "ColorspaceConversionNode": return EvalColorspaceConversion(ctx, node);
                case "ChannelMixerNode": return EvalChannelMixer(ctx, node);
                case "WhiteBalanceNode":
                {
                    var a = EvaluateInputSlot(ctx, node, 0, ValueKind.Float3);
                    return a;
                }
            }

            // 15. Normal Operations
            switch (t)
            {
                case "NormalStrengthNode":
                {
                    string nv = IsSlotConnected(ctx, node, 0) ? Cast(EvaluateInputSlot(ctx, node, 0, ValueKind.Float3), ValueKind.Float3) : "float3(0.0, 0.0, 1.0)";
                    string sv = (IsSlotConnected(ctx, node, 1) || (node.SlotsById.TryGetValue(1, out var sns) && sns.HasExplicitValue))
                        ? Cast(EvaluateInputSlot(ctx, node, 1, ValueKind.Float1), ValueKind.Float1) : "1.0";
                    return EmitVar(ctx, ValueKind.Float3,
                        $"SafeNormalize(float3(({nv}).xy * ({sv}), lerp(1.0, ({nv}).z, saturate({sv}))))",
                        "nstr");
                }
                case "NormalBlendNode":
                {
                    var a = EvaluateInputSlot(ctx, node, 0, ValueKind.Float3);
                    var b = EvaluateInputSlot(ctx, node, 1, ValueKind.Float3);
                    string av = Cast(a, ValueKind.Float3);
                    string bv = Cast(b, ValueKind.Float3);
                    return EmitVar(ctx, ValueKind.Float3,
                        $"SafeNormalize(float3(({av}).rg + ({bv}).rg, ({av}).b * ({bv}).b))",
                        "nblend");
                }
                case "NormalUnpackNode":
                {
                    var a = EvaluateInputSlot(ctx, node, 0, ValueKind.Float4);
                    return EmitVar(ctx, ValueKind.Float3, $"UnpackNormal({Cast(a, ValueKind.Float4)})", "nunp");
                }
                case "NormalReconstructZNode":
                {
                    var a = EvaluateInputSlot(ctx, node, 0, ValueKind.Float2);
                    string av = Cast(a, ValueKind.Float2);
                    return EmitVar(ctx, ValueKind.Float3,
                        $"float3({av}, sqrt(saturate(1.0 - dot({av}, {av}))))",
                        "nrecz");
                }
                case "NormalFromHeightNode":
                {
                    var h = EvaluateInputSlot(ctx, node, 0, ValueKind.Float1);
                    int strengthSlotId = 2;
                    for (int i = 0; i < node.Slots.Count; i++)
                    {
                        if (node.Slots[i].SlotType == 0 &&
                            string.Equals(node.Slots[i].ShaderOutputName, "Strength", StringComparison.OrdinalIgnoreCase))
                        {
                            strengthSlotId = node.Slots[i].Id;
                            break;
                        }
                    }
                    var s = EvaluateInputSlot(ctx, node, strengthSlotId, ValueKind.Float1);
                    int outSpace = node.Raw?["m_OutputSpace"]?.AsInt(0) ?? 0; // OutputSpace: 0 = Tangent, 1 = World
                    bool isWorld = outSpace != 0;
                    if (ctx.Stage == EvalStage.Vertex)
                        return EvalValue.FromExpr(isWorld ? "sg_NormalWS" : "float3(0.0, 0.0, 1.0)", ValueKind.Float3);
                    string hv = Cast(h, ValueKind.Float1);
                    string sv = Cast(s, ValueKind.Float1);
                    string p = ctx.NextTemp("nfh");
                    ctx.Statements.Add($"float {p}_h = {hv};");
                    ctx.Statements.Add($"float3 {p}_dx = ddx(sg_PositionWS);");
                    ctx.Statements.Add($"float3 {p}_dy = ddy(sg_PositionWS);");
                    ctx.Statements.Add($"float3 {p}_cx = cross(sg_NormalWS, {p}_dx);");
                    ctx.Statements.Add($"float3 {p}_cy = cross({p}_dy, sg_NormalWS);");
                    ctx.Statements.Add($"float {p}_d = dot({p}_dx, {p}_cy);");
                    ctx.Statements.Add($"float {p}_sgn = {p}_d < 0.0 ? -1.0 : 1.0;");
                    ctx.Statements.Add($"float {p}_surf = abs({p}_d) > 1e-10 ? ({p}_sgn / abs({p}_d)) : 0.0;");
                    ctx.Statements.Add($"float3 {p}_sg = {p}_surf * (ddx({p}_h) * {p}_cy + ddy({p}_h) * {p}_cx);");
                    ctx.Statements.Add($"float3 {p}_nws = SafeNormalize(sg_NormalWS - ({p}_sg * ({sv})));");
                    if (isWorld)
                        return EvalValue.FromExpr($"{p}_nws", ValueKind.Float3);
                    ctx.Statements.Add($"float3 {p}_out = SafeNormalize(float3(dot({p}_nws, sg_TangentWS), dot({p}_nws, sg_BitangentWS), dot({p}_nws, sg_NormalWS)));");
                    return EvalValue.FromExpr($"{p}_out", ValueKind.Float3);
                }
                case "NormalFromTextureNode":
                    return EvalNormalFromTexture(ctx, node);
            }

            // 15b. Gradients, Skinning, BranchOnInputConnection, Parallax, Matrix ops, Misc
            switch (t)
            {
                case "GradientNode":
                    return EvalGradientNode(ctx, node);
                case "SampleGradient":
                case "SampleGradientNode":
                    return EvalSampleGradientNode(ctx, node);
                case "BranchOnInputConnectionNode":
                    return EvalBranchOnInputConnection(ctx, node);
                case "LinearBlendSkinningNode":
                case "ComputeDeformNode":
                    return EvalDeformPassthrough(ctx, node, outSlotId);
                case "ParallaxMappingNode":
                case "ParallaxOcclusionMappingNode":
                    return EvalParallaxMappingNode(ctx, node);
                case "FadeTransitionNode":
                    return EvalValue.FromExpr("1.0", ValueKind.Float1);
                case "DielectricSpecularNode":
                    return EvalValue.FromExpr("float3(0.04, 0.04, 0.04)", ValueKind.Float3);
                case "MetalReflectanceNode":
                    return EvalValue.FromExpr("float3(0.8, 0.8, 0.8)", ValueKind.Float3);
                case "BlackbodyNode":
                {
                    var temp = EvaluateInputSlot(ctx, node, 0, ValueKind.Float1);
                    return EmitVar(ctx, ValueKind.Float3, $"saturate(float3(1.0, clamp(({Cast(temp, ValueKind.Float1)} - 1000.0) / 5500.0, 0.2, 1.0), clamp(({Cast(temp, ValueKind.Float1)} - 2000.0) / 8000.0, 0.0, 1.0)))", "bb");
                }
                case "ReflectionProbeNode":
                {
                    var vd = IsSlotConnected(ctx, node, 0) ? Cast(EvaluateInputSlot(ctx, node, 0, ValueKind.Float3), ValueKind.Float3) : "sg_ViewDirWS";
                    var nm = IsSlotConnected(ctx, node, 1) ? Cast(EvaluateInputSlot(ctx, node, 1, ValueKind.Float3), ValueKind.Float3) : "sg_NormalWS";
                    var lod = EvaluateInputSlot(ctx, node, 2, ValueKind.Float1);
                    return EmitVar(ctx, ValueKind.Float3, $"GlossyEnvironmentReflection((half3)reflect(-({vd}), ({nm})), (half)saturate({Cast(lod, ValueKind.Float1)} / 6.0), 1.0h)", "rprb");
                }
                case "MatrixTransposeNode":
                {
                    var m = EvaluateInputSlot(ctx, node, 0, ValueKind.Matrix4);
                    return EmitVar(ctx, m.Kind, $"transpose({m.Expr})", "mT");
                }
                case "MatrixDeterminantNode":
                {
                    var m = EvaluateInputSlot(ctx, node, 0, ValueKind.Matrix4);
                    return EmitVar(ctx, ValueKind.Float1, $"determinant({m.Expr})", "mdet");
                }
                case "MatrixSplitNode":
                {
                    var m = EvaluateInputSlot(ctx, node, 0, ValueKind.Matrix4);
                    int row = Math.Max(0, Math.Min(3, outSlotId - 1));
                    return EmitVar(ctx, ValueKind.Float4, $"({Cast(m, ValueKind.Matrix4)})[{row}]", "mspl");
                }
                case "MatrixConstructionNode":
                {
                    string r0 = Cast(EvaluateInputSlot(ctx, node, 0, ValueKind.Float4), ValueKind.Float4);
                    string r1 = Cast(EvaluateInputSlot(ctx, node, 1, ValueKind.Float4), ValueKind.Float4);
                    string r2 = Cast(EvaluateInputSlot(ctx, node, 2, ValueKind.Float4), ValueKind.Float4);
                    string r3 = Cast(EvaluateInputSlot(ctx, node, 3, ValueKind.Float4), ValueKind.Float4);
                    return EmitVar(ctx, ValueKind.Matrix4, $"float4x4({r0}, {r1}, {r2}, {r3})", "mcst");
                }
            }

            // 16. Graceful typed fallback for any exotic/unknown node (never emit invalid HLSL!)
            return EvalFallbackNode(ctx, node, outSlotId);
        }

        private static EvalValue EvalPropertyNode(EvalContext ctx, ParsedNode node)
        {
            ParsedProperty prop = null;
            if (!string.IsNullOrEmpty(node.PropertyRefId))
                ctx.Graph.PropertiesById.TryGetValue(node.PropertyRefId, out prop);

            if (prop == null)
            {
                if (node.Slots.Count > 0 && node.Slots[0].Kind == ValueKind.Gradient)
                    return EmitGradientFromObject(ctx, null);
                return EvalValue.FromExpr("float4(1.0, 1.0, 1.0, 1.0)", ValueKind.Float4);
            }

            // Check subgraph input overrides first!
            if (ctx.PropertyOverrides != null)
            {
                if (!string.IsNullOrEmpty(prop.ObjectId) && ctx.PropertyOverrides.TryGetValue(prop.ObjectId, out var ovById))
                    return ovById;
                if (!string.IsNullOrEmpty(prop.Guid) && ctx.PropertyOverrides.TryGetValue(prop.Guid, out var ovByGuid))
                    return ovByGuid;
                if (!string.IsNullOrEmpty(prop.ReferenceName) && ctx.PropertyOverrides.TryGetValue(prop.ReferenceName, out var ovByRef))
                    return ovByRef;
                if (!string.IsNullOrEmpty(prop.DisplayName) && ctx.PropertyOverrides.TryGetValue(prop.DisplayName, out var ovByName))
                    return ovByName;
            }

            // GradientShaderProperty is compile-time embedded via NewGradient(...) at every depth (no CBUFFER uniform exists for Gradient).
            if (prop.Kind == ValueKind.Gradient)
                return EmitGradientFromObject(ctx, prop.GradientRaw);

            // Inside an inlined SubGraph, un-overridden internal properties are not declared in the parent CBUFFER:
            // emit their literal default values so we never emit an undeclared uniform symbol.
            if (ctx.Depth > 0)
            {
                switch (prop.Kind)
                {
                    case ValueKind.Bool: return EvalValue.FromExpr(prop.BoolValue ? "true" : "false", ValueKind.Bool);
                    case ValueKind.Float1: return EvalValue.FromExpr(Fmt(prop.FloatValue), ValueKind.Float1);
                    case ValueKind.Float2: return EvalValue.FromExpr($"float2({Fmt(prop.VectorValue.x)}, {Fmt(prop.VectorValue.y)})", ValueKind.Float2);
                    case ValueKind.Float3: return EvalValue.FromExpr($"float3({Fmt(prop.VectorValue.x)}, {Fmt(prop.VectorValue.y)}, {Fmt(prop.VectorValue.z)})", ValueKind.Float3);
                    case ValueKind.Float4:
                        return prop.TypeName.Contains("ColorShaderProperty")
                            ? EvalValue.FromExpr($"float4({Fmt(prop.ColorValue.r)}, {Fmt(prop.ColorValue.g)}, {Fmt(prop.ColorValue.b)}, {Fmt(prop.ColorValue.a)})", ValueKind.Float4)
                            : EvalValue.FromExpr($"float4({Fmt(prop.VectorValue.x)}, {Fmt(prop.VectorValue.y)}, {Fmt(prop.VectorValue.z)}, {Fmt(prop.VectorValue.w)})", ValueKind.Float4);
                    case ValueKind.Texture2D:
                    case ValueKind.Cubemap:
                    case ValueKind.Texture3D:
                    case ValueKind.Texture2DArray:
                        if (prop.ReferenceName == "_CameraSortingLayerTexture")
                        {
                            ctx.NeedsSortingLayerTex = true;
                            return new EvalValue { Expr = prop.ReferenceName, Kind = prop.Kind, TextureName = prop.ReferenceName, SamplerName = "sampler" + prop.ReferenceName };
                        }
                        if (!string.IsNullOrEmpty(prop.DefaultTexGuid))
                        {
                            string texName = ctx.RegisterInlineTexture(prop.DefaultTexGuid, prop.Kind, prop.ObjectId ?? string.Empty);
                            return new EvalValue { Expr = texName, Kind = prop.Kind, TextureName = texName, SamplerName = "sampler" + texName };
                        }
                        return new EvalValue { Expr = "float4(1.0, 1.0, 1.0, 1.0)", Kind = prop.Kind, TextureName = string.Empty, SamplerName = string.Empty };
                }
            }

            if (prop.ReferenceName == "_CameraSortingLayerTexture")
                ctx.NeedsSortingLayerTex = true;

            if (prop.Kind == ValueKind.Texture2D || prop.Kind == ValueKind.Texture2DArray ||
                prop.Kind == ValueKind.Texture3D || prop.Kind == ValueKind.Cubemap)
            {
                return new EvalValue
                {
                    Expr = prop.ReferenceName,
                    Kind = prop.Kind,
                    TextureName = prop.ReferenceName,
                    SamplerName = "sampler" + prop.ReferenceName,
                };
            }
            if (prop.Kind == ValueKind.SamplerState)
            {
                return new EvalValue
                {
                    Expr = prop.ReferenceName,
                    Kind = ValueKind.SamplerState,
                    SamplerName = prop.ReferenceName,
                };
            }
            if (prop.Kind == ValueKind.Bool)
            {
                return EvalValue.FromExpr($"({prop.ReferenceName} != 0.0)", ValueKind.Bool);
            }
            return EvalValue.FromExpr(prop.ReferenceName, prop.Kind);
        }

        internal static string ResolveAssetDiskPath(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath))
                return null;
            if (File.Exists(assetPath))
                return assetPath;
            if (assetPath.StartsWith("Packages/", StringComparison.Ordinal))
            {
                var pkg = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(assetPath);
                if (pkg != null && !string.IsNullOrEmpty(pkg.resolvedPath))
                {
                    int slash = assetPath.IndexOf('/', "Packages/".Length);
                    string rel = slash >= 0 ? assetPath.Substring(slash + 1) : string.Empty;
                    string full = string.IsNullOrEmpty(rel) ? pkg.resolvedPath : Path.Combine(pkg.resolvedPath, rel);
                    if (File.Exists(full))
                        return full;
                }
            }
            return null;
        }

        internal static string ResolveAssetDirectoryPath(string dirPath)
        {
            if (string.IsNullOrEmpty(dirPath))
                return null;
            if (Directory.Exists(dirPath))
                return dirPath;
            if (dirPath.StartsWith("Packages/", StringComparison.Ordinal))
            {
                var pkg = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(dirPath);
                if (pkg != null && !string.IsNullOrEmpty(pkg.resolvedPath))
                {
                    int slash = dirPath.IndexOf('/', "Packages/".Length);
                    string rel = slash >= 0 ? dirPath.Substring(slash + 1) : string.Empty;
                    string full = string.IsNullOrEmpty(rel) ? pkg.resolvedPath : Path.Combine(pkg.resolvedPath, rel);
                    if (Directory.Exists(full))
                        return full;
                }
            }
            return null;
        }

        private static EvalValue EvalSubGraphNode(EvalContext ctx, ParsedNode node, int outSlotId)
        {
            if (ctx.Depth >= 16)
                return EvalSubGraphSemanticFallback(ctx, node, outSlotId);

            string serSub = node.Raw["m_SerializedSubGraph"]?.AsString() ?? string.Empty;
            string guid = string.Empty;
            if (!string.IsNullOrEmpty(serSub))
            {
                var inner = MiniJsonParser.ParseSingle(serSub);
                guid = inner?["subGraph"]?["guid"]?.AsString() ?? string.Empty;
            }

            if (string.IsNullOrEmpty(guid))
                return EvalSubGraphSemanticFallback(ctx, node, outSlotId);

            string subPath = AssetDatabase.GUIDToAssetPath(guid);
            string diskPath = ResolveAssetDiskPath(subPath);
            if (string.IsNullOrEmpty(diskPath))
                return EvalSubGraphSemanticFallback(ctx, node, outSlotId);

            ctx.OnSourceDependency?.Invoke(subPath);

            ParsedGraph subGraph;
            try
            {
                string raw = File.ReadAllText(diskPath, Encoding.UTF8);
                subGraph = ParsedGraph.Parse(raw);
            }
            catch
            {
                return EvalSubGraphSemanticFallback(ctx, node, outSlotId);
            }

            if (!subGraph.IsValid || string.IsNullOrEmpty(subGraph.OutputNodeId) ||
                !subGraph.NodesById.TryGetValue(subGraph.OutputNodeId, out var outNode))
            {
                return EvalSubGraphSemanticFallback(ctx, node, outSlotId);
            }

            // Build input property override map from SubGraphNode's input slots -> SubGraph's Properties
            var overrides = new Dictionary<string, EvalValue>(StringComparer.Ordinal);
            var connectedKeys = new HashSet<string>(StringComparer.Ordinal);
            var inputSlots = new List<ParsedSlot>();
            for (int i = 0; i < node.Slots.Count; i++)
            {
                if (node.Slots[i].SlotType == 0)
                    inputSlots.Add(node.Slots[i]);
            }

            // Map m_PropertyIds[k] -> m_PropertyGuids[k] when present on SubGraphNode
            var slotIdToPropGuid = new Dictionary<int, string>();
            var propGuids = node.Raw?["m_PropertyGuids"]?.ArrayValue;
            var propIds = node.Raw?["m_PropertyIds"]?.ArrayValue;
            if (propGuids != null && propIds != null)
            {
                int n = Math.Min(propGuids.Count, propIds.Count);
                for (int i = 0; i < n; i++)
                {
                    int pid = propIds[i].AsInt(0);
                    string pguid = propGuids[i].AsString();
                    if (!string.IsNullOrEmpty(pguid))
                        slotIdToPropGuid[pid] = pguid;
                }
            }

            static string NormalizeSubGraphKey(string s)
            {
                if (string.IsNullOrEmpty(s)) return string.Empty;
                var sb = new StringBuilder(s.Length);
                for (int k = 0; k < s.Length; k++)
                {
                    char c = s[k];
                    if (char.IsLetterOrDigit(c))
                        sb.Append(char.ToLowerInvariant(c));
                }
                return sb.ToString();
            }

            static bool AreSubGraphKindsCompatible(ValueKind slotKind, ValueKind propKind)
            {
                if (slotKind == propKind || slotKind == ValueKind.Dynamic || propKind == ValueKind.Dynamic)
                    return true;
                bool slotIsTex = slotKind == ValueKind.Texture2D || slotKind == ValueKind.Texture2DArray ||
                                 slotKind == ValueKind.Texture3D || slotKind == ValueKind.Cubemap || slotKind == ValueKind.SamplerState;
                bool propIsTex = propKind == ValueKind.Texture2D || propKind == ValueKind.Texture2DArray ||
                                 propKind == ValueKind.Texture3D || propKind == ValueKind.Cubemap || propKind == ValueKind.SamplerState;
                if (slotIsTex || propIsTex)
                    return slotKind == propKind;
                if (slotKind == ValueKind.Gradient || propKind == ValueKind.Gradient)
                    return slotKind == propKind;
                if (slotKind == ValueKind.Bool || propKind == ValueKind.Bool)
                    return slotKind == propKind;
                bool slotIsMat = slotKind == ValueKind.Matrix2 || slotKind == ValueKind.Matrix3 || slotKind == ValueKind.Matrix4;
                bool propIsMat = propKind == ValueKind.Matrix2 || propKind == ValueKind.Matrix3 || propKind == ValueKind.Matrix4;
                if (slotIsMat || propIsMat)
                    return slotKind == propKind;
                return true;
            }

            void BindSubGraphProp(ParsedProperty sp, EvalValue val, bool isConn, ParsedSlot srcSlot)
            {
                if (!isConn &&
                    (sp.Kind == ValueKind.Texture2D || sp.Kind == ValueKind.Cubemap ||
                     sp.Kind == ValueKind.Texture3D || sp.Kind == ValueKind.Texture2DArray) &&
                    string.IsNullOrEmpty(val.TextureName) &&
                    !string.IsNullOrEmpty(sp.DefaultTexGuid))
                {
                    string defTex = ctx.RegisterInlineTexture(sp.DefaultTexGuid, sp.Kind, sp.ObjectId ?? string.Empty);
                    val = new EvalValue { Expr = defTex, Kind = sp.Kind, TextureName = defTex, SamplerName = "sampler" + defTex };
                }
                else if (!isConn && sp.Kind == ValueKind.Gradient)
                {
                    JsonNode slotGrad = srcSlot?.Raw?["m_Value"] ?? srcSlot?.Raw?["m_DefaultValue"];
                    if (HasGradientData(slotGrad))
                        val = EmitGradientFromObject(ctx, slotGrad);
                    else if (HasGradientData(sp.GradientRaw))
                        val = EmitGradientFromObject(ctx, sp.GradientRaw);
                    else if (val.Kind != ValueKind.Gradient || string.IsNullOrEmpty(val.Expr))
                        val = EmitGradientFromObject(ctx, null);
                }
                if (!string.IsNullOrEmpty(sp.ObjectId)) overrides[sp.ObjectId] = val;
                if (!string.IsNullOrEmpty(sp.Guid)) overrides[sp.Guid] = val;
                if (!string.IsNullOrEmpty(sp.ReferenceName)) overrides[sp.ReferenceName] = val;
                if (!string.IsNullOrEmpty(sp.DisplayName)) overrides[sp.DisplayName] = val;
                if (srcSlot != null)
                {
                    if (!string.IsNullOrEmpty(srcSlot.ShaderOutputName)) overrides[srcSlot.ShaderOutputName] = val;
                    if (!string.IsNullOrEmpty(srcSlot.DisplayName) && !overrides.ContainsKey(srcSlot.DisplayName))
                        overrides[srcSlot.DisplayName] = val;
                    if (slotIdToPropGuid.TryGetValue(srcSlot.Id, out var spg)) overrides[spg] = val;
                }
                if (isConn)
                {
                    if (!string.IsNullOrEmpty(sp.ObjectId)) connectedKeys.Add(sp.ObjectId);
                    if (!string.IsNullOrEmpty(sp.Guid)) connectedKeys.Add(sp.Guid);
                    if (!string.IsNullOrEmpty(sp.ReferenceName)) connectedKeys.Add(sp.ReferenceName);
                    if (!string.IsNullOrEmpty(sp.DisplayName)) connectedKeys.Add(sp.DisplayName);
                }
            }

            var evaluatedInputs = new EvalValue[inputSlots.Count];
            var inputConnected = new bool[inputSlots.Count];
            for (int i = 0; i < inputSlots.Count; i++)
            {
                var inSlot = inputSlots[i];
                bool isConn = IsSlotConnected(ctx, node, inSlot.Id);
                inputConnected[i] = isConn;
                if (!isConn && inSlot.Kind == ValueKind.Gradient)
                {
                    // Defer emitting unconnected Gradient inputs until BindSubGraphProp so we never emit
                    // a dead NewGradient(...) when falling back to the SubGraph property's own default.
                    continue;
                }
                var evalIn = EvaluateInputSlot(ctx, node, inSlot.Id);
                evaluatedInputs[i] = evalIn;
                if (!string.IsNullOrEmpty(inSlot.ShaderOutputName))
                {
                    overrides[inSlot.ShaderOutputName] = evalIn;
                    if (isConn) connectedKeys.Add(inSlot.ShaderOutputName);
                }
                if (!string.IsNullOrEmpty(inSlot.DisplayName) && !overrides.ContainsKey(inSlot.DisplayName))
                {
                    overrides[inSlot.DisplayName] = evalIn;
                    if (isConn) connectedKeys.Add(inSlot.DisplayName);
                }
                if (slotIdToPropGuid.TryGetValue(inSlot.Id, out var pg))
                {
                    overrides[pg] = evalIn;
                    if (isConn) connectedKeys.Add(pg);
                }
            }

            // Pass 1: Match by exact Guid, ReferenceName, or DisplayName
            var boundProps = new bool[subGraph.Properties.Count];
            var usedInputs = new bool[inputSlots.Count];
            for (int p = 0; p < subGraph.Properties.Count; p++)
            {
                var sp = subGraph.Properties[p];
                for (int i = 0; i < inputSlots.Count; i++)
                {
                    if (usedInputs[i]) continue;
                    var s = inputSlots[i];
                    if (!AreSubGraphKindsCompatible(s.Kind, sp.Kind)) continue;
                    bool guidMatch = !string.IsNullOrEmpty(sp.Guid) &&
                                     slotIdToPropGuid.TryGetValue(s.Id, out var pg) &&
                                     string.Equals(pg, sp.Guid, StringComparison.OrdinalIgnoreCase);
                    if (guidMatch ||
                        string.Equals(s.ShaderOutputName, sp.ReferenceName, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(s.DisplayName, sp.DisplayName, StringComparison.OrdinalIgnoreCase))
                    {
                        BindSubGraphProp(sp, evaluatedInputs[i], inputConnected[i], s);
                        boundProps[p] = true;
                        usedInputs[i] = true;
                        break;
                    }
                }
            }

            // Pass 2: Match by normalized alphanumeric name (e.g. "Base Map" <-> "BaseMap", "_ColorTint" <-> "Color Tint")
            for (int p = 0; p < subGraph.Properties.Count; p++)
            {
                if (boundProps[p]) continue;
                var sp = subGraph.Properties[p];
                string nRef = NormalizeSubGraphKey(sp.ReferenceName);
                string nDisp = NormalizeSubGraphKey(sp.DisplayName);
                for (int i = 0; i < inputSlots.Count; i++)
                {
                    if (usedInputs[i]) continue;
                    var s = inputSlots[i];
                    if (!AreSubGraphKindsCompatible(s.Kind, sp.Kind)) continue;
                    string sRef = NormalizeSubGraphKey(s.ShaderOutputName);
                    string sDisp = NormalizeSubGraphKey(s.DisplayName);
                    bool match = (!string.IsNullOrEmpty(nRef) && (sRef == nRef || sDisp == nRef)) ||
                                 (!string.IsNullOrEmpty(nDisp) && (sRef == nDisp || sDisp == nDisp));
                    if (match)
                    {
                        BindSubGraphProp(sp, evaluatedInputs[i], inputConnected[i], s);
                        boundProps[p] = true;
                        usedInputs[i] = true;
                        break;
                    }
                }
            }

            // Pass 3a-i: Exact ValueKind match at same index first (so earlier properties cannot steal a later property's same-index input)
            for (int p = 0; p < subGraph.Properties.Count; p++)
            {
                if (boundProps[p]) continue;
                var sp = subGraph.Properties[p];
                if (p < inputSlots.Count && !usedInputs[p] && inputSlots[p].Kind == sp.Kind)
                {
                    BindSubGraphProp(sp, evaluatedInputs[p], inputConnected[p], inputSlots[p]);
                    boundProps[p] = true;
                    usedInputs[p] = true;
                }
            }
            // Pass 3a-ii: Exact ValueKind match on any remaining unused input
            for (int p = 0; p < subGraph.Properties.Count; p++)
            {
                if (boundProps[p]) continue;
                var sp = subGraph.Properties[p];
                for (int i = 0; i < inputSlots.Count; i++)
                {
                    if (usedInputs[i]) continue;
                    if (inputSlots[i].Kind == sp.Kind)
                    {
                        BindSubGraphProp(sp, evaluatedInputs[i], inputConnected[i], inputSlots[i]);
                        boundProps[p] = true;
                        usedInputs[i] = true;
                        break;
                    }
                }
            }
            // Pass 3b: Loose compatible fallback at same index for remaining numeric vector width differences
            for (int p = 0; p < subGraph.Properties.Count; p++)
            {
                if (boundProps[p]) continue;
                var sp = subGraph.Properties[p];
                if (p < inputSlots.Count && !usedInputs[p] && AreSubGraphKindsCompatible(inputSlots[p].Kind, sp.Kind))
                {
                    BindSubGraphProp(sp, evaluatedInputs[p], inputConnected[p], inputSlots[p]);
                    boundProps[p] = true;
                    usedInputs[p] = true;
                }
            }

            // Emit any deferred unconnected Gradient input slots that did not match a declared SubGraph property
            for (int i = 0; i < inputSlots.Count; i++)
            {
                if (usedInputs[i] || inputConnected[i] || inputSlots[i].Kind != ValueKind.Gradient)
                    continue;
                var inSlot = inputSlots[i];
                var evalIn = EvaluateInputSlot(ctx, node, inSlot.Id, ValueKind.Gradient);
                if (!string.IsNullOrEmpty(inSlot.ShaderOutputName)) overrides[inSlot.ShaderOutputName] = evalIn;
                if (!string.IsNullOrEmpty(inSlot.DisplayName) && !overrides.ContainsKey(inSlot.DisplayName))
                    overrides[inSlot.DisplayName] = evalIn;
                if (slotIdToPropGuid.TryGetValue(inSlot.Id, out var pg)) overrides[pg] = evalIn;
            }

            string subPrefix = ctx.NextTemp("sub");
            var subCtx = new EvalContext(subGraph, ctx.Stage, subPrefix, overrides, ctx.OnSourceDependency, ctx.Depth + 1, connectedKeys, ctx.CustomInterpolators, ctx.TimeParametersVar);

            // Evaluate and memoize ALL output slots of this SubGraphNode in one subCtx so shared nodes/CustomFunctions run only ONCE!
            EvalValue requestedRes = EvalValue.FromExpr("0.0", ValueKind.Float1);
            bool foundRequested = false;
            int outOrdinal = 0;
            for (int i = 0; i < node.Slots.Count; i++)
            {
                var ns = node.Slots[i];
                if (ns.SlotType != 1) continue;

                int targetOutSlotId = outNode.Slots.Count > 0 ? outNode.Slots[0].Id : 0;
                bool matched = false;
                for (int j = 0; j < outNode.Slots.Count; j++)
                {
                    var os = outNode.Slots[j];
                    if (os.Id == ns.Id ||
                        (!string.IsNullOrEmpty(ns.ShaderOutputName) && string.Equals(os.ShaderOutputName, ns.ShaderOutputName, StringComparison.OrdinalIgnoreCase)) ||
                        (!string.IsNullOrEmpty(ns.DisplayName) && string.Equals(os.DisplayName, ns.DisplayName, StringComparison.OrdinalIgnoreCase)))
                    {
                        targetOutSlotId = os.Id;
                        matched = true;
                        break;
                    }
                }
                if (!matched && outOrdinal < outNode.Slots.Count)
                    targetOutSlotId = outNode.Slots[outOrdinal].Id;

                var val = EvaluateInputSlot(subCtx, outNode, targetOutSlotId);
                ctx.SetMemo(node.ObjectId, ns.Id, val);
                if (ns.Id == outSlotId)
                {
                    requestedRes = val;
                    foundRequested = true;
                }
                outOrdinal++;
            }

            if (!foundRequested)
            {
                int fallbackTarget = outNode.Slots.Count > 0 ? outNode.Slots[0].Id : 0;
                requestedRes = EvaluateInputSlot(subCtx, outNode, fallbackTarget);
            }

            // Collect any SubGraph-declared keywords so parent shader emits their #pragma directives
            for (int i = 0; i < subGraph.Keywords.Count; i++)
            {
                var skw = subGraph.Keywords[i];
                if (skw != null && !string.IsNullOrEmpty(skw.ReferenceName) && subCtx.RequiredSubGraphKeywordRefs.Add(skw.ReferenceName))
                    subCtx.RequiredSubGraphKeywords.Add(skw);
            }

            ctx.MergeFlagsFrom(subCtx);
            for (int i = 0; i < subCtx.Statements.Count; i++)
                ctx.Statements.Add(subCtx.Statements[i]);
            return requestedRes;
        }

        private static EvalValue EvalSubGraphSemanticFallback(EvalContext ctx, ParsedNode node, int outSlotId)
        {
            string outName = string.Empty;
            ValueKind outKind = ValueKind.Float4;
            if (node.SlotsById.TryGetValue(outSlotId, out var os))
            {
                outName = !string.IsNullOrEmpty(os.ShaderOutputName) ? os.ShaderOutputName : (os.DisplayName ?? string.Empty);
                outKind = os.Kind == ValueKind.Dynamic ? ValueKind.Float4 : os.Kind;
            }
            string lower = outName.ToLowerInvariant();
            if (lower.Contains("position") || lower.Contains("motion"))
            {
                // Pass through connected Vector3 position input if present, else sg_PositionOS
                for (int i = 0; i < node.Slots.Count; i++)
                {
                    var s = node.Slots[i];
                    if (s.SlotType == 0 && s.Kind == ValueKind.Float3 && IsSlotConnected(ctx, node, s.Id))
                        return EvaluateInputSlot(ctx, node, s.Id, ValueKind.Float3);
                }
                return EvalValue.FromExpr("sg_PositionOS", ValueKind.Float3);
            }
            if (lower.Contains("normalws") || lower.Contains("normalworld"))
            {
                for (int i = 0; i < node.Slots.Count; i++)
                {
                    var s = node.Slots[i];
                    if (s.SlotType != 0 || s.Kind != ValueKind.Float3 || !IsSlotConnected(ctx, node, s.Id))
                        continue;
                    string sn = (s.ShaderOutputName ?? "") + " " + (s.DisplayName ?? "");
                    if (sn.IndexOf("Normal", StringComparison.OrdinalIgnoreCase) >= 0 &&
                        sn.IndexOf("Tangent", StringComparison.OrdinalIgnoreCase) < 0)
                        return EvaluateInputSlot(ctx, node, s.Id, ValueKind.Float3);
                }
                for (int i = 0; i < node.Slots.Count; i++)
                {
                    var s = node.Slots[i];
                    if (s.SlotType != 0 || s.Kind != ValueKind.Float3 || !IsSlotConnected(ctx, node, s.Id))
                        continue;
                    string sn = (s.ShaderOutputName ?? "") + " " + (s.DisplayName ?? "");
                    if (sn.IndexOf("NormalTangent", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        var nt = EvaluateInputSlot(ctx, node, s.Id, ValueKind.Float3);
                        return EmitVar(ctx, ValueKind.Float3, $"SafeNormalize(mul({Cast(nt, ValueKind.Float3)}, sg_TangentToWorld))", "nws");
                    }
                }
                return EvalValue.FromExpr("sg_NormalWS", ValueKind.Float3);
            }
            if (lower.Contains("normalts") || lower.Contains("normaltangent"))
                return EvalValue.FromExpr("float3(0.0, 0.0, 1.0)", ValueKind.Float3);
            if (lower.Contains("opacity") || lower.Contains("alpha"))
            {
                for (int i = 0; i < node.Slots.Count; i++)
                {
                    var s = node.Slots[i];
                    if (s.SlotType != 0 || s.Kind != ValueKind.Float1 || !IsSlotConnected(ctx, node, s.Id))
                        continue;
                    string sn = (s.ShaderOutputName ?? "") + " " + (s.DisplayName ?? "");
                    if (sn.IndexOf("Alpha", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        sn.IndexOf("Opacity", StringComparison.OrdinalIgnoreCase) >= 0)
                        return EvaluateInputSlot(ctx, node, s.Id, ValueKind.Float1);
                }
                for (int i = 0; i < node.Slots.Count; i++)
                {
                    var s = node.Slots[i];
                    if (s.SlotType == 0 && s.Kind == ValueKind.Float1 && IsSlotConnected(ctx, node, s.Id))
                        return EvaluateInputSlot(ctx, node, s.Id, ValueKind.Float1);
                }
                return EvalValue.FromExpr("1.0", ValueKind.Float1);
            }
            return EvalFallbackNode(ctx, node, outSlotId);
        }

        private static string HalfType(ValueKind k)
        {
            switch (k)
            {
                case ValueKind.Float1: return "half";
                case ValueKind.Float2: return "half2";
                case ValueKind.Float3: return "half3";
                case ValueKind.Float4: return "half4";
                case ValueKind.Bool: return "bool";
                case ValueKind.Matrix2: return "half2x2";
                case ValueKind.Matrix3: return "half3x3";
                case ValueKind.Matrix4: return "half4x4";
                default: return "half4";
            }
        }

        private static EvalValue EvalCustomFunctionNode(EvalContext ctx, ParsedNode node, int outSlotId)
        {
            // m_SourceType: 0 = File, 1 = String (legacy fallback if absent: String if m_FunctionBody present, else File)
            int sourceType;
            if (node.Raw["m_SourceType"] != null)
                sourceType = node.Raw["m_SourceType"].AsInt(1);
            else if (!string.IsNullOrWhiteSpace(node.Raw["m_FunctionBody"]?.AsString()))
                sourceType = 1;
            else
                sourceType = 0;

            string funcName = ParsedGraph.SanitizeIdentifier(node.Raw["m_FunctionName"]?.AsString("CustomFunc") ?? "CustomFunc");
            if (string.IsNullOrEmpty(funcName)) funcName = "CustomFunc";

            var inSlots = new List<ParsedSlot>();
            var outSlots = new List<ParsedSlot>();
            for (int i = 0; i < node.Slots.Count; i++)
            {
                if (node.Slots[i].SlotType == 0) inSlots.Add(node.Slots[i]);
                else outSlots.Add(node.Slots[i]);
            }

            if (outSlots.Count == 0)
                return EvalValue.FromExpr("0.0", ValueKind.Float1);

            // Determine whether File mode uses _float, _half, or bare function name,
            // and inspect declared per-parameter half/float precision from the HLSL signature.
            bool useHalfSignature = false;
            string fileCallName = null;
            string includePath = string.Empty;
            List<bool> parsedParamIsHalf = null;
            if (sourceType == 0)
            {
                string fileGuid = node.Raw["m_FunctionSource"]?.AsString() ?? string.Empty;
                bool isDirectAssetPath =
                    fileGuid.StartsWith("Packages/", StringComparison.OrdinalIgnoreCase) ||
                    fileGuid.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase);
                if (!isDirectAssetPath && (string.IsNullOrEmpty(fileGuid) || fileGuid.Length < 16))
                    fileGuid = node.Raw["m_FunctionSourceAsset"]?.AsString() ?? string.Empty;
                if (fileGuid.StartsWith("{", StringComparison.Ordinal))
                {
                    var parsed = MiniJsonParser.ParseSingle(fileGuid);
                    fileGuid = parsed?["guid"]?.AsString() ?? string.Empty;
                }
                includePath = !string.IsNullOrEmpty(fileGuid) ? AssetDatabase.GUIDToAssetPath(fileGuid) : string.Empty;
                if (string.IsNullOrEmpty(includePath) &&
                    (fileGuid.StartsWith("Packages/", StringComparison.OrdinalIgnoreCase) ||
                     fileGuid.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase)))
                {
                    includePath = fileGuid;
                }
                string diskIncludePath = ResolveAssetDiskPath(includePath);
                if (!string.IsNullOrEmpty(diskIncludePath))
                {
                    ctx.OnSourceDependency?.Invoke(includePath);
                    ctx.RequiredCustomIncludes.Add(includePath);
                    string fileText = File.ReadAllText(diskIncludePath, Encoding.UTF8);
                    if (fileText.Contains(funcName + "_float"))
                        fileCallName = funcName + "_float";
                    else if (fileText.Contains(funcName + "_half"))
                    {
                        fileCallName = funcName + "_half";
                        useHalfSignature = true;
                    }
                    else if (fileText.Contains(funcName + "("))
                        fileCallName = funcName;

                    if (!string.IsNullOrEmpty(fileCallName))
                        parsedParamIsHalf = ParseHlslParamHalfFlags(fileText, fileCallName);
                }
            }

            // Evaluate all inputs
            var argExprs = new List<string>();
            var paramDecls = new List<string>();
            bool hasUnsupportedResourceParam = false;
            int sigParamIdx = 0;

            for (int i = 0; i < inSlots.Count; i++)
            {
                var s = inSlots[i];
                var v = EvaluateInputSlot(ctx, node, s.Id);
                ValueKind k = s.Kind == ValueKind.Dynamic ? (v.Kind == ValueKind.Dynamic ? ValueKind.Float1 : v.Kind) : s.Kind;
                string pName = ParsedGraph.SanitizeIdentifier(!string.IsNullOrEmpty(s.ShaderOutputName) ? s.ShaderOutputName : (!string.IsNullOrEmpty(s.DisplayName) ? s.DisplayName : $"in{i}"));

                if (k == ValueKind.Texture2D && !string.IsNullOrEmpty(v.TextureName))
                {
                    string texTmp = ctx.NextTemp("utex");
                    ctx.Statements.Add($"UnityTexture2D {texTmp}; {texTmp}.tex = {v.TextureName}; {texTmp}.samplerstate = {v.SamplerName}; {texTmp}.texelSize = float4(1.0, 1.0, 1.0, 1.0); {texTmp}.scaleTranslate = float4(1.0, 1.0, 0.0, 0.0);");
                    argExprs.Add(texTmp);
                    paramDecls.Add($"UnityTexture2D {pName}");
                    sigParamIdx++;
                    continue;
                }
                if (k == ValueKind.Texture2D || k == ValueKind.Texture2DArray || k == ValueKind.Texture3D || k == ValueKind.Cubemap || k == ValueKind.SamplerState || k == ValueKind.Gradient)
                {
                    hasUnsupportedResourceParam = true;
                    sigParamIdx++;
                    continue;
                }
                string castExpr = Cast(v, k);
                bool paramIsHalf;
                if (parsedParamIsHalf != null && sigParamIdx < parsedParamIsHalf.Count)
                {
                    paramIsHalf = parsedParamIsHalf[sigParamIdx];
                }
                else
                {
                    bool isWorldPosName = pName.IndexOf("WorldPos", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                          pName.IndexOf("PositionWS", StringComparison.OrdinalIgnoreCase) >= 0;
                    paramIsHalf = useHalfSignature && !isWorldPosName;
                }
                if (paramIsHalf && k != ValueKind.Bool)
                    argExprs.Add($"({HalfType(k)})({castExpr})");
                else
                    argExprs.Add(castExpr);
                paramDecls.Add($"{HlslType(k)} {pName}");
                sigParamIdx++;
            }

            // Declare output temporaries
            var outTemps = new List<(int slotId, string varName, string callVar, ValueKind kind, string paramName)>();
            for (int i = 0; i < outSlots.Count; i++)
            {
                var s = outSlots[i];
                ValueKind k = s.Kind == ValueKind.Dynamic ? ValueKind.Float4 : s.Kind;
                if (k > ValueKind.Matrix4) k = ValueKind.Float4;
                string pName = ParsedGraph.SanitizeIdentifier(!string.IsNullOrEmpty(s.ShaderOutputName) ? s.ShaderOutputName : (!string.IsNullOrEmpty(s.DisplayName) ? s.DisplayName : $"out{i}"));
                string tmp = ctx.NextTemp("cf");
                bool outIsHalf = (parsedParamIsHalf != null && sigParamIdx < parsedParamIsHalf.Count)
                    ? parsedParamIsHalf[sigParamIdx]
                    : useHalfSignature;
                if (outIsHalf && k != ValueKind.Bool)
                {
                    string htmp = tmp + "_h";
                    ctx.Statements.Add($"{HalfType(k)} {htmp} = ({HalfType(k)})({ZeroLiteral(k)});");
                    outTemps.Add((s.Id, tmp, htmp, k, pName));
                    argExprs.Add(htmp);
                }
                else
                {
                    ctx.Statements.Add($"{HlslType(k)} {tmp} = {ZeroLiteral(k)};");
                    outTemps.Add((s.Id, tmp, tmp, k, pName));
                    argExprs.Add(tmp);
                }
                paramDecls.Add($"out {HlslType(k)} {pName}");
                sigParamIdx++;
            }

            if (sourceType == 1 && !hasUnsupportedResourceParam) // String body
            {
                string body = node.Raw["m_FunctionBody"]?.AsString() ?? string.Empty;
                if (!string.IsNullOrWhiteSpace(body))
                {
                    body = body.Replace("$precision", "float");
                    string safeFunc = $"sg_cf_{funcName}_{ParsedGraph.SanitizeIdentifier(node.ObjectId)}";
                    if (ctx.EmittedCustomFuncKeys.Add(safeFunc))
                    {
                        var defSb = new StringBuilder();
                        defSb.Append("void ").Append(safeFunc).Append('(').Append(string.Join(", ", paramDecls)).AppendLine(")");
                        defSb.AppendLine("{");
                        defSb.AppendLine(body);
                        defSb.AppendLine("}");
                        ctx.CustomFunctionDefs.Add(defSb.ToString());
                    }
                    ctx.Statements.Add($"{safeFunc}({string.Join(", ", argExprs)});");
                }
            }
            else if (sourceType == 0 && !hasUnsupportedResourceParam && !string.IsNullOrEmpty(fileCallName)) // File include
            {
                ctx.Statements.Add($"{fileCallName}({string.Join(", ", argExprs)});");
            }

            for (int i = 0; i < outTemps.Count; i++)
            {
                var ot = outTemps[i];
                if (ot.callVar != ot.varName)
                    ctx.Statements.Add($"{HlslType(ot.kind)} {ot.varName} = ({HlslType(ot.kind)})({ot.callVar});");
            }

            // Memoize all outputs of this custom function call so it's only called once!
            EvalValue chosen = EvalValue.FromExpr(outTemps[0].varName, outTemps[0].kind);
            for (int i = 0; i < outTemps.Count; i++)
            {
                var ot = outTemps[i];
                var ev = EvalValue.FromExpr(ot.varName, ot.kind);
                ctx.SetMemo(node.ObjectId, ot.slotId, ev);
                if (ot.slotId == outSlotId)
                    chosen = ev;
            }
            return chosen;
        }

        private static List<bool> ParseHlslParamHalfFlags(string fileText, string funcName)
        {
            if (string.IsNullOrEmpty(fileText) || string.IsNullOrEmpty(funcName))
                return null;

            int searchFrom = 0;
            while (searchFrom < fileText.Length)
            {
                int idx = fileText.IndexOf(funcName, searchFrom, StringComparison.Ordinal);
                if (idx < 0)
                    return null;
                searchFrom = idx + funcName.Length;

                // Ensure identifier boundary before funcName
                if (idx > 0 && (char.IsLetterOrDigit(fileText[idx - 1]) || fileText[idx - 1] == '_'))
                    continue;

                // Ensure this looks like a function definition (preceded by return type such as void)
                int back = idx - 1;
                while (back >= 0 && char.IsWhiteSpace(fileText[back])) back--;
                if (back < 0 || !(char.IsLetterOrDigit(fileText[back]) || fileText[back] == '_'))
                    continue;

                int openParen = idx + funcName.Length;
                while (openParen < fileText.Length && char.IsWhiteSpace(fileText[openParen])) openParen++;
                if (openParen >= fileText.Length || fileText[openParen] != '(')
                    continue;

                int closeParen = fileText.IndexOf(')', openParen + 1);
                if (closeParen < 0)
                    return null;

                string paramList = fileText.Substring(openParen + 1, closeParen - openParen - 1).Trim();
                if (string.IsNullOrEmpty(paramList))
                    return new List<bool>();

                var flags = new List<bool>();
                string[] parts = paramList.Split(',');
                for (int i = 0; i < parts.Length; i++)
                {
                    string[] tokens = parts[i].Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                    bool isHalf = false;
                    for (int t = 0; t < tokens.Length; t++)
                    {
                        string tok = tokens[t];
                        if (tok == "in" || tok == "out" || tok == "inout" || tok == "const" || tok == "uniform")
                            continue;
                        isHalf = tok.StartsWith("half", StringComparison.Ordinal);
                        break;
                    }
                    flags.Add(isHalf);
                }
                return flags;
            }
            return null;
        }

        private static EvalValue EvalKeywordNode(EvalContext ctx, ParsedNode node, int outSlotId)
        {
            ParsedKeyword kw = null;
            if (!string.IsNullOrEmpty(node.KeywordRefId))
                ctx.Graph.KeywordsById.TryGetValue(node.KeywordRefId, out kw);

            var inSlots = new List<ParsedSlot>();
            for (int i = 0; i < node.Slots.Count; i++)
                if (node.Slots[i].SlotType == 0) inSlots.Add(node.Slots[i]);

            if (inSlots.Count == 0)
                return EvalValue.FromExpr("0.0", ValueKind.Float1);

            if (kw == null || string.IsNullOrEmpty(kw.ReferenceName))
                return EvaluateInputSlot(ctx, node, inSlots[0].Id);

            static bool SlotIsGradient(ParsedNode n, int sid)
            {
                if (n != null && n.SlotsById.TryGetValue(sid, out var s))
                    return s.Kind == ValueKind.Gradient;
                return false;
            }

            if (kw.KeywordType == 0 && inSlots.Count >= 2)
            {
                // Boolean keyword: slot 1 = On, slot 2 = Off (match by ID explicitly)
                int onId = node.SlotsById.ContainsKey(1) ? 1 : inSlots[0].Id;
                int offId = node.SlotsById.ContainsKey(2) ? 2 : inSlots[1].Id;
                bool cOn = IsSlotConnected(ctx, node, onId);
                bool cOff = IsSlotConnected(ctx, node, offId);
                EvalValue onVal = cOn ? EvaluateInputSlot(ctx, node, onId) : default;
                EvalValue offVal = cOff ? EvaluateInputSlot(ctx, node, offId) : default;
                bool isGrad = (cOn && onVal.Kind == ValueKind.Gradient) ||
                              (cOff && offVal.Kind == ValueKind.Gradient) ||
                              SlotIsGradient(node, outSlotId) ||
                              SlotIsGradient(node, onId) ||
                              SlotIsGradient(node, offId);
                if (isGrad)
                {
                    if (!cOn) onVal = EvaluateInputSlot(ctx, node, onId, ValueKind.Gradient);
                    if (!cOff) offVal = EvaluateInputSlot(ctx, node, offId, ValueKind.Gradient);
                    if (onVal.Kind != ValueKind.Gradient) onVal = EmitGradientFromObject(ctx, null);
                    if (offVal.Kind != ValueKind.Gradient) offVal = EmitGradientFromObject(ctx, null);
                    string gTmp = ctx.NextTemp("kw");
                    ctx.Statements.Add($"Gradient {gTmp};");
                    ctx.Statements.Add($"#if defined({kw.ReferenceName})");
                    ctx.Statements.Add($"    {gTmp} = {onVal.Expr};");
                    ctx.Statements.Add("#else");
                    ctx.Statements.Add($"    {gTmp} = {offVal.Expr};");
                    ctx.Statements.Add("#endif");
                    return EvalValue.FromExpr(gTmp, ValueKind.Gradient);
                }
                ValueKind? pref = null;
                if (cOn && cOff) pref = MaxVectorKind(onVal, offVal);
                else if (cOn) pref = DynamicCompatKind(onVal.Kind);
                else if (cOff) pref = DynamicCompatKind(offVal.Kind);
                if (!cOn) onVal = EvaluateInputSlot(ctx, node, onId, pref);
                if (!cOff) offVal = EvaluateInputSlot(ctx, node, offId, pref);
                var k = MaxVectorKind(onVal, offVal);
                string tmp = ctx.NextTemp("kw");
                ctx.Statements.Add($"{HlslType(k)} {tmp};");
                ctx.Statements.Add($"#if defined({kw.ReferenceName})");
                ctx.Statements.Add($"    {tmp} = {Cast(onVal, k)};");
                ctx.Statements.Add("#else");
                ctx.Statements.Add($"    {tmp} = {Cast(offVal, k)};");
                ctx.Statements.Add("#endif");
                return EvalValue.FromExpr(tmp, k);
            }

            // Enum keyword: match each entry.id to slot ID when present (connected inputs drive width before unconnected defaults)
            int count = kw.Entries.Count;
            if (count > 0)
            {
                var entrySlotIds = new int[count];
                var entryConnected = new bool[count];
                var evals = new EvalValue[count];
                bool anyGradient = SlotIsGradient(node, outSlotId);
                ValueKind? pref = null;
                for (int i = 0; i < count; i++)
                {
                    int sid = node.SlotsById.ContainsKey(kw.Entries[i].id)
                        ? kw.Entries[i].id
                        : (i < inSlots.Count ? inSlots[i].Id : inSlots[0].Id);
                    entrySlotIds[i] = sid;
                    if (SlotIsGradient(node, sid))
                        anyGradient = true;
                    entryConnected[i] = IsSlotConnected(ctx, node, sid);
                    if (entryConnected[i])
                    {
                        evals[i] = EvaluateInputSlot(ctx, node, sid);
                        if (evals[i].Kind == ValueKind.Gradient)
                        {
                            anyGradient = true;
                        }
                        else
                        {
                            var ck = DynamicCompatKind(evals[i].Kind);
                            if (ck.HasValue)
                                pref = pref.HasValue ? MaxVectorKind(EvalValue.FromExpr(string.Empty, pref.Value), EvalValue.FromExpr(string.Empty, ck.Value)) : ck.Value;
                        }
                    }
                }
                for (int i = 0; i < count; i++)
                {
                    if (!entryConnected[i])
                        evals[i] = EvaluateInputSlot(ctx, node, entrySlotIds[i], anyGradient ? ValueKind.Gradient : pref);
                    if (anyGradient && evals[i].Kind != ValueKind.Gradient)
                        evals[i] = EmitGradientFromObject(ctx, null);
                }
                var ek = anyGradient ? ValueKind.Gradient : MaxVectorKind(evals);
                string etmp = ctx.NextTemp("kw");
                ctx.Statements.Add($"{HlslType(ek)} {etmp};");
                for (int i = 0; i < count; i++)
                {
                    string sym = $"{kw.ReferenceName}_{kw.Entries[i].referenceName}";
                    ctx.Statements.Add(i == 0 ? $"#if defined({sym})" : $"#elif defined({sym})");
                    ctx.Statements.Add($"    {etmp} = {(anyGradient ? evals[i].Expr : Cast(evals[i], ek))};");
                }
                int defIdx = Math.Max(0, Math.Min(kw.DefaultValue, evals.Length - 1));
                ctx.Statements.Add("#else");
                ctx.Statements.Add($"    {etmp} = {(anyGradient ? evals[defIdx].Expr : Cast(evals[defIdx], ek))};");
                ctx.Statements.Add("#endif");
                return EvalValue.FromExpr(etmp, ek);
            }

            return EvaluateInputSlot(ctx, node, inSlots[0].Id);
        }

        private static EvalValue EvalDropdownNode(EvalContext ctx, ParsedNode node)
        {
            ParsedDropdown dd = null;
            if (!string.IsNullOrEmpty(node.DropdownRefId))
                ctx.Graph.DropdownsById.TryGetValue(node.DropdownRefId, out dd);
            var inSlots = new List<ParsedSlot>();
            for (int i = 0; i < node.Slots.Count; i++)
                if (node.Slots[i].SlotType == 0) inSlots.Add(node.Slots[i]);
            if (inSlots.Count == 0) return EvalValue.FromExpr("0.0", ValueKind.Float1);
            int idx = dd != null ? Math.Max(0, Math.Min(dd.DefaultValue, inSlots.Count - 1)) : 0;
            return EvaluateInputSlot(ctx, node, inSlots[idx].Id);
        }

        private static (string texName, string sampName) ResolveTextureAndSampler(EvalContext ctx, ParsedNode node, int texSlotId, int samplerSlotId)
        {
            var texVal = EvaluateInputSlot(ctx, node, texSlotId);
            string texName = texVal.TextureName;
            string sampName = texVal.SamplerName;

            if (IsSlotConnected(ctx, node, samplerSlotId))
            {
                var sv = EvaluateInputSlot(ctx, node, samplerSlotId);
                if (!string.IsNullOrEmpty(sv.SamplerName))
                    sampName = sv.SamplerName;
            }

            if (!string.IsNullOrEmpty(texName) && string.IsNullOrEmpty(sampName))
                sampName = "sampler" + texName;

            return (texName, sampName);
        }

        private static EvalValue EvalSampleTexture2D(EvalContext ctx, ParsedNode node, int outSlotId, bool useLod)
        {
            var (texName, sampName) = ResolveTextureAndSampler(ctx, node, 1, 3);
            int texType = node.Raw["m_TextureType"]?.AsInt(0) ?? 0; // 0 = Default, 1 = Normal

            if (string.IsNullOrEmpty(texName))
            {
                string defVec = texType == 1 ? "float4(0.0, 0.0, 1.0, 1.0)" : "float4(1.0, 1.0, 1.0, 1.0)";
                return ExtractRgbaChannel(node, defVec, outSlotId, useLod);
            }

            string uvExpr = (IsSlotConnected(ctx, node, 2) || node.SlotsById.ContainsKey(2))
                ? Cast(EvaluateInputSlot(ctx, node, 2, ValueKind.Float2), ValueKind.Float2)
                : "sg_UV0.xy";
            string sampleExpr;
            if (useLod || ctx.Stage == EvalStage.Vertex)
            {
                string lodExpr = useLod ? Cast(EvaluateInputSlot(ctx, node, 4, ValueKind.Float1), ValueKind.Float1) : "0.0";
                sampleExpr = $"SAMPLE_TEXTURE2D_LOD({texName}, {sampName}, {uvExpr}, {lodExpr})";
            }
            else
            {
                sampleExpr = $"SAMPLE_TEXTURE2D({texName}, {sampName}, {uvExpr})";
            }

            string tmp = ctx.NextTemp("tex");
            if (texType == 1)
            {
                ctx.Statements.Add($"float4 {tmp}_raw = {sampleExpr};");
                ctx.Statements.Add($"float3 {tmp}_n = UnpackNormal({tmp}_raw);");
                ctx.Statements.Add($"float4 {tmp} = float4({tmp}_n, 1.0);");
            }
            else
            {
                ctx.Statements.Add($"float4 {tmp} = {sampleExpr};");
            }

            // Memoize all output slots of this sample node by inspecting actual slot IDs/names
            for (int i = 0; i < node.Slots.Count; i++)
            {
                var os = node.Slots[i];
                if (os.SlotType == 1)
                    ctx.SetMemo(node.ObjectId, os.Id, ExtractRgbaChannel(node, tmp, os.Id, useLod));
            }
            ctx.SetMemo(node.ObjectId, 0, EvalValue.FromExpr(tmp, ValueKind.Float4));

            return ExtractRgbaChannel(node, tmp, outSlotId, useLod);
        }

        private static EvalValue ExtractRgbaChannel(ParsedNode node, string vec4Expr, int outSlotId, bool lodLayout = false)
        {
            if (node != null && node.SlotsById.TryGetValue(outSlotId, out var slot))
            {
                string sn = !string.IsNullOrEmpty(slot.ShaderOutputName) ? slot.ShaderOutputName : slot.DisplayName;
                if (string.Equals(sn, "R", StringComparison.OrdinalIgnoreCase)) return EvalValue.FromExpr($"({vec4Expr}).r", ValueKind.Float1);
                if (string.Equals(sn, "G", StringComparison.OrdinalIgnoreCase)) return EvalValue.FromExpr($"({vec4Expr}).g", ValueKind.Float1);
                if (string.Equals(sn, "B", StringComparison.OrdinalIgnoreCase)) return EvalValue.FromExpr($"({vec4Expr}).b", ValueKind.Float1);
                if (string.Equals(sn, "A", StringComparison.OrdinalIgnoreCase)) return EvalValue.FromExpr($"({vec4Expr}).a", ValueKind.Float1);
                if (string.Equals(sn, "RGBA", StringComparison.OrdinalIgnoreCase)) return EvalValue.FromExpr(vec4Expr, ValueKind.Float4);
            }
            int offset = lodLayout ? 1 : 0;
            if (outSlotId == 4 + offset) return EvalValue.FromExpr($"({vec4Expr}).r", ValueKind.Float1);
            if (outSlotId == 5 + offset) return EvalValue.FromExpr($"({vec4Expr}).g", ValueKind.Float1);
            if (outSlotId == 6 + offset) return EvalValue.FromExpr($"({vec4Expr}).b", ValueKind.Float1);
            if (outSlotId == 7 + offset) return EvalValue.FromExpr($"({vec4Expr}).a", ValueKind.Float1);
            return EvalValue.FromExpr(vec4Expr, ValueKind.Float4);
        }

        private static EvalValue EvalTriplanarNode(EvalContext ctx, ParsedNode node)
        {
            var (texName, sampName) = ResolveTextureAndSampler(ctx, node, 1, 2);
            int texType = node.Raw["m_TextureType"]?.AsInt(0) ?? 0; // 0 = Default, 1 = Normal
            int inputSpace = node.Raw["m_InputSpace"]?.AsInt(-1) ?? -1; // 0 = Object, 2 = World, 4 = AbsoluteWorld
            if (inputSpace < 0)
            {
                if (node.SlotsById.TryGetValue(3, out var posSlot) && posSlot.Raw?["m_Space"] != null)
                    inputSpace = posSlot.Space;
                else if (node.SlotsById.TryGetValue(4, out var nrmSlot) && nrmSlot.Raw?["m_Space"] != null)
                    inputSpace = nrmSlot.Space;
                else
                    inputSpace = 2;
            }
            int normalOutSpace = node.Raw["m_NormalOutputSpace"]?.AsInt(3) ?? 3; // 0 = Object, 2 = World, 3 = Tangent

            if (string.IsNullOrEmpty(texName))
            {
                return texType == 1
                    ? EvalValue.FromExpr("float3(0.0, 0.0, 1.0)", ValueKind.Float3)
                    : EvalValue.FromExpr("float4(1.0, 1.0, 1.0, 1.0)", ValueKind.Float4);
            }

            string defaultPos = inputSpace == 0 ? "sg_PositionOS" : "sg_PositionWS";
            string defaultNrm = inputSpace == 0 ? "sg_NormalOS" : "sg_NormalWS";
            string posExpr = IsSlotConnected(ctx, node, 3)
                ? Cast(EvaluateInputSlot(ctx, node, 3, ValueKind.Float3), ValueKind.Float3)
                : defaultPos;
            string nrmExpr = IsSlotConnected(ctx, node, 4)
                ? Cast(EvaluateInputSlot(ctx, node, 4, ValueKind.Float3), ValueKind.Float3)
                : defaultNrm;
            string tileExpr = (IsSlotConnected(ctx, node, 5) || node.SlotsById.ContainsKey(5))
                ? Cast(EvaluateInputSlot(ctx, node, 5, ValueKind.Float1), ValueKind.Float1)
                : "1.0";
            string blendExpr = (IsSlotConnected(ctx, node, 6) || node.SlotsById.ContainsKey(6))
                ? Cast(EvaluateInputSlot(ctx, node, 6, ValueKind.Float1), ValueKind.Float1)
                : "1.0";

            string p = ctx.NextTemp("tp");
            ctx.Statements.Add($"float3 {p}_pos = {posExpr};");
            ctx.Statements.Add($"float3 {p}_nrm = SafeNormalize({nrmExpr});");
            ctx.Statements.Add($"float {p}_tile = {tileExpr};");
            ctx.Statements.Add($"float {p}_blend = max({blendExpr}, 0.0001);");
            ctx.Statements.Add($"float3 {p}_w = pow(max(abs({p}_nrm), float3(1e-5, 1e-5, 1e-5)), float3({p}_blend, {p}_blend, {p}_blend));");
            ctx.Statements.Add($"{p}_w /= max({p}_w.x + {p}_w.y + {p}_w.z, 1e-5);");
            ctx.Statements.Add($"float2 {p}_uvX = {p}_pos.zy * {p}_tile;");
            ctx.Statements.Add($"float2 {p}_uvY = {p}_pos.xz * {p}_tile;");
            ctx.Statements.Add($"float2 {p}_uvZ = {p}_pos.xy * {p}_tile;");

            string sampleCall = ctx.Stage == EvalStage.Vertex
                ? $"SAMPLE_TEXTURE2D_LOD({texName}, {sampName}, {{0}}, 0.0)"
                : $"SAMPLE_TEXTURE2D({texName}, {sampName}, {{0}})";

            if (texType == 1)
            {
                // Triplanar Normal: UnpackNormal + Whiteout normal blend per Unity 17.0 Triplanar Node contract
                ctx.Statements.Add($"float3 {p}_nx = UnpackNormal({string.Format(sampleCall, p + "_uvX")});");
                ctx.Statements.Add($"float3 {p}_ny = UnpackNormal({string.Format(sampleCall, p + "_uvY")});");
                ctx.Statements.Add($"float3 {p}_nz = UnpackNormal({string.Format(sampleCall, p + "_uvZ")});");
                ctx.Statements.Add($"float3 {p}_wx = float3(abs({p}_nx.z) * {p}_nrm.x, {p}_nx.y + {p}_nrm.y, {p}_nx.x + {p}_nrm.z);");
                ctx.Statements.Add($"float3 {p}_wy = float3({p}_ny.x + {p}_nrm.x, abs({p}_ny.z) * {p}_nrm.y, {p}_ny.y + {p}_nrm.z);");
                ctx.Statements.Add($"float3 {p}_wz = float3({p}_nz.x + {p}_nrm.x, {p}_nz.y + {p}_nrm.y, abs({p}_nz.z) * {p}_nrm.z);");
                ctx.Statements.Add($"float3 {p}_ws = SafeNormalize({p}_wx * {p}_w.x + {p}_wy * {p}_w.y + {p}_wz * {p}_w.z);");
                if (inputSpace == 0)
                    ctx.Statements.Add($"{p}_ws = TransformObjectToWorldNormal({p}_ws);");
                string outExpr;
                if (normalOutSpace == 0)
                    outExpr = $"TransformWorldToObjectNormal({p}_ws)";
                else if (normalOutSpace == 2 || normalOutSpace == 4)
                    outExpr = $"{p}_ws";
                else
                    outExpr = $"TransformWorldToTangent({p}_ws, sg_TangentToWorld)";
                ctx.Statements.Add($"float3 {p}_out = {outExpr};");
                return EvalValue.FromExpr($"{p}_out", ValueKind.Float3);
            }
            else
            {
                ctx.Statements.Add($"float4 {p}_x = {string.Format(sampleCall, p + "_uvX")};");
                ctx.Statements.Add($"float4 {p}_y = {string.Format(sampleCall, p + "_uvY")};");
                ctx.Statements.Add($"float4 {p}_z = {string.Format(sampleCall, p + "_uvZ")};");
                ctx.Statements.Add($"float4 {p}_out = {p}_x * {p}_w.x + {p}_y * {p}_w.y + {p}_z * {p}_w.z;");
                return EvalValue.FromExpr($"{p}_out", ValueKind.Float4);
            }
        }

        private static EvalValue EvalSampleTexture2DArray(EvalContext ctx, ParsedNode node, int outSlotId)
        {
            var (texName, sampName) = ResolveTextureAndSampler(ctx, node, 1, 4);
            if (string.IsNullOrEmpty(texName))
                return ExtractRgbaChannel(node, "float4(1.0, 1.0, 1.0, 1.0)", outSlotId);
            var uv = EvaluateInputSlot(ctx, node, 2, ValueKind.Float2);
            var idx = EvaluateInputSlot(ctx, node, 3, ValueKind.Float1);
            string tmp = ctx.NextTemp("texa");
            ctx.Statements.Add($"float4 {tmp} = SAMPLE_TEXTURE2D_ARRAY({texName}, {sampName}, {Cast(uv, ValueKind.Float2)}, {Cast(idx, ValueKind.Float1)});");
            return ExtractRgbaChannel(node, tmp, outSlotId);
        }

        private static EvalValue EvalSampleTexture3D(EvalContext ctx, ParsedNode node, int outSlotId)
        {
            var (texName, sampName) = ResolveTextureAndSampler(ctx, node, 1, 3);
            if (string.IsNullOrEmpty(texName))
                return ExtractRgbaChannel(node, "float4(1.0, 1.0, 1.0, 1.0)", outSlotId);
            var uv = EvaluateInputSlot(ctx, node, 2, ValueKind.Float3);
            string tmp = ctx.NextTemp("tex3");
            ctx.Statements.Add($"float4 {tmp} = SAMPLE_TEXTURE3D({texName}, {sampName}, {Cast(uv, ValueKind.Float3)});");
            return ExtractRgbaChannel(node, tmp, outSlotId);
        }

        private static EvalValue EvalSampleCubemap(EvalContext ctx, ParsedNode node, int outSlotId)
        {
            // SampleRawCubemapNode: 0=Out, 1=Cube, 2=Dir, 3=Sampler, 4=LOD
            int samplerSlot = 3;
            int lodSlot = 4;
            for (int i = 0; i < node.Slots.Count; i++)
            {
                var s = node.Slots[i];
                if (s.SlotType != 0) continue;
                if (s.Kind == ValueKind.SamplerState || string.Equals(s.ShaderOutputName, "Sampler", StringComparison.OrdinalIgnoreCase))
                    samplerSlot = s.Id;
                else if (string.Equals(s.ShaderOutputName, "LOD", StringComparison.OrdinalIgnoreCase))
                    lodSlot = s.Id;
            }
            var (texName, sampName) = ResolveTextureAndSampler(ctx, node, 1, samplerSlot);
            if (string.IsNullOrEmpty(texName))
                return EvalValue.FromExpr("float4(1.0, 1.0, 1.0, 1.0)", ValueKind.Float4);
            var dir = EvaluateInputSlot(ctx, node, 2, ValueKind.Float3);
            var lod = EvaluateInputSlot(ctx, node, lodSlot, ValueKind.Float1);
            return EmitVar(ctx, ValueKind.Float4,
                $"SAMPLE_TEXTURECUBE_LOD({texName}, {sampName}, {Cast(dir, ValueKind.Float3)}, {Cast(lod, ValueKind.Float1)})",
                "cube");
        }

        private static EvalValue EvalSamplerStateNode(EvalContext ctx, ParsedNode node)
        {
            int filter = node.Raw["m_Filter"]?.AsInt(0) ?? 0; // 0=Linear, 1=Point, 2=Trilinear
            int wrap = node.Raw["m_Wrap"]?.AsInt(0) ?? 0;     // 0=Repeat, 1=Clamp, 2=Mirror, 3=MirrorOnce
            string fStr = filter == 1 ? "Point" : (filter == 2 ? "Trilinear" : "Linear");
            string wStr = wrap == 1 ? "Clamp" : (wrap == 2 ? "Mirror" : (wrap == 3 ? "MirrorOnce" : "Repeat"));
            string inlineName = $"sampler_{fStr}{wStr}";
            ctx.RequiredInlineSamplers.Add(inlineName);
            return new EvalValue { Expr = inlineName, Kind = ValueKind.SamplerState, SamplerName = inlineName };
        }

        private static EvalValue EvalTextureAssetNode(EvalContext ctx, ParsedNode node, ValueKind kind)
        {
            string guid = ParsedGraph.ExtractSerializedTextureGuid(node.Raw?["m_Texture"] ?? node.Raw?["m_Cubemap"]);
            if (!string.IsNullOrEmpty(guid))
            {
                string propName = ctx.RegisterInlineTexture(guid, kind, node.ObjectId);
                return new EvalValue { Expr = propName, Kind = kind, TextureName = propName, SamplerName = "sampler" + propName };
            }
            return new EvalValue { Expr = "float4(1.0, 1.0, 1.0, 1.0)", Kind = kind, TextureName = string.Empty, SamplerName = string.Empty };
        }

        private static EvalValue EvalTexture2DProperties(EvalContext ctx, ParsedNode node, int outSlotId)
        {
            var tex = EvaluateInputSlot(ctx, node, 0);
            if (!string.IsNullOrEmpty(tex.TextureName))
            {
                if (node.ShortTypeName == "SplitTextureTransformNode")
                {
                    if (outSlotId == 1) return EvalValue.FromExpr($"{tex.TextureName}_ST.xy", ValueKind.Float2);
                    if (outSlotId == 2) return EvalValue.FromExpr($"{tex.TextureName}_ST.zw", ValueKind.Float2);
                    return EvalValue.FromExpr($"{tex.TextureName}_ST", ValueKind.Float4);
                }
                if (outSlotId == 1) return EvalValue.FromExpr($"{tex.TextureName}_TexelSize.z", ValueKind.Float1);
                if (outSlotId == 2) return EvalValue.FromExpr($"{tex.TextureName}_TexelSize.w", ValueKind.Float1);
                return EvalValue.FromExpr($"{tex.TextureName}_TexelSize", ValueKind.Float4);
            }
            if (outSlotId == 1 || outSlotId == 2) return EvalValue.FromExpr("1.0", ValueKind.Float1);
            return EvalValue.FromExpr("float4(1.0, 1.0, 1.0, 1.0)", ValueKind.Float4);
        }

        private static EvalValue EvalUrpSampleBuffer(EvalContext ctx, ParsedNode node)
        {
            string uvExpr = EvaluateScreenUvInput(ctx, node, 0);
            int bufType = node.Raw["m_BufferType"]?.AsInt(2) ?? 2; // 0=NormalWorldSpace, 1=MotionVectors, 2=BlitSource
            ctx.NeedsScreenPos = true;
            if (bufType == 0) // NormalWorldSpace
            {
                ctx.NeedsSceneNormals = true;
                return EmitVar(ctx, ValueKind.Float4, $"float4(SHADERGRAPH_SAMPLE_SCENE_NORMAL(({uvExpr})), 1.0)", "ubuf");
            }
            if (bufType == 1) // MotionVectors
            {
                return EvalValue.FromExpr("float4(0.0, 0.0, 0.0, 1.0)", ValueKind.Float4);
            }
            ctx.NeedsBlitTexture = true;
            return EmitVar(ctx, ValueKind.Float4, $"SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, ({uvExpr}))", "ubuf");
        }

        private static EvalValue EvalTimeNode(EvalContext ctx, int outSlotId)
        {
            string tp = (ctx != null && !string.IsNullOrEmpty(ctx.TimeParametersVar)) ? ctx.TimeParametersVar : "_TimeParameters";
            switch (outSlotId)
            {
                case 1: return EvalValue.FromExpr($"{tp}.y", ValueKind.Float1);
                case 2: return EvalValue.FromExpr($"{tp}.z", ValueKind.Float1);
                case 3: return EvalValue.FromExpr("unity_DeltaTime.x", ValueKind.Float1);
                case 4: return EvalValue.FromExpr("unity_DeltaTime.z", ValueKind.Float1);
                default: return EvalValue.FromExpr($"{tp}.x", ValueKind.Float1);
            }
        }

        private static EvalValue EvalObjectNode(int outSlotId)
        {
            if (outSlotId == 1)
                return EvalValue.FromExpr("float3(length(float3(UNITY_MATRIX_M[0].x, UNITY_MATRIX_M[1].x, UNITY_MATRIX_M[2].x)), length(float3(UNITY_MATRIX_M[0].y, UNITY_MATRIX_M[1].y, UNITY_MATRIX_M[2].y)), length(float3(UNITY_MATRIX_M[0].z, UNITY_MATRIX_M[1].z, UNITY_MATRIX_M[2].z)))", ValueKind.Float3);
            return EvalValue.FromExpr("float3(UNITY_MATRIX_M[0].w, UNITY_MATRIX_M[1].w, UNITY_MATRIX_M[2].w)", ValueKind.Float3);
        }

        private static EvalValue EvalCameraNode(int outSlotId)
        {
            switch (outSlotId)
            {
                case 1: return EvalValue.FromExpr("(-float3(UNITY_MATRIX_V[2].x, UNITY_MATRIX_V[2].y, UNITY_MATRIX_V[2].z))", ValueKind.Float3);
                case 2: return EvalValue.FromExpr("unity_OrthoParams.w", ValueKind.Float1);
                case 3: return EvalValue.FromExpr("_ProjectionParams.y", ValueKind.Float1);
                case 4: return EvalValue.FromExpr("_ProjectionParams.z", ValueKind.Float1);
                case 5: return EvalValue.FromExpr("_ProjectionParams.x", ValueKind.Float1);
                case 6: return EvalValue.FromExpr("unity_OrthoParams.x", ValueKind.Float1);
                case 7: return EvalValue.FromExpr("unity_OrthoParams.y", ValueKind.Float1);
                default: return EvalValue.FromExpr("_WorldSpaceCameraPos", ValueKind.Float3);
            }
        }

        private static EvalValue EvalTransformationMatrix(ParsedNode node)
        {
            int mt = node.Raw["m_matrixType"]?.AsInt(0) ?? 0;
            switch (mt)
            {
                case 0: return EvalValue.FromExpr("UNITY_MATRIX_M", ValueKind.Matrix4);
                case 1: return EvalValue.FromExpr("UNITY_MATRIX_I_M", ValueKind.Matrix4);
                case 2: return EvalValue.FromExpr("UNITY_MATRIX_V", ValueKind.Matrix4);
                case 3: return EvalValue.FromExpr("UNITY_MATRIX_I_V", ValueKind.Matrix4);
                case 4: return EvalValue.FromExpr("UNITY_MATRIX_P", ValueKind.Matrix4);
                case 5: return EvalValue.FromExpr("UNITY_MATRIX_I_P", ValueKind.Matrix4);
                case 6: return EvalValue.FromExpr("UNITY_MATRIX_VP", ValueKind.Matrix4);
                case 7: return EvalValue.FromExpr("UNITY_MATRIX_I_VP", ValueKind.Matrix4);
                default: return EvalValue.FromExpr("UNITY_MATRIX_M", ValueKind.Matrix4);
            }
        }

        private static EvalValue EvalMatrixLiteral(ParsedNode node, string t)
        {
            if (t == "Matrix2Node") return EvalValue.FromExpr("float2x2(1,0, 0,1)", ValueKind.Matrix2);
            if (t == "Matrix3Node") return EvalValue.FromExpr("float3x3(1,0,0, 0,1,0, 0,0,1)", ValueKind.Matrix3);
            return EvalValue.FromExpr("float4x4(1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1)", ValueKind.Matrix4);
        }

        private static EvalValue EvalBinaryOp(EvalContext ctx, ParsedNode node, string op, string hint)
        {
            var (a, b, k) = EvaluateDynamicPair(ctx, node, 0, 1);
            return EmitVar(ctx, k, $"({Cast(a, k)} {op} {Cast(b, k)})", hint);
        }

        private static EvalValue EvalMultiplyNode(EvalContext ctx, ParsedNode node)
        {
            var (a, b, k) = EvaluateDynamicPair(ctx, node, 0, 1);
            if (a.Kind == ValueKind.Matrix4 && b.Kind == ValueKind.Matrix4)
                return EmitVar(ctx, ValueKind.Matrix4, $"mul({a.Expr}, {b.Expr})", "mmul");
            if (a.Kind == ValueKind.Matrix3 && b.Kind == ValueKind.Matrix3)
                return EmitVar(ctx, ValueKind.Matrix3, $"mul({a.Expr}, {b.Expr})", "mmul");
            if (a.Kind == ValueKind.Matrix2 && b.Kind == ValueKind.Matrix2)
                return EmitVar(ctx, ValueKind.Matrix2, $"mul({a.Expr}, {b.Expr})", "mmul");
            if (a.Kind == ValueKind.Matrix4)
                return EmitVar(ctx, ValueKind.Float4, $"mul({a.Expr}, {Cast(b, ValueKind.Float4)})", "mmul");
            if (b.Kind == ValueKind.Matrix4)
                return EmitVar(ctx, ValueKind.Float4, $"mul({Cast(a, ValueKind.Float4)}, {b.Expr})", "mmul");
            if (a.Kind == ValueKind.Matrix3)
                return EmitVar(ctx, ValueKind.Float3, $"mul({a.Expr}, {Cast(b, ValueKind.Float3)})", "mmul");
            if (b.Kind == ValueKind.Matrix3)
                return EmitVar(ctx, ValueKind.Float3, $"mul({Cast(a, ValueKind.Float3)}, {b.Expr})", "mmul");
            if (a.Kind == ValueKind.Matrix2)
                return EmitVar(ctx, ValueKind.Float2, $"mul({a.Expr}, {Cast(b, ValueKind.Float2)})", "mmul");
            if (b.Kind == ValueKind.Matrix2)
                return EmitVar(ctx, ValueKind.Float2, $"mul({Cast(a, ValueKind.Float2)}, {b.Expr})", "mmul");
            return EmitVar(ctx, k, $"({Cast(a, k)} * {Cast(b, k)})", "mul");
        }

        private static EvalValue EvalDivideNode(EvalContext ctx, ParsedNode node)
        {
            var (a, b, k) = EvaluateDynamicPair(ctx, node, 0, 1);
            string be = Cast(b, k);
            return EmitVar(ctx, k, $"({Cast(a, k)} / (({be}) + step(abs({be}), {SplatLiteral(1e-6f, k)}) * {SplatLiteral(1e-5f, k)}))", "div");
        }

        private static EvalValue EvalPowerNode(EvalContext ctx, ParsedNode node)
        {
            var (a, b, k) = EvaluateDynamicPair(ctx, node, 0, 1);
            return EmitVar(ctx, k, $"pow(max({Cast(a, k)}, {SplatLiteral(1e-6f, k)}), {Cast(b, k)})", "pow");
        }

        private static EvalValue EvalBinaryFunc(EvalContext ctx, ParsedNode node, string func, string hint)
        {
            var (a, b, k) = EvaluateDynamicPair(ctx, node, 0, 1);
            return EmitVar(ctx, k, $"{func}({Cast(a, k)}, {Cast(b, k)})", hint);
        }

        private static EvalValue EvalStepNode(EvalContext ctx, ParsedNode node)
        {
            var (edge, x, k) = EvaluateDynamicPair(ctx, node, 0, 1);
            return EmitVar(ctx, k, $"step({Cast(edge, k)}, {Cast(x, k)})", "step");
        }

        private static EvalValue EvalLerpNode(EvalContext ctx, ParsedNode node)
        {
            var (a, b, t, k) = EvaluateDynamicTriple(ctx, node, 0, 1, 2);
            return EmitVar(ctx, k, $"lerp({Cast(a, k)}, {Cast(b, k)}, {Cast(t, k)})", "lerp");
        }

        private static EvalValue EvalInverseLerpNode(EvalContext ctx, ParsedNode node)
        {
            var (a, b, t, k) = EvaluateDynamicTriple(ctx, node, 0, 1, 2);
            string ae = Cast(a, k), be = Cast(b, k), te = Cast(t, k);
            string d = $"({be} - {ae})";
            return EmitVar(ctx, k, $"(({te} - {ae}) / (({d}) + step(abs({d}), {SplatLiteral(1e-6f, k)}) * {SplatLiteral(1e-5f, k)}))", "ilerp");
        }

        private static EvalValue EvalSmoothstepNode(EvalContext ctx, ParsedNode node)
        {
            var (e1, e2, x, k) = EvaluateDynamicTriple(ctx, node, 0, 1, 2);
            return EmitVar(ctx, k, $"smoothstep({Cast(e1, k)}, {Cast(e2, k)}, {Cast(x, k)})", "sstep");
        }

        private static EvalValue EvalClampNode(EvalContext ctx, ParsedNode node)
        {
            var (x, mn, mx, k) = EvaluateDynamicTriple(ctx, node, 0, 1, 2);
            return EmitVar(ctx, k, $"clamp({Cast(x, k)}, {Cast(mn, k)}, {Cast(mx, k)})", "clp");
        }

        private static EvalValue EvalRemapNode(EvalContext ctx, ParsedNode node)
        {
            var x = EvaluateInputSlot(ctx, node, 0);
            var inMinMax = EvaluateInputSlot(ctx, node, 1, ValueKind.Float2);
            var outMinMax = EvaluateInputSlot(ctx, node, 2, ValueKind.Float2);
            var k = x.Kind == ValueKind.Dynamic ? ValueKind.Float1 : x.Kind;
            string im = Cast(inMinMax, ValueKind.Float2);
            string om = Cast(outMinMax, ValueKind.Float2);
            string d = $"({im}.y - {im}.x)";
            return EmitVar(ctx, k,
                $"({om}.x + ({Cast(x, k)} - {im}.x) * ({om}.y - {om}.x) / (({d}) + step(abs({d}), 1e-6) * 1e-5))",
                "remap");
        }

        private static EvalValue EvalUnaryFunc(EvalContext ctx, ParsedNode node, string func, string hint)
        {
            var a = EvaluateInputSlot(ctx, node, 0);
            return EmitVar(ctx, a.Kind, $"{func}({a.Expr})", hint);
        }

        private static EvalValue EvalUnaryExpr(EvalContext ctx, ParsedNode node, Func<string, string> builder, string hint)
        {
            var a = EvaluateInputSlot(ctx, node, 0);
            return EmitVar(ctx, a.Kind, builder(a.Expr), hint);
        }

        private static EvalValue EvalSafeSqrt(EvalContext ctx, ParsedNode node)
        {
            var a = EvaluateInputSlot(ctx, node, 0);
            return EmitVar(ctx, a.Kind, $"sqrt(max({a.Expr}, {SplatLiteral(0f, a.Kind)}))", "sqrt");
        }

        private static EvalValue EvalSafeRsqrt(EvalContext ctx, ParsedNode node)
        {
            var a = EvaluateInputSlot(ctx, node, 0);
            return EmitVar(ctx, a.Kind, $"rsqrt(max({a.Expr}, {SplatLiteral(1e-6f, a.Kind)}))", "rsqrt");
        }

        private static EvalValue EvalReciprocal(EvalContext ctx, ParsedNode node)
        {
            var a = EvaluateInputSlot(ctx, node, 0);
            return EmitVar(ctx, a.Kind, $"(1.0 / (({a.Expr}) + step(abs({a.Expr}), {SplatLiteral(1e-6f, a.Kind)}) * {SplatLiteral(1e-5f, a.Kind)}))", "rcp");
        }

        private static EvalValue EvalRotateAboutAxis(EvalContext ctx, ParsedNode node)
        {
            var inp = EvaluateInputSlot(ctx, node, 0, ValueKind.Float3);
            var axis = EvaluateInputSlot(ctx, node, 1, ValueKind.Float3);
            var rot = EvaluateInputSlot(ctx, node, 2, ValueKind.Float1);
            int unit = node.Raw["m_Unit"]?.AsInt(0) ?? 0; // 0=Radians, 1=Degrees
            string ang = unit == 1 ? $"radians({Cast(rot, ValueKind.Float1)})" : Cast(rot, ValueKind.Float1);
            string p = ctx.NextTemp("raa");
            ctx.Statements.Add($"float {p}_s = sin({ang});");
            ctx.Statements.Add($"float {p}_c = cos({ang});");
            ctx.Statements.Add($"float3 {p}_ax = SafeNormalize({Cast(axis, ValueKind.Float3)});");
            ctx.Statements.Add($"float3 {p}_v = {Cast(inp, ValueKind.Float3)};");
            ctx.Statements.Add($"float3 {p}_out = {p}_v * {p}_c + cross({p}_ax, {p}_v) * {p}_s + {p}_ax * dot({p}_ax, {p}_v) * (1.0 - {p}_c);");
            return EvalValue.FromExpr($"{p}_out", ValueKind.Float3);
        }

        private static EvalValue EvalTransformNode(EvalContext ctx, ParsedNode node)
        {
            var inp = EvaluateInputSlot(ctx, node, 0, ValueKind.Float3);
            string v = Cast(inp, ValueKind.Float3);
            int src = node.Raw["m_Conversion"]?["from"]?.AsInt(0) ?? 0; // 0=Object,1=View,2=World,3=Tangent,4=AbsoluteWorld
            int dst = node.Raw["m_Conversion"]?["to"]?.AsInt(2) ?? 2;
            int convType = node.Raw["m_ConversionType"]?.AsInt(0) ?? 0; // 0=Position, 1=Direction, 2=Normal
            if (src == dst) return inp;

            // Convert src -> World, then World -> dst
            string ws = v;
            if (convType == 0)
            {
                if (src == 0) ws = $"TransformObjectToWorld({v})";
                else if (src == 1) ws = $"TransformViewToWorld({v})";
                else if (src == 3) ws = $"TransformTangentToWorld({v}, sg_TangentToWorld)";

                if (dst == 0) return EmitVar(ctx, ValueKind.Float3, $"TransformWorldToObject({ws})", "tr");
                if (dst == 1) return EmitVar(ctx, ValueKind.Float3, $"TransformWorldToView({ws})", "tr");
                if (dst == 3) return EmitVar(ctx, ValueKind.Float3, $"TransformWorldToTangent({ws}, sg_TangentToWorld)", "tr");
                return EmitVar(ctx, ValueKind.Float3, ws, "tr");
            }
            else
            {
                if (src == 0) ws = convType == 2 ? $"TransformObjectToWorldNormal({v})" : $"TransformObjectToWorldDir({v}, false)";
                else if (src == 1) ws = $"TransformViewToWorldDir({v}, false)";
                else if (src == 3) ws = $"TransformTangentToWorldDir({v}, sg_TangentToWorld, false)";

                if (dst == 0) return EmitVar(ctx, ValueKind.Float3, convType == 2 ? $"TransformWorldToObjectNormal({ws})" : $"TransformWorldToObjectDir({ws}, false)", "tr");
                if (dst == 1) return EmitVar(ctx, ValueKind.Float3, $"TransformWorldToViewDir({ws}, false)", "tr");
                if (dst == 3) return EmitVar(ctx, ValueKind.Float3, $"TransformWorldToTangentDir({ws}, sg_TangentToWorld, false)", "tr");
                return EmitVar(ctx, ValueKind.Float3, ws, "tr");
            }
        }

        private static EvalValue EvalDitherNode(EvalContext ctx, ParsedNode node)
        {
            ctx.NeedsScreenPos = true;
            var inp = EvaluateInputSlot(ctx, node, 0, ValueKind.Float1);
            var sp = IsSlotConnected(ctx, node, 1)
                ? Cast(EvaluateInputSlot(ctx, node, 1, ValueKind.Float4), ValueKind.Float4)
                : "sg_ScreenPosNorm";
            ctx.RequiredHelperBlocks.Add("dither");
            return EmitVar(ctx, ValueKind.Float1, $"({Cast(inp, ValueKind.Float1)} - SG_BayerDither(({sp}).xy * _ScreenParams.xy))", "dith");
        }

        private static EvalValue EvalSplitNode(EvalContext ctx, ParsedNode node, int outSlotId)
        {
            var inp = EvaluateInputSlot(ctx, node, 0);
            string v4 = Cast(inp, ValueKind.Float4);
            switch (outSlotId)
            {
                case 1: return EvalValue.FromExpr($"({v4}).r", ValueKind.Float1);
                case 2: return EvalValue.FromExpr($"({v4}).g", ValueKind.Float1);
                case 3: return EvalValue.FromExpr($"({v4}).b", ValueKind.Float1);
                case 4: return EvalValue.FromExpr($"({v4}).a", ValueKind.Float1);
                default: return EvalValue.FromExpr($"({v4}).r", ValueKind.Float1);
            }
        }

        private static EvalValue EvalCombineNode(EvalContext ctx, ParsedNode node, int outSlotId)
        {
            string r = Cast(EvaluateInputSlot(ctx, node, 0, ValueKind.Float1), ValueKind.Float1);
            string g = Cast(EvaluateInputSlot(ctx, node, 1, ValueKind.Float1), ValueKind.Float1);
            string b = Cast(EvaluateInputSlot(ctx, node, 2, ValueKind.Float1), ValueKind.Float1);
            string a = Cast(EvaluateInputSlot(ctx, node, 3, ValueKind.Float1), ValueKind.Float1);
            if (outSlotId == 5) return EmitVar(ctx, ValueKind.Float3, $"float3({r}, {g}, {b})", "cmb3");
            if (outSlotId == 6) return EmitVar(ctx, ValueKind.Float2, $"float2({r}, {g})", "cmb2");
            return EmitVar(ctx, ValueKind.Float4, $"float4({r}, {g}, {b}, {a})", "cmb4");
        }

        private static EvalValue EvalSwizzleNode(EvalContext ctx, ParsedNode node)
        {
            var inp = EvaluateInputSlot(ctx, node, 0);
            string mask = (node.Raw["convertedMask"] ?? node.Raw["_maskInput"] ?? node.Raw["m_Mask"])?.AsString("xyzw") ?? "xyzw";
            // Validate swizzle chars and pad input to float4 so any x/y/z/w works
            var sb = new StringBuilder(4);
            for (int i = 0; i < mask.Length && sb.Length < 4; i++)
            {
                char c = char.ToLowerInvariant(mask[i]);
                if (c == 'x' || c == 'y' || c == 'z' || c == 'w' || c == 'r' || c == 'g' || c == 'b' || c == 'a')
                    sb.Append(c);
            }
            if (sb.Length == 0) sb.Append('x');
            string sw = sb.ToString();
            ValueKind k = KindFromCount(sw.Length);
            return EmitVar(ctx, k, $"({Cast(inp, ValueKind.Float4)}).{sw}", "swz");
        }

        private static EvalValue EvalChannelMaskNode(EvalContext ctx, ParsedNode node)
        {
            var inp = EvaluateInputSlot(ctx, node, 0);
            int mask = node.Raw["m_ChannelMask"]?.AsInt(15) ?? 15;
            float mx = (mask & 1) != 0 ? 1f : 0f;
            float my = (mask & 2) != 0 ? 1f : 0f;
            float mz = (mask & 4) != 0 ? 1f : 0f;
            float mw = (mask & 8) != 0 ? 1f : 0f;
            var k = inp.Kind == ValueKind.Dynamic ? ValueKind.Float4 : inp.Kind;
            string mExpr = k == ValueKind.Float1 ? Fmt(mx)
                : (k == ValueKind.Float2 ? $"float2({Fmt(mx)}, {Fmt(my)})"
                : (k == ValueKind.Float3 ? $"float3({Fmt(mx)}, {Fmt(my)}, {Fmt(mz)})"
                : $"float4({Fmt(mx)}, {Fmt(my)}, {Fmt(mz)}, {Fmt(mw)})"));
            return EmitVar(ctx, k, $"({Cast(inp, k)} * {mExpr})", "cmask");
        }

        private static EvalValue EvalFlipNode(EvalContext ctx, ParsedNode node)
        {
            var inp = EvaluateInputSlot(ctx, node, 0);
            var k = inp.Kind == ValueKind.Dynamic ? ValueKind.Float4 : inp.Kind;
            float fx = (node.Raw["m_RedChannel"]?.AsBool(false) ?? false) ? -1f : 1f;
            float fy = (node.Raw["m_GreenChannel"]?.AsBool(false) ?? false) ? -1f : 1f;
            float fz = (node.Raw["m_BlueChannel"]?.AsBool(false) ?? false) ? -1f : 1f;
            float fw = (node.Raw["m_AlphaChannel"]?.AsBool(false) ?? false) ? -1f : 1f;
            string mExpr = k == ValueKind.Float1 ? Fmt(fx)
                : (k == ValueKind.Float2 ? $"float2({Fmt(fx)}, {Fmt(fy)})"
                : (k == ValueKind.Float3 ? $"float3({Fmt(fx)}, {Fmt(fy)}, {Fmt(fz)})"
                : $"float4({Fmt(fx)}, {Fmt(fy)}, {Fmt(fz)}, {Fmt(fw)})"));
            return EmitVar(ctx, k, $"({Cast(inp, k)} * {mExpr})", "flip");
        }

        private static EvalValue EvalRotateUvNode(EvalContext ctx, ParsedNode node)
        {
            var uv = EvaluateInputSlot(ctx, node, 0, ValueKind.Float2);
            var center = EvaluateInputSlot(ctx, node, 1, ValueKind.Float2);
            var rot = EvaluateInputSlot(ctx, node, 2, ValueKind.Float1);
            int unit = node.Raw["m_Unit"]?.AsInt(0) ?? 0; // 0=Radians, 1=Degrees
            string ang = unit == 1 ? $"radians({Cast(rot, ValueKind.Float1)})" : Cast(rot, ValueKind.Float1);
            string p = ctx.NextTemp("ruv");
            ctx.Statements.Add($"float2 {p}_d = {Cast(uv, ValueKind.Float2)} - {Cast(center, ValueKind.Float2)};");
            ctx.Statements.Add($"float {p}_c = cos({ang}); float {p}_s = sin({ang});");
            ctx.Statements.Add($"float2 {p}_out = float2({p}_d.x * {p}_c - {p}_d.y * {p}_s, {p}_d.x * {p}_s + {p}_d.y * {p}_c) + {Cast(center, ValueKind.Float2)};");
            return EvalValue.FromExpr($"{p}_out", ValueKind.Float2);
        }

        private static EvalValue EvalFlipbookNode(EvalContext ctx, ParsedNode node)
        {
            var uv = EvaluateInputSlot(ctx, node, 0, ValueKind.Float2);
            var w = EvaluateInputSlot(ctx, node, 1, ValueKind.Float1);
            var h = EvaluateInputSlot(ctx, node, 2, ValueKind.Float1);
            var tile = EvaluateInputSlot(ctx, node, 3, ValueKind.Float1);
            string p = ctx.NextTemp("fb");
            ctx.Statements.Add($"float {p}_w = max({Cast(w, ValueKind.Float1)}, 1.0);");
            ctx.Statements.Add($"float {p}_h = max({Cast(h, ValueKind.Float1)}, 1.0);");
            ctx.Statements.Add($"float {p}_t = floor(fmod(max({Cast(tile, ValueKind.Float1)}, 0.0), {p}_w * {p}_h));");
            ctx.Statements.Add($"float2 {p}_uv = ({Cast(uv, ValueKind.Float2)} + float2(fmod({p}_t, {p}_w), {p}_h - 1.0 - floor({p}_t / {p}_w))) / float2({p}_w, {p}_h);");
            return EvalValue.FromExpr($"{p}_uv", ValueKind.Float2);
        }

        private static EvalValue EvalPolarCoordinatesNode(EvalContext ctx, ParsedNode node)
        {
            var uv = EvaluateInputSlot(ctx, node, 0, ValueKind.Float2);
            var center = EvaluateInputSlot(ctx, node, 1, ValueKind.Float2);
            var radScale = EvaluateInputSlot(ctx, node, 2, ValueKind.Float1);
            var lenScale = EvaluateInputSlot(ctx, node, 3, ValueKind.Float1);
            string p = ctx.NextTemp("pol");
            ctx.Statements.Add($"float2 {p}_d = {Cast(uv, ValueKind.Float2)} - {Cast(center, ValueKind.Float2)};");
            ctx.Statements.Add($"float2 {p}_out = float2(length({p}_d) * 2.0 * {Cast(radScale, ValueKind.Float1)}, atan2({p}_d.x, {p}_d.y) * (1.0 / 6.2831853) * {Cast(lenScale, ValueKind.Float1)});");
            return EvalValue.FromExpr($"{p}_out", ValueKind.Float2);
        }

        private static EvalValue EvalRadialShearNode(EvalContext ctx, ParsedNode node)
        {
            var uv = EvaluateInputSlot(ctx, node, 0, ValueKind.Float2);
            var center = EvaluateInputSlot(ctx, node, 1, ValueKind.Float2);
            var str = EvaluateInputSlot(ctx, node, 2, ValueKind.Float2);
            var off = EvaluateInputSlot(ctx, node, 3, ValueKind.Float2);
            string p = ctx.NextTemp("rsh");
            ctx.Statements.Add($"float2 {p}_d = {Cast(uv, ValueKind.Float2)} - {Cast(center, ValueKind.Float2)};");
            ctx.Statements.Add($"float {p}_d2 = dot({p}_d, {p}_d);");
            ctx.Statements.Add($"float2 {p}_out = {Cast(uv, ValueKind.Float2)} + float2({p}_d.y, -{p}_d.x) * ({p}_d2 * {Cast(str, ValueKind.Float2)}) + {Cast(off, ValueKind.Float2)};");
            return EvalValue.FromExpr($"{p}_out", ValueKind.Float2);
        }

        private static EvalValue EvalTwirlNode(EvalContext ctx, ParsedNode node)
        {
            var uv = EvaluateInputSlot(ctx, node, 0, ValueKind.Float2);
            var center = EvaluateInputSlot(ctx, node, 1, ValueKind.Float2);
            var str = EvaluateInputSlot(ctx, node, 2, ValueKind.Float1);
            var off = EvaluateInputSlot(ctx, node, 3, ValueKind.Float2);
            string p = ctx.NextTemp("tw");
            ctx.Statements.Add($"float2 {p}_d = {Cast(uv, ValueKind.Float2)} - {Cast(center, ValueKind.Float2)};");
            ctx.Statements.Add($"float {p}_a = {Cast(str, ValueKind.Float1)} * length({p}_d);");
            ctx.Statements.Add($"float {p}_c = cos({p}_a); float {p}_s = sin({p}_a);");
            ctx.Statements.Add($"float2 {p}_out = float2({p}_c * {p}_d.x - {p}_s * {p}_d.y, {p}_s * {p}_d.x + {p}_c * {p}_d.y) + {Cast(center, ValueKind.Float2)} + {Cast(off, ValueKind.Float2)};");
            return EvalValue.FromExpr($"{p}_out", ValueKind.Float2);
        }

        private static EvalValue EvalSpherizeNode(EvalContext ctx, ParsedNode node)
        {
            var uv = EvaluateInputSlot(ctx, node, 0, ValueKind.Float2);
            var center = EvaluateInputSlot(ctx, node, 1, ValueKind.Float2);
            var str = EvaluateInputSlot(ctx, node, 2, ValueKind.Float1);
            var off = EvaluateInputSlot(ctx, node, 3, ValueKind.Float2);
            string p = ctx.NextTemp("sph");
            ctx.Statements.Add($"float2 {p}_d = {Cast(uv, ValueKind.Float2)} - {Cast(center, ValueKind.Float2)};");
            ctx.Statements.Add($"float {p}_d2 = dot({p}_d, {p}_d);");
            ctx.Statements.Add($"float2 {p}_out = {Cast(uv, ValueKind.Float2)} + {p}_d * ({p}_d2 * {p}_d2 * {Cast(str, ValueKind.Float1)}) + {Cast(off, ValueKind.Float2)};");
            return EvalValue.FromExpr($"{p}_out", ValueKind.Float2);
        }

        private static EvalValue EvalComparisonNode(EvalContext ctx, ParsedNode node)
        {
            var a = EvaluateInputSlot(ctx, node, 0, ValueKind.Float1);
            var b = EvaluateInputSlot(ctx, node, 1, ValueKind.Float1);
            int cmp = node.Raw["m_ComparisonType"]?.AsInt(0) ?? 0;
            string op;
            switch (cmp)
            {
                case 0: op = "=="; break;
                case 1: op = "!="; break;
                case 2: op = "<"; break;
                case 3: op = "<="; break;
                case 4: op = ">"; break;
                case 5: op = ">="; break;
                default: op = "=="; break;
            }
            return EmitVar(ctx, ValueKind.Bool, $"(({Cast(a, ValueKind.Float1)}) {op} ({Cast(b, ValueKind.Float1)}))", "cmp");
        }

        private static int ReadNoiseHashType(ParsedNode node)
        {
            if (node?.Raw == null)
                return 1;
            if (node.Raw["m_HashType"] != null)
                return node.Raw["m_HashType"].AsInt(0);
            int sgVersion = node.Raw["m_SGVersion"]?.AsInt(0) ?? 0;
            return sgVersion < 1 ? 1 : 0;
        }

        private static EvalValue EvalSimpleNoise(EvalContext ctx, ParsedNode node)
        {
            int hashType = ReadNoiseHashType(node);
            bool deterministic = hashType == 0;
            ctx.RequiredHelperBlocks.Add(deterministic ? "simple_noise_det" : "simple_noise_legacy");
            var uv = EvaluateInputSlot(ctx, node, 0, ValueKind.Float2);
            var scale = EvaluateInputSlot(ctx, node, 1, ValueKind.Float1);
            string fn = deterministic ? "SG_SimpleNoise_Det" : "SG_SimpleNoise_Legacy";
            return EmitVar(ctx, ValueKind.Float1, $"{fn}({Cast(uv, ValueKind.Float2)}, {Cast(scale, ValueKind.Float1)})", "sn");
        }

        private static EvalValue EvalGradientNoise(EvalContext ctx, ParsedNode node)
        {
            int hashType = ReadNoiseHashType(node);
            bool deterministic = hashType == 0;
            ctx.RequiredHelperBlocks.Add(deterministic ? "grad_noise_det" : "grad_noise_legacy");
            var uv = EvaluateInputSlot(ctx, node, 0, ValueKind.Float2);
            var scale = EvaluateInputSlot(ctx, node, 1, ValueKind.Float1);
            string fn = deterministic ? "SG_GradientNoise_Det" : "SG_GradientNoise_Legacy";
            return EmitVar(ctx, ValueKind.Float1, $"{fn}({Cast(uv, ValueKind.Float2)}, {Cast(scale, ValueKind.Float1)})", "gn");
        }

        private static EvalValue EvalVoronoi(EvalContext ctx, ParsedNode node, int outSlotId)
        {
            int hashType = ReadNoiseHashType(node);
            bool deterministic = hashType == 0;
            ctx.RequiredHelperBlocks.Add(deterministic ? "voronoi_det" : "voronoi_legacy");
            var uv = EvaluateInputSlot(ctx, node, 0, ValueKind.Float2);
            var angle = EvaluateInputSlot(ctx, node, 1, ValueKind.Float1);
            var density = EvaluateInputSlot(ctx, node, 2, ValueKind.Float1);
            string tmp = ctx.NextTemp("vor");
            string fn = deterministic ? "SG_Voronoi_Det" : "SG_Voronoi_Legacy";
            ctx.Statements.Add($"float2 {tmp} = {fn}({Cast(uv, ValueKind.Float2)}, {Cast(angle, ValueKind.Float1)}, {Cast(density, ValueKind.Float1)});");
            ctx.SetMemo(node.ObjectId, 3, EvalValue.FromExpr($"{tmp}.x", ValueKind.Float1));
            ctx.SetMemo(node.ObjectId, 4, EvalValue.FromExpr($"{tmp}.y", ValueKind.Float1));
            return outSlotId == 4
                ? EvalValue.FromExpr($"{tmp}.y", ValueKind.Float1)
                : EvalValue.FromExpr($"{tmp}.x", ValueKind.Float1);
        }

        private static EvalValue EvalRandomRange(EvalContext ctx, ParsedNode node)
        {
            var seed = EvaluateInputSlot(ctx, node, 0, ValueKind.Float2);
            var mn = EvaluateInputSlot(ctx, node, 1, ValueKind.Float1);
            var mx = EvaluateInputSlot(ctx, node, 2, ValueKind.Float1);
            string s = Cast(seed, ValueKind.Float2);
            return EmitVar(ctx, ValueKind.Float1,
                $"lerp({Cast(mn, ValueKind.Float1)}, {Cast(mx, ValueKind.Float1)}, frac(sin(dot({s}, float2(12.9898, 78.233))) * 43758.5453))",
                "rnd");
        }

        private static EvalValue EvalCheckerboard(EvalContext ctx, ParsedNode node)
        {
            var uv = EvaluateInputSlot(ctx, node, 0, ValueKind.Float2);
            var colA = EvaluateInputSlot(ctx, node, 1, ValueKind.Float3);
            var colB = EvaluateInputSlot(ctx, node, 2, ValueKind.Float3);
            var freq = EvaluateInputSlot(ctx, node, 3, ValueKind.Float2);
            string p = ctx.NextTemp("chk");
            ctx.Statements.Add($"float2 {p}_u = floor({Cast(uv, ValueKind.Float2)} * {Cast(freq, ValueKind.Float2)});");
            ctx.Statements.Add($"float {p}_m = fmod(abs({p}_u.x + {p}_u.y), 2.0);");
            ctx.Statements.Add($"float3 {p}_out = lerp({Cast(colA, ValueKind.Float3)}, {Cast(colB, ValueKind.Float3)}, step(0.5, {p}_m));");
            return EvalValue.FromExpr($"{p}_out", ValueKind.Float3);
        }

        private static EvalValue EvalEllipse(EvalContext ctx, ParsedNode node)
        {
            var uv = EvaluateInputSlot(ctx, node, 0, ValueKind.Float2);
            var w = EvaluateInputSlot(ctx, node, 1, ValueKind.Float1);
            var h = EvaluateInputSlot(ctx, node, 2, ValueKind.Float1);
            string p = ctx.NextTemp("ell");
            ctx.Statements.Add($"float {p}_d = length(({Cast(uv, ValueKind.Float2)} * 2.0 - 1.0) / max(float2({Cast(w, ValueKind.Float1)}, {Cast(h, ValueKind.Float1)}), float2(1e-5, 1e-5)));");
            ctx.Statements.Add($"float {p}_out = saturate(1.0 - {p}_d);");
            return EvalValue.FromExpr($"{p}_out", ValueKind.Float1);
        }

        private static EvalValue EvalRectangle(EvalContext ctx, ParsedNode node)
        {
            var uv = EvaluateInputSlot(ctx, node, 0, ValueKind.Float2);
            var w = EvaluateInputSlot(ctx, node, 1, ValueKind.Float1);
            var h = EvaluateInputSlot(ctx, node, 2, ValueKind.Float1);
            string p = ctx.NextTemp("rect");
            ctx.Statements.Add($"float2 {p}_d = abs({Cast(uv, ValueKind.Float2)} * 2.0 - 1.0) - float2({Cast(w, ValueKind.Float1)}, {Cast(h, ValueKind.Float1)});");
            ctx.Statements.Add($"float {p}_out = step(max({p}_d.x, {p}_d.y), 0.0);");
            return EvalValue.FromExpr($"{p}_out", ValueKind.Float1);
        }

        private static EvalValue EvalWaveNode(EvalContext ctx, ParsedNode node, string t)
        {
            var inp = EvaluateInputSlot(ctx, node, 0);
            var k = inp.Kind == ValueKind.Dynamic ? ValueKind.Float1 : inp.Kind;
            string e = Cast(inp, k);
            if (t == "SawtoothWaveNode") return EmitVar(ctx, k, $"(2.0 * ({e} - floor(0.5 + {e})))", "saw");
            if (t == "SquareWaveNode") return EmitVar(ctx, k, $"(1.0 - 2.0 * round(frac({e})))", "sqw");
            if (t == "TriangleWaveNode") return EmitVar(ctx, k, $"(2.0 * abs(2.0 * ({e} - floor(0.5 + {e}))) - 1.0)", "triw");
            return EmitVar(ctx, k, $"sin({e})", "nsw");
        }

        private static EvalValue EvalBlendNode(EvalContext ctx, ParsedNode node)
        {
            var (baseVal, blendVal, k) = EvaluateDynamicPair(ctx, node, 0, 1);
            // Slot 2 is Out (Output); Opacity is Input slot 3! Do NOT clamp Opacity (materials legitimately pass > 1.0).
            var opacity = EvaluateInputByNameOrId(ctx, node, "Opacity", 3, ValueKind.Float1);
            string hlslT = HlslType(k);
            string p = ctx.NextTemp("bld");
            ctx.Statements.Add($"{hlslT} {p}_b = {Cast(baseVal, k)};");
            ctx.Statements.Add($"{hlslT} {p}_s = {Cast(blendVal, k)};");
            string b = p + "_b";
            string s = p + "_s";
            int mode = node.Raw["m_BlendMode"]?.AsInt(21) ?? 21;

            string eps12 = SplatLiteral(1e-12f, k);
            string eps6 = SplatLiteral(1e-6f, k);
            string near1 = SplatLiteral(0.999999f, k);
            string zero = SplatLiteral(0.0f, k);
            string half = SplatLiteral(0.5f, k);
            string one = SplatLiteral(1.0f, k);

            string blended;
            switch (mode)
            {
                case 0: // Burn
                    blended = $"({one} - ({one} - {s}) / ({b} + {eps12}))"; break;
                case 1: // Darken
                    blended = $"min({s}, {b})"; break;
                case 2: // Difference
                    blended = $"abs({s} - {b})"; break;
                case 3: // Dodge
                    blended = $"({b} / ({one} - clamp({s}, {eps6}, {near1})))"; break;
                case 4: // Divide
                    blended = $"({b} / ({s} + {eps12}))"; break;
                case 5: // Exclusion
                    blended = $"({s} + {b} - 2.0 * {s} * {b})"; break;
                case 6: // HardLight
                {
                    ctx.Statements.Add($"{hlslT} {p}_c = step({s}, {half});");
                    blended = $"({p}_c * (2.0 * {b} * {s}) + ({one} - {p}_c) * ({one} - 2.0 * ({one} - {b}) * ({one} - {s})))";
                    break;
                }
                case 7: // HardMix
                    blended = $"step({one} - {b}, {s})"; break;
                case 8: // Lighten
                    blended = $"max({s}, {b})"; break;
                case 9: // LinearBurn
                    blended = $"({b} + {s} - {one})"; break;
                case 10: // LinearDodge
                    blended = $"({b} + {s})"; break;
                case 11: // LinearLight
                    blended = $"lerp(max({b} + 2.0 * {s} - {one}, {zero}), min({b} + 2.0 * ({s} - {half}), {one}), step({half}, {s}))"; break;
                case 12: // LinearLightAddSub
                    blended = $"({s} + 2.0 * {b} - {one})"; break;
                case 13: // Multiply
                    blended = $"({b} * {s})"; break;
                case 14: // Negation
                    blended = $"({one} - abs({one} - {s} - {b}))"; break;
                case 15: // Overlay
                {
                    ctx.Statements.Add($"{hlslT} {p}_c = step({b}, {half});");
                    blended = $"({p}_c * (2.0 * {b} * {s}) + ({one} - {p}_c) * ({one} - 2.0 * ({one} - {b}) * ({one} - {s})))";
                    break;
                }
                case 16: // PinLight
                {
                    ctx.Statements.Add($"{hlslT} {p}_c = step({half}, {s});");
                    blended = $"({p}_c * max(2.0 * ({b} - {half}), {s}) + ({one} - {p}_c) * min(2.0 * {b}, {s}))";
                    break;
                }
                case 17: // Screen
                    blended = $"({one} - ({one} - {s}) * ({one} - {b}))"; break;
                case 18: // SoftLight
                {
                    ctx.Statements.Add($"{hlslT} {p}_r1 = 2.0 * {b} * {s} + {b} * {b} * ({one} - 2.0 * {s});");
                    ctx.Statements.Add($"{hlslT} {p}_r2 = sqrt(max({b}, {zero})) * (2.0 * {s} - {one}) + 2.0 * {b} * ({one} - {s});");
                    ctx.Statements.Add($"{hlslT} {p}_c = step({half}, {s});");
                    blended = $"({p}_c * {p}_r2 + ({one} - {p}_c) * {p}_r1)";
                    break;
                }
                case 19: // Subtract
                    blended = $"({b} - {s})"; break;
                case 20: // VividLight
                {
                    ctx.Statements.Add($"{hlslT} {p}_bv = clamp({b}, {eps6}, {near1});");
                    ctx.Statements.Add($"{hlslT} {p}_r1 = {one} - ({one} - {s}) / (2.0 * {p}_bv);");
                    ctx.Statements.Add($"{hlslT} {p}_r2 = {s} / (2.0 * ({one} - {p}_bv));");
                    ctx.Statements.Add($"{hlslT} {p}_c = step({half}, {p}_bv);");
                    blended = $"({p}_c * {p}_r2 + ({one} - {p}_c) * {p}_r1)";
                    break;
                }
                default: // 21 = Overwrite
                    blended = s; break;
            }
            return EmitVar(ctx, k, $"lerp({b}, {blended}, {Cast(opacity, k)})", "bldo");
        }

        private static EvalValue EvalSaturationNode(EvalContext ctx, ParsedNode node)
        {
            var inp = EvaluateInputSlot(ctx, node, 0, ValueKind.Float3);
            var sat = EvaluateInputSlot(ctx, node, 1, ValueKind.Float1);
            string c = Cast(inp, ValueKind.Float3);
            string p = ctx.NextTemp("sat");
            ctx.Statements.Add($"float3 {p}_c = {c};");
            ctx.Statements.Add($"float {p}_l = dot({p}_c, float3(0.2126729, 0.7151522, 0.0721750));");
            ctx.Statements.Add($"float3 {p}_out = lerp(float3({p}_l, {p}_l, {p}_l), {p}_c, {Cast(sat, ValueKind.Float1)});");
            return EvalValue.FromExpr($"{p}_out", ValueKind.Float3);
        }

        private static EvalValue EvalContrastNode(EvalContext ctx, ParsedNode node)
        {
            var inp = EvaluateInputSlot(ctx, node, 0, ValueKind.Float3);
            var con = EvaluateInputSlot(ctx, node, 1, ValueKind.Float1);
            return EmitVar(ctx, ValueKind.Float3,
                $"(({Cast(inp, ValueKind.Float3)} - 0.5) * {Cast(con, ValueKind.Float1)} + 0.5)",
                "con");
        }

        private static EvalValue EvalHueNode(EvalContext ctx, ParsedNode node)
        {
            var inp = EvaluateInputSlot(ctx, node, 0, ValueKind.Float3);
            var off = EvaluateInputSlot(ctx, node, 1, ValueKind.Float1);
            int range = node.Raw["m_Range"]?.AsInt(0) ?? 0; // 0=Degrees, 1=Normalized
            string delta = range == 0 ? $"({Cast(off, ValueKind.Float1)} / 360.0)" : Cast(off, ValueKind.Float1);
            string p = ctx.NextTemp("hue");
            ctx.Statements.Add($"float3 {p}_hsv = RgbToHsv({Cast(inp, ValueKind.Float3)});");
            ctx.Statements.Add($"{p}_hsv.x = frac({p}_hsv.x + {delta});");
            ctx.Statements.Add($"float3 {p}_out = HsvToRgb({p}_hsv);");
            return EvalValue.FromExpr($"{p}_out", ValueKind.Float3);
        }

        private static EvalValue EvalInvertColorsNode(EvalContext ctx, ParsedNode node)
        {
            var inp = EvaluateInputSlot(ctx, node, 0);
            var k = inp.Kind == ValueKind.Dynamic ? ValueKind.Float4 : inp.Kind;
            float r = (node.Raw["m_RedChannel"]?.AsBool(true) ?? true) ? 1f : 0f;
            float g = (node.Raw["m_GreenChannel"]?.AsBool(true) ?? true) ? 1f : 0f;
            float b = (node.Raw["m_BlueChannel"]?.AsBool(true) ?? true) ? 1f : 0f;
            float a = (node.Raw["m_AlphaChannel"]?.AsBool(false) ?? false) ? 1f : 0f;
            string m = k == ValueKind.Float1 ? Fmt(r)
                : (k == ValueKind.Float2 ? $"float2({Fmt(r)}, {Fmt(g)})"
                : (k == ValueKind.Float3 ? $"float3({Fmt(r)}, {Fmt(g)}, {Fmt(b)})"
                : $"float4({Fmt(r)}, {Fmt(g)}, {Fmt(b)}, {Fmt(a)})"));
            return EmitVar(ctx, k, $"abs({m} - {Cast(inp, k)})", "inv");
        }

        private static EvalValue EvalReplaceColorNode(EvalContext ctx, ParsedNode node)
        {
            var inp = EvaluateInputSlot(ctx, node, 0, ValueKind.Float3);
            var from = EvaluateInputSlot(ctx, node, 1, ValueKind.Float3);
            var to = EvaluateInputSlot(ctx, node, 2, ValueKind.Float3);
            var range = EvaluateInputSlot(ctx, node, 3, ValueKind.Float1);
            var fuzz = EvaluateInputSlot(ctx, node, 4, ValueKind.Float1);
            string p = ctx.NextTemp("rcol");
            ctx.Statements.Add($"float {p}_d = distance({Cast(from, ValueKind.Float3)}, {Cast(inp, ValueKind.Float3)});");
            ctx.Statements.Add($"float3 {p}_out = lerp({Cast(to, ValueKind.Float3)}, {Cast(inp, ValueKind.Float3)}, saturate(({p}_d - {Cast(range, ValueKind.Float1)}) / max({Cast(fuzz, ValueKind.Float1)}, 1e-5)));");
            return EvalValue.FromExpr($"{p}_out", ValueKind.Float3);
        }

        private static EvalValue EvalColorMaskNode(EvalContext ctx, ParsedNode node)
        {
            var inp = EvaluateInputSlot(ctx, node, 0, ValueKind.Float3);
            var mask = EvaluateInputSlot(ctx, node, 1, ValueKind.Float3);
            var range = EvaluateInputSlot(ctx, node, 2, ValueKind.Float1);
            var fuzz = EvaluateInputSlot(ctx, node, 3, ValueKind.Float1);
            return EmitVar(ctx, ValueKind.Float1,
                $"saturate(1.0 - (distance({Cast(mask, ValueKind.Float3)}, {Cast(inp, ValueKind.Float3)}) - {Cast(range, ValueKind.Float1)}) / max({Cast(fuzz, ValueKind.Float1)}, 1e-5))",
                "clm");
        }

        private static EvalValue EvalColorspaceConversion(EvalContext ctx, ParsedNode node)
        {
            var inp = EvaluateInputSlot(ctx, node, 0, ValueKind.Float3);
            int from = node.Raw["m_Conversion"]?["from"]?.AsInt(0) ?? 0; // 0=RGB, 1=Linear, 2=HSV
            int to = node.Raw["m_Conversion"]?["to"]?.AsInt(0) ?? 0;
            string v = Cast(inp, ValueKind.Float3);
            if (from == to) return inp;
            if (from == 0 && to == 1) return EmitVar(ctx, ValueKind.Float3, $"SRGBToLinear({v})", "csc");
            if (from == 1 && to == 0) return EmitVar(ctx, ValueKind.Float3, $"LinearToSRGB({v})", "csc");
            if (from == 0 && to == 2) return EmitVar(ctx, ValueKind.Float3, $"RgbToHsv({v})", "csc");
            if (from == 2 && to == 0) return EmitVar(ctx, ValueKind.Float3, $"HsvToRgb({v})", "csc");
            if (from == 1 && to == 2) return EmitVar(ctx, ValueKind.Float3, $"RgbToHsv(LinearToSRGB({v}))", "csc");
            if (from == 2 && to == 1) return EmitVar(ctx, ValueKind.Float3, $"SRGBToLinear(HsvToRgb({v}))", "csc");
            return inp;
        }

        private static EvalValue EvalChannelMixer(EvalContext ctx, ParsedNode node)
        {
            var inp = EvaluateInputSlot(ctx, node, 0, ValueKind.Float3);
            var cm = node.Raw["m_ChannelMixer"];
            var r = cm?["outRed"]?.AsVector4(new Vector4(1, 0, 0, 0)) ?? new Vector4(1, 0, 0, 0);
            var g = cm?["outGreen"]?.AsVector4(new Vector4(0, 1, 0, 0)) ?? new Vector4(0, 1, 0, 0);
            var b = cm?["outBlue"]?.AsVector4(new Vector4(0, 0, 1, 0)) ?? new Vector4(0, 0, 1, 0);
            string v = Cast(inp, ValueKind.Float3);
            return EmitVar(ctx, ValueKind.Float3,
                $"float3(dot({v}, float3({Fmt(r.x)},{Fmt(r.y)},{Fmt(r.z)})), dot({v}, float3({Fmt(g.x)},{Fmt(g.y)},{Fmt(g.z)})), dot({v}, float3({Fmt(b.x)},{Fmt(b.y)},{Fmt(b.z)})))",
                "chm");
        }

        private static EvalValue EvalNormalFromTexture(EvalContext ctx, ParsedNode node)
        {
            var (texName, sampName) = ResolveTextureAndSampler(ctx, node, 0, 2);
            if (string.IsNullOrEmpty(texName))
                return EvalValue.FromExpr("float3(0.0, 0.0, 1.0)", ValueKind.Float3);
            var uv = EvaluateInputSlot(ctx, node, 1, ValueKind.Float2);
            var off = EvaluateInputSlot(ctx, node, 3, ValueKind.Float1);
            var str = EvaluateInputSlot(ctx, node, 4, ValueKind.Float1);
            string p = ctx.NextTemp("nft");
            string sc = ctx.Stage == EvalStage.Vertex
                ? $"SAMPLE_TEXTURE2D_LOD({texName}, {sampName}, {{0}}, 0.0).r"
                : $"SAMPLE_TEXTURE2D({texName}, {sampName}, {{0}}).r";
            ctx.Statements.Add($"float2 {p}_uv = {Cast(uv, ValueKind.Float2)};");
            ctx.Statements.Add($"float {p}_o = pow({Cast(off, ValueKind.Float1)}, 3.0) * 0.1;");
            ctx.Statements.Add($"float {p}_h0 = {string.Format(sc, p + "_uv")};");
            ctx.Statements.Add($"float {p}_hx = {string.Format(sc, p + "_uv + float2(" + p + "_o, 0.0)")};");
            ctx.Statements.Add($"float {p}_hy = {string.Format(sc, p + "_uv + float2(0.0, " + p + "_o)")};");
            ctx.Statements.Add($"float3 {p}_out = SafeNormalize(float3(({p}_h0 - {p}_hx) * {Cast(str, ValueKind.Float1)}, ({p}_h0 - {p}_hy) * {Cast(str, ValueKind.Float1)}, 1.0));");
            return EvalValue.FromExpr($"{p}_out", ValueKind.Float3);
        }

        private static int ReadNodeSpace(ParsedNode node, int fallback)
        {
            if (node?.Raw == null) return fallback;
            if (node.Raw["m_OutputSpace"] != null) return node.Raw["m_OutputSpace"].AsInt(fallback);
            if (node.Raw["m_Space"] != null) return node.Raw["m_Space"].AsInt(fallback);
            return fallback;
        }

        private static string EvaluateScreenUvInput(EvalContext ctx, ParsedNode node, int fallbackSlotId)
        {
            if (node != null)
            {
                if (IsSlotConnected(ctx, node, fallbackSlotId))
                    return Cast(EvaluateInputSlot(ctx, node, fallbackSlotId, ValueKind.Float2), ValueKind.Float2);
                for (int i = 0; i < node.Slots.Count; i++)
                {
                    var s = node.Slots[i];
                    if (s.SlotType == 0 && IsSlotConnected(ctx, node, s.Id) &&
                        (string.Equals(s.ShaderOutputName, "UV", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(s.DisplayName, "UV", StringComparison.OrdinalIgnoreCase) ||
                         s.TypeName.Contains("ScreenPositionMaterialSlot")))
                    {
                        return Cast(EvaluateInputSlot(ctx, node, s.Id, ValueKind.Float2), ValueKind.Float2);
                    }
                }
            }
            return "sg_ScreenPosNorm.xy";
        }

        private static bool HasGradientData(JsonNode gradObj)
        {
            if (gradObj == null || gradObj.Kind != JsonKind.Object)
                return false;
            if (gradObj["gradient"] != null)
                gradObj = gradObj["gradient"];
            if (gradObj == null || gradObj.Kind != JsonKind.Object)
                return false;
            var arrColors = gradObj["m_ColorKeys"]?.ArrayValue;
            if (arrColors != null && arrColors.Count > 0)
                return true;
            return gradObj["key0"] != null || gradObj["m_NumColorKeys"] != null || gradObj["m_NumAlphaKeys"] != null;
        }

        private static EvalValue EmitGradientVariable(EvalContext ctx, int mode, int numColors, int numAlphas, Vector4[] colors, Vector2[] alphas)
        {
            string gVar = ctx.NextTemp("grad");
            var args = new StringBuilder();
            args.Append($"{mode}, {numColors}, {numAlphas}");
            for (int i = 0; i < 8; i++)
                args.Append($", float4({Fmt(colors[i].x)}, {Fmt(colors[i].y)}, {Fmt(colors[i].z)}, {Fmt(colors[i].w)})");
            for (int i = 0; i < 8; i++)
                args.Append($", float2({Fmt(alphas[i].x)}, {Fmt(alphas[i].y)})");
            ctx.Statements.Add($"Gradient {gVar} = NewGradient({args});");
            return EvalValue.FromExpr(gVar, ValueKind.Gradient);
        }

        private static EvalValue EmitGradientFromNodeRaw(EvalContext ctx, JsonNode raw)
        {
            JsonNode serColorKeys = raw?["m_SerializableColorKeys"];
            JsonNode serAlphaKeys = raw?["m_SerializableAlphaKeys"];
            if (serColorKeys != null && serColorKeys.Kind == JsonKind.Array && serColorKeys.ArrayValue != null && serColorKeys.ArrayValue.Count > 0)
            {
                var colors = new Vector4[8];
                var alphas = new Vector2[8];
                alphas[0] = new Vector2(1f, 0f);
                alphas[1] = new Vector2(1f, 1f);
                for (int i = 2; i < 8; i++) alphas[i] = alphas[1];

                int mode = raw["m_SerializableMode"]?.AsInt(0) ?? 0;
                int numColors = Math.Max(1, Math.Min(8, serColorKeys.ArrayValue.Count));
                for (int i = 0; i < numColors; i++)
                    colors[i] = serColorKeys.ArrayValue[i].AsVector4(new Vector4(1f, 1f, 1f, 1f));
                for (int i = numColors; i < 8; i++)
                    colors[i] = colors[numColors - 1];

                int numAlphas = 2;
                if (serAlphaKeys != null && serAlphaKeys.Kind == JsonKind.Array && serAlphaKeys.ArrayValue != null && serAlphaKeys.ArrayValue.Count > 0)
                {
                    numAlphas = Math.Max(1, Math.Min(8, serAlphaKeys.ArrayValue.Count));
                    for (int i = 0; i < numAlphas; i++)
                    {
                        var av = serAlphaKeys.ArrayValue[i].AsVector4(new Vector4(1f, 1f, 0f, 0f));
                        alphas[i] = new Vector2(av.x, av.y);
                    }
                    for (int i = numAlphas; i < 8; i++)
                        alphas[i] = alphas[numAlphas - 1];
                }
                return EmitGradientVariable(ctx, mode, numColors, numAlphas, colors, alphas);
            }

            JsonNode gradObj = raw?["m_Gradient"]?["gradient"] ?? raw?["m_Gradient"];
            return EmitGradientFromObject(ctx, gradObj);
        }

        private static EvalValue EmitGradientFromObject(EvalContext ctx, JsonNode gradObj)
        {
            if (gradObj != null && gradObj["gradient"] != null)
                gradObj = gradObj["gradient"];

            int mode = 0;
            int numColors = 2;
            int numAlphas = 2;
            var colors = new Vector4[8];
            var alphas = new Vector2[8];
            colors[0] = new Vector4(0f, 0f, 0f, 0f);
            colors[1] = new Vector4(1f, 1f, 1f, 1f);
            alphas[0] = new Vector2(1f, 0f);
            alphas[1] = new Vector2(1f, 1f);
            for (int i = 2; i < 8; i++)
            {
                colors[i] = colors[1];
                alphas[i] = alphas[1];
            }

            if (gradObj != null && gradObj.Kind == JsonKind.Object)
            {
                mode = gradObj["m_Mode"]?.AsInt(0) ?? 0;
                var arrColors = gradObj["m_ColorKeys"]?.ArrayValue;
                var arrAlphas = gradObj["m_AlphaKeys"]?.ArrayValue;
                if (arrColors != null && arrColors.Count > 0)
                {
                    numColors = Math.Max(1, Math.Min(8, arrColors.Count));
                    for (int i = 0; i < numColors; i++)
                    {
                        var cv = arrColors[i]["color"]?.AsVector4(new Vector4(1f, 1f, 1f, 1f)) ?? new Vector4(1f, 1f, 1f, 1f);
                        float ct = arrColors[i]["time"]?.AsFloat(i == 0 ? 0f : 1f) ?? (i == 0 ? 0f : 1f);
                        colors[i] = new Vector4(cv.x, cv.y, cv.z, ct);
                    }
                    for (int i = numColors; i < 8; i++) colors[i] = colors[numColors - 1];

                    if (arrAlphas != null && arrAlphas.Count > 0)
                    {
                        numAlphas = Math.Max(1, Math.Min(8, arrAlphas.Count));
                        for (int i = 0; i < numAlphas; i++)
                        {
                            float a = arrAlphas[i]["alpha"]?.AsFloat(1f) ?? 1f;
                            float at = arrAlphas[i]["time"]?.AsFloat(i == 0 ? 0f : 1f) ?? (i == 0 ? 0f : 1f);
                            alphas[i] = new Vector2(a, at);
                        }
                        for (int i = numAlphas; i < 8; i++) alphas[i] = alphas[numAlphas - 1];
                    }
                }
                else if (gradObj["key0"] != null || gradObj["m_NumColorKeys"] != null || gradObj["m_NumAlphaKeys"] != null)
                {
                    numColors = Math.Max(1, Math.Min(8, gradObj["m_NumColorKeys"]?.AsInt(2) ?? 2));
                    numAlphas = Math.Max(1, Math.Min(8, gradObj["m_NumAlphaKeys"]?.AsInt(2) ?? 2));
                    for (int i = 0; i < 8; i++)
                    {
                        var ck = gradObj[$"key{i}"];
                        float ct = (gradObj[$"ctime{i}"]?.AsFloat(i == 0 ? 0f : 65535f) ?? (i == 0 ? 0f : 65535f)) / 65535f;
                        float at = (gradObj[$"atime{i}"]?.AsFloat(i == 0 ? 0f : 65535f) ?? (i == 0 ? 0f : 65535f)) / 65535f;
                        if (ck != null && i < numColors)
                        {
                            var cv = ck.AsVector4(new Vector4(1f, 1f, 1f, 1f));
                            colors[i] = new Vector4(cv.x, cv.y, cv.z, ct);
                        }
                        else if (i >= numColors)
                        {
                            colors[i] = colors[numColors - 1];
                        }
                        if (ck != null && i < numAlphas)
                        {
                            var cv = ck.AsVector4(new Vector4(1f, 1f, 1f, 1f));
                            alphas[i] = new Vector2(cv.w, at);
                        }
                        else if (i >= numAlphas)
                        {
                            alphas[i] = alphas[numAlphas - 1];
                        }
                    }
                }
            }

            return EmitGradientVariable(ctx, mode, numColors, numAlphas, colors, alphas);
        }

        private static EvalValue EvalGradientNode(EvalContext ctx, ParsedNode node)
        {
            return EmitGradientFromNodeRaw(ctx, node.Raw);
        }

        private static EvalValue EvalSampleGradientNode(EvalContext ctx, ParsedNode node)
        {
            ctx.RequiredHelperBlocks.Add("gradient");

            // Locate Gradient and Time input slot IDs by name first (real Unity SampleGradient: 0=Gradient, 1=Time, 2=Out)
            int gradSlotId = 0;
            int timeSlotId = 1;
            for (int i = 0; i < node.Slots.Count; i++)
            {
                var s = node.Slots[i];
                if (s.SlotType != 0) continue;
                if (string.Equals(s.ShaderOutputName, "Gradient", StringComparison.OrdinalIgnoreCase) || s.Kind == ValueKind.Gradient)
                    gradSlotId = s.Id;
                else if (string.Equals(s.ShaderOutputName, "Time", StringComparison.OrdinalIgnoreCase) || s.Kind == ValueKind.Float1)
                    timeSlotId = s.Id;
            }

            var timeVal = EvaluateInputSlot(ctx, node, timeSlotId, ValueKind.Float1);
            string tExpr = Cast(timeVal, ValueKind.Float1);

            var gradVal = EvaluateInputSlot(ctx, node, gradSlotId, ValueKind.Gradient);
            if (gradVal.Kind != ValueKind.Gradient || string.IsNullOrEmpty(gradVal.Expr))
                gradVal = EmitGradientFromObject(ctx, null);

            return EmitVar(ctx, ValueKind.Float4, $"SG_SampleGradient({gradVal.Expr}, {tExpr})", "sgrad");
        }

        private static EvalValue EvalBranchOnInputConnection(EvalContext ctx, ParsedNode node)
        {
            // Slot 0 = Input (or PropertyConnectionState), Slot 1 = Connected, Slot 2 = Disconnected
            bool connected = IsSlotConnected(ctx, node, 0);
            if (connected && ctx.Graph.IncomingEdges.TryGetValue((node.ObjectId, 0), out var src) &&
                ctx.Graph.NodesById.TryGetValue(src.outNodeId, out var srcNode) &&
                srcNode.ShortTypeName == "PropertyNode" &&
                ctx.Depth > 0 && ctx.ConnectedOverrideKeys != null)
            {
                if (ctx.Graph.PropertiesById.TryGetValue(srcNode.PropertyRefId, out var prop))
                {
                    connected = ctx.ConnectedOverrideKeys.Contains(prop.ObjectId)
                                || ctx.ConnectedOverrideKeys.Contains(prop.ReferenceName)
                                || ctx.ConnectedOverrideKeys.Contains(prop.DisplayName);
                }
            }
            return EvaluateInputSlot(ctx, node, connected ? 1 : 2);
        }

        private static EvalValue EvalDeformPassthrough(EvalContext ctx, ParsedNode node, int outSlotId)
        {
            // LinearBlendSkinning / ComputeDeform: pass through matching input slot (Position/Normal/Tangent)
            if (node.SlotsById.TryGetValue(outSlotId, out var outSlot))
            {
                string sn = !string.IsNullOrEmpty(outSlot.ShaderOutputName) ? outSlot.ShaderOutputName : outSlot.DisplayName;
                if (!string.IsNullOrEmpty(sn))
                {
                    if (sn.IndexOf("Normal", StringComparison.OrdinalIgnoreCase) >= 0)
                        return IsSlotConnected(ctx, node, 1) ? EvaluateInputSlot(ctx, node, 1, ValueKind.Float3) : EvalValue.FromExpr("sg_NormalOS", ValueKind.Float3);
                    if (sn.IndexOf("Tangent", StringComparison.OrdinalIgnoreCase) >= 0)
                        return IsSlotConnected(ctx, node, 2) ? EvaluateInputSlot(ctx, node, 2, ValueKind.Float3) : EvalValue.FromExpr("sg_TangentOS", ValueKind.Float3);
                }
            }
            if (outSlotId == 4 || outSlotId == 1)
                return IsSlotConnected(ctx, node, 1) ? EvaluateInputSlot(ctx, node, 1, ValueKind.Float3) : EvalValue.FromExpr("sg_NormalOS", ValueKind.Float3);
            if (outSlotId == 5 || outSlotId == 2)
                return IsSlotConnected(ctx, node, 2) ? EvaluateInputSlot(ctx, node, 2, ValueKind.Float3) : EvalValue.FromExpr("sg_TangentOS", ValueKind.Float3);
            return IsSlotConnected(ctx, node, 0) ? EvaluateInputSlot(ctx, node, 0, ValueKind.Float3) : EvalValue.FromExpr("sg_PositionOS", ValueKind.Float3);
        }

        private static EvalValue EvalParallaxMappingNode(EvalContext ctx, ParsedNode node)
        {
            var (texName, sampName) = ResolveTextureAndSampler(ctx, node, 0, 1);
            var amp = EvaluateInputSlot(ctx, node, 2, ValueKind.Float1);
            var uv = IsSlotConnected(ctx, node, 3) ? Cast(EvaluateInputSlot(ctx, node, 3, ValueKind.Float2), ValueKind.Float2) : "sg_UV0.xy";
            if (string.IsNullOrEmpty(texName))
                return EvalValue.FromExpr(uv, ValueKind.Float2);
            string p = ctx.NextTemp("pm");
            ctx.Statements.Add($"float3 {p}_vts = TransformWorldToTangentDir(sg_ViewDirWS, sg_TangentToWorld, true);");
            string sc = ctx.Stage == EvalStage.Vertex
                ? $"SAMPLE_TEXTURE2D_LOD({texName}, {sampName}, {uv}, 0.0).r"
                : $"SAMPLE_TEXTURE2D({texName}, {sampName}, {uv}).r";
            ctx.Statements.Add($"float {p}_h = ({sc} - 0.5) * ({Cast(amp, ValueKind.Float1)} * 0.01);");
            ctx.Statements.Add($"float2 {p}_out = {uv} + ({p}_vts.xy / max({p}_vts.z + 0.42, 0.01)) * {p}_h;");
            return EvalValue.FromExpr($"{p}_out", ValueKind.Float2);
        }

        private static EvalValue EvalFallbackNode(EvalContext ctx, ParsedNode node, int outSlotId)
        {
            // Determine output slot kind if available
            ValueKind outKind = ValueKind.Float4;
            if (node.SlotsById.TryGetValue(outSlotId, out var outSlot) && outSlot.Kind != ValueKind.Dynamic)
                outKind = outSlot.Kind;

            // If node has a connected first input of compatible scalar/vector kind, pass it through safely
            // (never coerce an unrelated Bool flag into a numeric/vector output)
            for (int i = 0; i < node.Slots.Count; i++)
            {
                var s = node.Slots[i];
                if (s.SlotType == 0 && IsSlotConnected(ctx, node, s.Id))
                {
                    var inp = EvaluateInputSlot(ctx, node, s.Id);
                    if (inp.Kind == ValueKind.Bool && outKind != ValueKind.Bool)
                        continue;
                    if (inp.Kind <= ValueKind.Bool)
                    {
                        ValueKind target = outKind == ValueKind.Dynamic || outKind > ValueKind.Bool ? inp.Kind : outKind;
                        return EvalValue.FromExpr(Cast(inp, target), target);
                    }
                }
            }

            if (outKind > ValueKind.Matrix4)
                outKind = ValueKind.Float4;
            return EvalValue.FromExpr(ZeroLiteral(outKind), outKind);
        }

        private static int FindFirstInputSlotId(ParsedNode node, int fallback)
        {
            for (int i = 0; i < node.Slots.Count; i++)
                if (node.Slots[i].SlotType == 0)
                    return node.Slots[i].Id;
            return fallback;
        }

        public static void EmitRequestedHelpers(ShaderStringBuilder sb, HashSet<string> helpers)
        {
            if (helpers == null || helpers.Count == 0)
                return;

            bool needHash1D = helpers.Contains("simple_noise_det") || helpers.Contains("grad_noise_det");
            bool needHash2D = helpers.Contains("voronoi_det");

            if (needHash1D)
            {
                sb.AppendLine("float SG_Hash2D1D_Det(float2 p) { uint2 v = (uint2)(int2)round(p); v.y = v.y ^ 1103515245u; v.x = v.x + v.y; v.x = v.x * v.y; v.x = v.x ^ (v.x >> 5u); v.x = v.x * 0x27d4eb2du; return float(v.x >> 8u) * (1.0 / 16777215.0); }");
            }
            if (needHash2D)
            {
                sb.AppendLine("float2 SG_Hash2D2D_Det(float2 p) { uint2 v = (uint2)(int2)round(p); v.y = v.y ^ 1103515245u; v.x = v.x + v.y; v.x = v.x * v.y; v.x = v.x ^ (v.x >> 5u); v.x = v.x * 0x27d4eb2du; v.y = v.y ^ (v.x << 3u); return float2(v.x >> 8u, v.y >> 8u) * (1.0 / 16777215.0); }");
            }

            if (helpers.Contains("simple_noise_det"))
            {
                sb.AppendLine("float SG_ValueNoise_Det(float2 uv) { float2 i = floor(uv); float2 f = frac(uv); f = f * f * (3.0 - 2.0 * f); float r0 = lerp(SG_Hash2D1D_Det(i), SG_Hash2D1D_Det(i + float2(1.0, 0.0)), f.x); float r1 = lerp(SG_Hash2D1D_Det(i + float2(0.0, 1.0)), SG_Hash2D1D_Det(i + float2(1.0, 1.0)), f.x); return lerp(r0, r1, f.y); }");
                sb.AppendLine("float SG_SimpleNoise_Det(float2 uv, float scale) { float t = 0.0; t += SG_ValueNoise_Det(uv * scale) * 0.125; t += SG_ValueNoise_Det(uv * scale * 0.5) * 0.25; t += SG_ValueNoise_Det(uv * scale * 0.25) * 0.5; return t; }");
            }

            if (helpers.Contains("simple_noise_legacy"))
            {
                sb.AppendLine("float SG_NoiseRand_Legacy(float2 uv) { return frac(sin(dot(uv, float2(12.9898, 78.233))) * 43758.5453); }");
                sb.AppendLine("float SG_ValueNoise_Legacy(float2 uv) { float2 i = floor(uv); float2 f = frac(uv); f = f * f * (3.0 - 2.0 * f); float r0 = lerp(SG_NoiseRand_Legacy(i), SG_NoiseRand_Legacy(i + float2(1.0, 0.0)), f.x); float r1 = lerp(SG_NoiseRand_Legacy(i + float2(0.0, 1.0)), SG_NoiseRand_Legacy(i + float2(1.0, 1.0)), f.x); return lerp(r0, r1, f.y); }");
                sb.AppendLine("float SG_SimpleNoise_Legacy(float2 uv, float scale) { float t = 0.0; t += SG_ValueNoise_Legacy(uv * scale) * 0.125; t += SG_ValueNoise_Legacy(uv * scale * 0.5) * 0.25; t += SG_ValueNoise_Legacy(uv * scale * 0.25) * 0.5; return t; }");
            }

            if (helpers.Contains("grad_noise_det"))
            {
                sb.AppendLine("float2 SG_GradDir_Det(float2 p) { float x = SG_Hash2D1D_Det(p); return normalize(float2(x - floor(x + 0.5), abs(x) - 0.5)); }");
                sb.AppendLine("float SG_GradientNoise_Det(float2 uv, float scale) { float2 p = uv * scale; float2 ip = floor(p); float2 fp = frac(p); float d00 = dot(SG_GradDir_Det(ip), fp); float d01 = dot(SG_GradDir_Det(ip + float2(0.0, 1.0)), fp - float2(0.0, 1.0)); float d10 = dot(SG_GradDir_Det(ip + float2(1.0, 0.0)), fp - float2(1.0, 0.0)); float d11 = dot(SG_GradDir_Det(ip + float2(1.0, 1.0)), fp - float2(1.0, 1.0)); fp = fp * fp * fp * (fp * (fp * 6.0 - 15.0) + 10.0); return lerp(lerp(d00, d01, fp.y), lerp(d10, d11, fp.y), fp.x) + 0.5; }");
            }

            if (helpers.Contains("grad_noise_legacy"))
            {
                sb.AppendLine("float2 SG_GradDir_Legacy(float2 p) { p = fmod(p, 289.0); float x = fmod((34.0 * p.x + 1.0) * p.x, 289.0) + p.y; x = fmod((34.0 * x + 1.0) * x, 289.0); x = frac(x / 41.0) * 2.0 - 1.0; return normalize(float2(x - floor(x + 0.5), abs(x) - 0.5)); }");
                sb.AppendLine("float SG_GradientNoise_Legacy(float2 uv, float scale) { float2 p = uv * scale; float2 ip = floor(p); float2 fp = frac(p); float d00 = dot(SG_GradDir_Legacy(ip), fp); float d01 = dot(SG_GradDir_Legacy(ip + float2(0.0, 1.0)), fp - float2(0.0, 1.0)); float d10 = dot(SG_GradDir_Legacy(ip + float2(1.0, 0.0)), fp - float2(1.0, 0.0)); float d11 = dot(SG_GradDir_Legacy(ip + float2(1.0, 1.0)), fp - float2(1.0, 1.0)); fp = fp * fp * fp * (fp * (fp * 6.0 - 15.0) + 10.0); return lerp(lerp(d00, d01, fp.y), lerp(d10, d11, fp.y), fp.x) + 0.5; }");
            }

            if (helpers.Contains("gradient"))
            {
                sb.AppendLine("float4 SG_SampleGradient(Gradient g, float t)");
                sb.AppendLine("{");
                sb.AppendLine("    float3 col = g.colors[0].rgb;");
                sb.AppendLine("    for (int c = 1; c < 8; c++)");
                sb.AppendLine("    {");
                sb.AppendLine("        float pos = saturate((t - g.colors[c - 1].w) / max(g.colors[c].w - g.colors[c - 1].w, 1e-5)) * step((float)c, (float)(g.colorsLength - 1));");
                sb.AppendLine("        col = lerp(col, g.colors[c].rgb, (g.type == 1) ? step(0.01, pos) : pos);");
                sb.AppendLine("    }");
                sb.AppendLine("#ifndef UNITY_COLORSPACE_GAMMA");
                sb.AppendLine("    col = SRGBToLinear(col);");
                sb.AppendLine("#endif");
                sb.AppendLine("    float alp = g.alphas[0].x;");
                sb.AppendLine("    for (int a = 1; a < 8; a++)");
                sb.AppendLine("    {");
                sb.AppendLine("        float pos = saturate((t - g.alphas[a - 1].y) / max(g.alphas[a].y - g.alphas[a - 1].y, 1e-5)) * step((float)a, (float)(g.alphasLength - 1));");
                sb.AppendLine("        alp = lerp(alp, g.alphas[a].x, (g.type == 1) ? step(0.01, pos) : pos);");
                sb.AppendLine("    }");
                sb.AppendLine("    return float4(col, alp);");
                sb.AppendLine("}");
            }

            if (helpers.Contains("voronoi_det"))
            {
                sb.AppendLine("float2 SG_VoronoiRand_Det(float2 uv, float offset) { float2 h = SG_Hash2D2D_Det(uv); return float2(sin(h.y * offset) * 0.5 + 0.5, cos(h.x * offset) * 0.5 + 0.5); }");
                sb.AppendLine("float2 SG_Voronoi_Det(float2 uv, float angleOffset, float cellDensity) { float2 g = floor(uv * cellDensity); float2 f = frac(uv * cellDensity); float md = 8.0; float cell = 0.0; for (int y = -1; y <= 1; y++) { for (int x = -1; x <= 1; x++) { float2 lattice = float2((float)x, (float)y); float2 offset = SG_VoronoiRand_Det(lattice + g, angleOffset); float d = distance(lattice + offset, f); if (d < md) { md = d; cell = offset.x; } } } return float2(md, cell); }");
            }

            if (helpers.Contains("voronoi_legacy"))
            {
                sb.AppendLine("float2 SG_VoronoiRand_Legacy(float2 uv, float offset) { float2x2 m = float2x2(15.27, 47.63, 99.41, 89.98); uv = frac(sin(mul(uv, m))); return float2(sin(uv.y * offset) * 0.5 + 0.5, cos(uv.x * offset) * 0.5 + 0.5); }");
                sb.AppendLine("float2 SG_Voronoi_Legacy(float2 uv, float angleOffset, float cellDensity) { float2 g = floor(uv * cellDensity); float2 f = frac(uv * cellDensity); float md = 8.0; float cell = 0.0; for (int y = -1; y <= 1; y++) { for (int x = -1; x <= 1; x++) { float2 lattice = float2((float)x, (float)y); float2 offset = SG_VoronoiRand_Legacy(lattice + g, angleOffset); float d = distance(lattice + offset, f); if (d < md) { md = d; cell = offset.x; } } } return float2(md, cell); }");
            }

            if (helpers.Contains("dither"))
            {
                sb.AppendLine("float SG_BayerDither(float2 pos) { uint2 p = uint2(fmod(abs(pos), 4.0)); uint x = p.x & 3u; uint y = p.y & 3u; uint m = (((x ^ y) & 1u) << 3u) | ((y & 1u) << 2u) | ((((x ^ y) & 2u) >> 1u) << 1u) | ((y & 2u) >> 1u); return (float(m) + 1.0) / 17.0; }");
            }
        }
    }
}
