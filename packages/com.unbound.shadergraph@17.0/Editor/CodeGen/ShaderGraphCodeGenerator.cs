using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace UnityEditor.ShaderGraph.CodeGen
{
    internal static class ShaderGraphCodeGenerator
    {
        internal static readonly HashSet<string> s_UrpBuiltinTextures = new HashSet<string>(StringComparer.Ordinal)
        {
            "_CameraOpaqueTexture",
            "_CameraDepthTexture",
            "_CameraNormalsTexture",
            "_ScreenSpaceOcclusionTexture",
            "_MainLightShadowmapTexture",
            "unity_Lightmap",
            "unity_LightmapInd",
            "unity_ShadowMask",
            "unity_SpecCube0",
            "_ShapeLightTexture0",
            "_ShapeLightTexture1",
            "_ShapeLightTexture2",
            "_ShapeLightTexture3",
        };

        internal static readonly HashSet<string> s_UrpBuiltinUniforms = new HashSet<string>(StringComparer.Ordinal)
        {
            "_Time", "_SinTime", "_CosTime", "_TimeParameters", "_LastTimeParameters", "unity_DeltaTime",
            "_WorldSpaceCameraPos", "_ProjectionParams", "_ScreenParams", "_ZBufferParams",
            "unity_OrthoParams", "_ScaledScreenParams", "unity_FogParams", "unity_FogColor",
            "unity_ObjectToWorld", "unity_WorldToObject", "unity_MatrixPreviousM", "unity_MatrixPreviousMI",
            "unity_MatrixV", "unity_MatrixInvV",
            "unity_MatrixVP", "glstate_matrix_projection", "unity_MatrixInvP", "unity_MatrixInvVP",
            "_NonJitteredViewProjMatrix", "_PrevViewProjMatrix", "unity_MotionVectorsParams",
            "unity_AmbientSky", "unity_AmbientEquator", "unity_AmbientGround",
            "_MainLightPosition", "_MainLightColor", "_HDREmulationScale",
            "_CameraSortingLayerTexture_TexelSize",
            "unity_WorldTransformParams", "unity_LODFade", "unity_RenderingLayer",
        };

        private sealed class CustomInterpInfo
        {
            public string Name;
            public string FieldName;
            public ValueKind Kind;
            public string Expr;
        }

        private sealed class EvaluatedVertex
        {
            public EvalContext Ctx;
            public string PosExpr = "sg_PositionOS";
            public string NormExpr = "sg_NormalOS";
            public string TangExpr = "sg_TangentOS";
            public string MotionVectorExpr = "float3(0.0, 0.0, 0.0)";
            public bool HasCustomVertex;
            public bool HasMotionVector;
            public readonly List<CustomInterpInfo> CustomInterpolators = new List<CustomInterpInfo>();
        }

        private sealed class EvaluatedSurface
        {
            public EvalContext Ctx;
            public string BaseColorExpr = "float3(0.5, 0.5, 0.5)";
            public string NormalExpr = "float3(0.0, 0.0, 1.0)";
            public int NormalSpace; // 0 = Tangent, 1 = Object, 2 = World
            public bool HasNormalBlock;
            public string MetallicExpr = "0.0";
            public string SpecularExpr = "float3(0.5, 0.5, 0.5)";
            public string SmoothnessExpr = "0.5";
            public string OcclusionExpr = "1.0";
            public string EmissionExpr = "float3(0.0, 0.0, 0.0)";
            public string AlphaExpr = "1.0";
            public string AlphaClipThresholdExpr = "0.5";
            public string SpriteMaskExpr = "float4(1.0, 1.0, 1.0, 1.0)";
            public string CoatMaskExpr = "0.0";
            public string CoatSmoothnessExpr = "0.0";
        }

        public static string Generate(string graphName, ParsedGraph graph, Action<string> onSourceDependency = null)
        {
            return Generate(graphName, graph, onSourceDependency, out _);
        }

        public static string Generate(
            string graphName,
            ParsedGraph graph,
            Action<string> onSourceDependency,
            out List<(string propName, string guid, bool nonModifiable)> textureDefaults)
        {
            textureDefaults = new List<(string propName, string guid, bool nonModifiable)>();
            if (graph == null || !graph.IsValid)
                return null;

            string shaderName = string.IsNullOrEmpty(graph.MenuPath) ? graphName : $"{graph.MenuPath}/{graphName}";

            var targets = new List<ParsedTarget>();
            if (graph.Targets.Count > 0)
            {
                for (int i = 0; i < graph.Targets.Count; i++)
                {
                    if (graph.Targets[i].PipelineKind != TargetPipelineKind.VFX)
                        targets.Add(graph.Targets[i]);
                }
            }
            if (targets.Count == 0)
            {
                // Fallback default target
                targets.Add(new ParsedTarget
                {
                    PipelineKind = TargetPipelineKind.Generic,
                    SubTargetKind = InferFallbackSubTarget(graph),
                });
            }

            // Order pipeline-specific SubShaders (Universal, HDRP) before any untagged BuiltIn/Generic
            // fallback so an untagged SubShader can never shadow a RenderPipeline-tagged SubShader.
            targets.Sort((a, b) =>
            {
                int pa = a.PipelineKind == TargetPipelineKind.Universal ? 0 : (a.PipelineKind == TargetPipelineKind.HDRP ? 1 : 2);
                int pb = b.PipelineKind == TargetPipelineKind.Universal ? 0 : (b.PipelineKind == TargetPipelineKind.HDRP ? 1 : 2);
                return pa.CompareTo(pb);
            });

            bool anyUniversal = false;
            bool anyNonUniversal = false;
            for (int i = 0; i < targets.Count; i++)
            {
                if (targets[i].PipelineKind == TargetPipelineKind.Universal)
                    anyUniversal = true;
                else if (targets[i].PipelineKind != TargetPipelineKind.HDRP)
                    anyNonUniversal = true;
            }

            // Generate SubShaders first so all inline slot/asset textures (including inside nested SubGraphs)
            // are discovered before emitting the Properties block.
            var discoveredInlineTextures = new Dictionary<string, (string guid, ValueKind kind)>(StringComparer.Ordinal);
            string subShadersText;
            using (var bodySb = new ShaderStringBuilder())
            {
                for (int i = 0; i < targets.Count; i++)
                {
                    var t = targets[i];
                    if (t.PipelineKind == TargetPipelineKind.Universal)
                        EmitUniversalSubShader(bodySb, graph, t, onSourceDependency, discoveredInlineTextures);
                    else
                        EmitBuiltInOrGenericSubShader(bodySb, graph, t, onSourceDependency, discoveredInlineTextures);
                }
                subShadersText = bodySb.ToString();
            }

            // Record blackboard default texture GUIDs and inline non-modifiable texture GUIDs
            var seenDefProps = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < graph.Properties.Count; i++)
            {
                var p = graph.Properties[i];
                if (!string.IsNullOrEmpty(p.ReferenceName) && !string.IsNullOrEmpty(p.DefaultTexGuid) &&
                    (p.Kind == ValueKind.Texture2D || p.Kind == ValueKind.Cubemap || p.Kind == ValueKind.Texture3D || p.Kind == ValueKind.Texture2DArray) &&
                    seenDefProps.Add(p.ReferenceName))
                {
                    textureDefaults.Add((p.ReferenceName, p.DefaultTexGuid, false));
                }
            }
            foreach (var kv in discoveredInlineTextures)
            {
                if (!string.IsNullOrEmpty(kv.Value.guid) && seenDefProps.Add(kv.Key))
                    textureDefaults.Add((kv.Key, kv.Value.guid, true));
            }

            using var sb = new ShaderStringBuilder();
            sb.AppendLine($"Shader \"{shaderName}\"");
            using (sb.BlockScope())
            {
                EmitPropertiesBlock(sb, graph, targets, discoveredInlineTextures);
                sb.AppendLines(subShadersText);

                if (anyUniversal && !anyNonUniversal)
                    sb.AppendLine("FallBack \"Hidden/Universal Render Pipeline/FallbackError\"");
                else
                    sb.AppendLine("FallBack \"Hidden/Shader Graph/FallbackError\"");
            }

            return sb.ToString();
        }

        private static SubTargetKind InferFallbackSubTarget(ParsedGraph graph)
        {
            for (int i = 0; i < graph.FragmentBlocks.Count; i++)
            {
                string d = graph.FragmentBlocks[i].SerializedDescriptor ?? string.Empty;
                if (d.Contains("SpriteMask")) return SubTargetKind.SpriteLit;
                if (d.Contains("Metallic") || d.Contains("Smoothness") || d.Contains("Normal")) return SubTargetKind.Lit;
            }
            return SubTargetKind.Unlit;
        }

        private static void EmitPropertiesBlock(
            ShaderStringBuilder sb,
            ParsedGraph graph,
            List<ParsedTarget> targets,
            Dictionary<string, (string guid, ValueKind kind)> inlineTextures)
        {
            sb.AppendLine("Properties");
            using (sb.BlockScope())
            {
                var seen = new HashSet<string>(StringComparer.Ordinal);
                for (int i = 0; i < graph.Properties.Count; i++)
                {
                    var p = graph.Properties[i];
                    if (!p.GeneratePropertyBlock || string.IsNullOrEmpty(p.ReferenceName))
                        continue;
                    if (s_UrpBuiltinTextures.Contains(p.ReferenceName) || s_UrpBuiltinUniforms.Contains(p.ReferenceName))
                        continue;
                    if (!seen.Add(p.ReferenceName))
                        continue;

                    EmitShaderLabProperty(sb, p);
                }

                // Emit hidden non-modifiable properties for inline slot / Texture2DAssetNode textures
                if (inlineTextures != null)
                {
                    foreach (var kv in inlineTextures)
                    {
                        if (!seen.Add(kv.Key)) continue;
                        string typeStr = kv.Value.kind == ValueKind.Cubemap ? "Cube"
                            : (kv.Value.kind == ValueKind.Texture3D ? "3D"
                            : (kv.Value.kind == ValueKind.Texture2DArray ? "2DArray" : "2D"));
                        string defVal = typeStr == "2D" ? "white" : "";
                        sb.AppendLine($"[HideInInspector] [NoScaleOffset] {kv.Key} (\"Texture\", {typeStr}) = \"{defVal}\" {{}}");
                    }
                }

                // Emit keyword properties for Boolean/Enum keywords exposed in inspector
                for (int i = 0; i < graph.Keywords.Count; i++)
                {
                    var kw = graph.Keywords[i];
                    if (!kw.GeneratePropertyBlock || kw.KeywordDefinition == 2 || string.IsNullOrEmpty(kw.ReferenceName))
                        continue;
                    if (!seen.Add(kw.ReferenceName))
                        continue;
                    string label = (kw.DisplayName ?? kw.ReferenceName).Replace("\"", string.Empty);
                    if (kw.KeywordType == 0)
                        sb.AppendLine($"[Toggle({kw.ReferenceName})] {kw.ReferenceName} (\"{label}\", Float) = {kw.DefaultValue}");
                }

                // Emit hidden 2D Sprite renderer properties (_RendererColor) and standard URP material-override properties
                bool emittedSpriteProps = false;
                bool emittedOverrideProps = false;
                for (int i = 0; i < targets.Count; i++)
                {
                    var t = targets[i];
                    bool is2D = t.SubTargetKind == SubTargetKind.SpriteLit ||
                                t.SubTargetKind == SubTargetKind.SpriteCustomLit ||
                                t.SubTargetKind == SubTargetKind.SpriteUnlit;
                    if (is2D && !emittedSpriteProps)
                    {
                        if (seen.Add("_RendererColor"))
                            sb.AppendLine("[HideInInspector] _RendererColor (\"RendererColor\", Color) = (1, 1, 1, 1)");
                        emittedSpriteProps = true;
                    }
                    if (!emittedOverrideProps && t.PipelineKind == TargetPipelineKind.Universal && t.AllowMaterialOverride && !is2D && t.SubTargetKind != SubTargetKind.Fullscreen)
                    {
                        GetOverrideBlendValues(t, out int srcBlend, out int dstBlend);
                        int zWriteVal = (t.ZWriteControl == 1 || (t.ZWriteControl == 0 && t.SurfaceType != 1)) ? 1 : 0;
                        int cullVal = t.RenderFace == 0 ? 0 : (t.RenderFace == 1 ? 1 : 2);
                        if (seen.Add("_Surface")) sb.AppendLine($"[HideInInspector] _Surface (\"Surface\", Float) = {t.SurfaceType}");
                        if (seen.Add("_Blend")) sb.AppendLine($"[HideInInspector] _Blend (\"Blend\", Float) = {t.BlendMode}");
                        if (seen.Add("_AlphaClip")) sb.AppendLine($"[HideInInspector] _AlphaClip (\"AlphaClip\", Float) = {(t.AlphaClip ? 1 : 0)}");
                        if (seen.Add("_SrcBlend")) sb.AppendLine($"[HideInInspector] _SrcBlend (\"SrcBlend\", Float) = {srcBlend}");
                        if (seen.Add("_DstBlend")) sb.AppendLine($"[HideInInspector] _DstBlend (\"DstBlend\", Float) = {dstBlend}");
                        if (seen.Add("_ZWrite")) sb.AppendLine($"[HideInInspector] _ZWrite (\"ZWrite\", Float) = {zWriteVal}");
                        if (seen.Add("_Cull")) sb.AppendLine($"[HideInInspector] _Cull (\"Cull\", Float) = {cullVal}");
                        emittedOverrideProps = true;
                    }
                }
            }
        }

        private static void GetOverrideBlendValues(ParsedTarget t, out int srcBlend, out int dstBlend)
        {
            if (t.SurfaceType != 1)
            {
                srcBlend = 1; // One
                dstBlend = 0; // Zero
                return;
            }
            switch (t.BlendMode)
            {
                case 1: srcBlend = 1; dstBlend = 10; break; // One, OneMinusSrcAlpha
                case 2: srcBlend = 5; dstBlend = 1; break;  // SrcAlpha, One
                case 3: srcBlend = 2; dstBlend = 0; break;  // DstColor, Zero
                default: srcBlend = 5; dstBlend = 10; break; // SrcAlpha, OneMinusSrcAlpha
            }
        }

        internal static void EmitShaderLabProperty(ShaderStringBuilder sb, ParsedProperty p)
        {
            var attrSb = new StringBuilder();
            if (p.Hidden) attrSb.Append("[HideInInspector] ");
            if (p.IsHdrColor) attrSb.Append("[HDR] ");
            string attr = attrSb.ToString();
            string label = (p.DisplayName ?? p.ReferenceName).Replace("\"", string.Empty);

            switch (p.Kind)
            {
                case ValueKind.Float4:
                    if (p.TypeName.Contains("ColorShaderProperty"))
                    {
                        sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                            "{0}{1} (\"{2}\", Color) = ({3:R}, {4:R}, {5:R}, {6:R})",
                            attr, p.ReferenceName, label, p.ColorValue.r, p.ColorValue.g, p.ColorValue.b, p.ColorValue.a));
                    }
                    else
                    {
                        sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                            "{0}{1} (\"{2}\", Vector) = ({3:R}, {4:R}, {5:R}, {6:R})",
                            attr, p.ReferenceName, label, p.VectorValue.x, p.VectorValue.y, p.VectorValue.z, p.VectorValue.w));
                    }
                    break;
                case ValueKind.Float2:
                case ValueKind.Float3:
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                        "{0}{1} (\"{2}\", Vector) = ({3:R}, {4:R}, {5:R}, {6:R})",
                        attr, p.ReferenceName, label, p.VectorValue.x, p.VectorValue.y, p.VectorValue.z, p.VectorValue.w));
                    break;
                case ValueKind.Float1:
                    if (p.FloatType == 1)
                    {
                        sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                            "{0}{1} (\"{2}\", Range({3:R}, {4:R})) = {5:R}",
                            attr, p.ReferenceName, label, p.RangeValues.x, p.RangeValues.y, p.FloatValue));
                    }
                    else
                    {
                        sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                            "{0}{1} (\"{2}\", Float) = {3:R}",
                            attr, p.ReferenceName, label, p.FloatValue));
                    }
                    break;
                case ValueKind.Bool:
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                        "{0}[ToggleUI] {1} (\"{2}\", Float) = {3:R}",
                        attr, p.ReferenceName, label, p.BoolValue ? 1f : 0f));
                    break;
                case ValueKind.Texture2DArray:
                    sb.AppendLine($"{attr}{p.ReferenceName} (\"{label}\", 2DArray) = \"\" {{}}");
                    break;
                case ValueKind.Texture3D:
                    sb.AppendLine($"{attr}{p.ReferenceName} (\"{label}\", 3D) = \"\" {{}}");
                    break;
                case ValueKind.Cubemap:
                    sb.AppendLine($"{attr}{p.ReferenceName} (\"{label}\", Cube) = \"\" {{}}");
                    break;
                case ValueKind.Texture2D:
                {
                    string def = p.DefaultTexType == 1 ? "black"
                        : (p.DefaultTexType == 2 ? "gray"
                        : (p.DefaultTexType == 3 ? "bump"
                        : (p.DefaultTexType == 5 ? "red" : "white")));
                    sb.AppendLine($"{attr}{p.ReferenceName} (\"{label}\", 2D) = \"{def}\" {{}}");
                    break;
                }
            }
        }

        private static string GetRenderQueue(ParsedTarget t)
        {
            string baseQ = t.SurfaceType == 1 ? "Transparent" : (t.AlphaClip ? "AlphaTest" : "Geometry");
            int offset = t.QueueOffset != 0 ? t.QueueOffset : t.SortPriority;
            if (offset > 0) return $"{baseQ}+{offset}";
            if (offset < 0) return $"{baseQ}{offset}";
            return baseQ;
        }

        private static string GetRenderType(ParsedTarget t)
        {
            return t.SurfaceType == 1 ? "Transparent" : (t.AlphaClip ? "TransparentCutout" : "Opaque");
        }

        private static string GetBlendCommand(ParsedTarget t, bool is2D)
        {
            if (t.SurfaceType != 1)
                return "Blend One Zero";
            switch (t.BlendMode)
            {
                case 1: return is2D ? "Blend One OneMinusSrcAlpha, One OneMinusSrcAlpha" : "Blend One OneMinusSrcAlpha";
                case 2: return is2D ? "Blend SrcAlpha One, One One" : "Blend SrcAlpha One";
                case 3: return "Blend DstColor Zero";
                default: return is2D ? "Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha" : "Blend SrcAlpha OneMinusSrcAlpha";
            }
        }

        private static string GetZWriteCommand(ParsedTarget t)
        {
            if (t.ZWriteControl == 1) return "ZWrite On";
            if (t.ZWriteControl == 2) return "ZWrite Off";
            return t.SurfaceType == 1 ? "ZWrite Off" : "ZWrite On";
        }

        private static string GetCullCommand(ParsedTarget t)
        {
            // RenderFace: 0 = Both -> Cull Off, 1 = Back -> Cull Front, 2 = Front -> Cull Back
            if (t.RenderFace == 0) return "Cull Off";
            if (t.RenderFace == 1) return "Cull Front";
            return "Cull Back";
        }

        private static EvaluatedVertex EvaluateVertexGraph(
            ParsedGraph graph,
            Action<string> onDep,
            string varPrefix = "sgv",
            string timeParametersVar = "_TimeParameters")
        {
            var result = new EvaluatedVertex();
            var ctx = new EvalContext(graph, EvalStage.Vertex, varPrefix, null, onDep, 0, null, null, timeParametersVar);
            result.Ctx = ctx;

            ParsedNode posBlock = FindBlock(graph.VertexBlocks, "VertexDescription.Position");
            ParsedNode normBlock = FindBlock(graph.VertexBlocks, "VertexDescription.Normal");
            ParsedNode tangBlock = FindBlock(graph.VertexBlocks, "VertexDescription.Tangent");
            ParsedNode mvBlock = FindBlock(graph.VertexBlocks, "VertexDescription.MotionVector");

            if (posBlock != null && posBlock.Slots.Count > 0 && ShaderGraphEvaluator.IsSlotConnected(ctx, posBlock, posBlock.Slots[0].Id))
            {
                var v = ShaderGraphEvaluator.EvaluateBlockInput(ctx, posBlock, ValueKind.Float3, EvalValue.FromExpr("sg_PositionOS", ValueKind.Float3));
                result.PosExpr = v.Expr;
                result.HasCustomVertex = true;
            }
            if (normBlock != null && normBlock.Slots.Count > 0 && ShaderGraphEvaluator.IsSlotConnected(ctx, normBlock, normBlock.Slots[0].Id))
            {
                var v = ShaderGraphEvaluator.EvaluateBlockInput(ctx, normBlock, ValueKind.Float3, EvalValue.FromExpr("sg_NormalOS", ValueKind.Float3));
                result.NormExpr = v.Expr;
                result.HasCustomVertex = true;
            }
            if (tangBlock != null && tangBlock.Slots.Count > 0 && ShaderGraphEvaluator.IsSlotConnected(ctx, tangBlock, tangBlock.Slots[0].Id))
            {
                var v = ShaderGraphEvaluator.EvaluateBlockInput(ctx, tangBlock, ValueKind.Float3, EvalValue.FromExpr("sg_TangentOS", ValueKind.Float3));
                result.TangExpr = v.Expr;
                result.HasCustomVertex = true;
            }
            if (mvBlock != null && mvBlock.Slots.Count > 0 && ShaderGraphEvaluator.IsSlotConnected(ctx, mvBlock, mvBlock.Slots[0].Id))
            {
                var v = ShaderGraphEvaluator.EvaluateBlockInput(ctx, mvBlock, ValueKind.Float3, EvalValue.FromExpr("float3(0.0, 0.0, 0.0)", ValueKind.Float3));
                result.MotionVectorExpr = v.Expr;
                result.HasMotionVector = true;
                result.HasCustomVertex = true;
            }

            // Fallback: evaluate connected vertex slots on legacy pre-2020.2 MasterNode when no VertexContext blocks exist
            if (graph.VertexBlocks.Count == 0)
            {
                var legacyMaster = ParsedGraph.FindLegacyMasterNode(graph);
                if (legacyMaster != null)
                {
                    string vPos = EvalLegacyMasterSlot(ctx, legacyMaster, "Vertex Position", ValueKind.Float3, null);
                    if (vPos != null)
                    {
                        result.PosExpr = vPos;
                        result.HasCustomVertex = true;
                    }
                    string vNorm = EvalLegacyMasterSlot(ctx, legacyMaster, "Vertex Normal", ValueKind.Float3, null);
                    if (vNorm != null)
                    {
                        result.NormExpr = vNorm;
                        result.HasCustomVertex = true;
                    }
                    string vTang = EvalLegacyMasterSlot(ctx, legacyMaster, "Vertex Tangent", ValueKind.Float3, null);
                    if (vTang != null)
                    {
                        result.TangExpr = vTang;
                        result.HasCustomVertex = true;
                    }
                }
            }

            // Collect any custom interpolator vertex blocks (e.g. VertexDescription.NormalWS#3, TangentWS#3, BitangentsWS#3)
            for (int i = 0; i < graph.VertexBlocks.Count; i++)
            {
                var blk = graph.VertexBlocks[i];
                string desc = blk.SerializedDescriptor ?? string.Empty;
                if (!desc.StartsWith("VertexDescription.", StringComparison.Ordinal))
                    continue;
                string suffix = desc.Substring("VertexDescription.".Length);
                if (suffix == "Position" || suffix == "Normal" || suffix == "Tangent" || suffix == "MotionVector")
                    continue;

                string ciName = suffix;
                int dim = 4;
                int hashIdx = suffix.IndexOf('#');
                if (hashIdx > 0)
                {
                    ciName = suffix.Substring(0, hashIdx);
                    if (int.TryParse(suffix.Substring(hashIdx + 1), out int parsedDim) && parsedDim >= 1 && parsedDim <= 4)
                        dim = parsedDim;
                }
                else if (blk.Slots.Count > 0)
                {
                    dim = ShaderGraphEvaluator.ComponentCount(blk.Slots[0].Kind);
                }
                ValueKind ciKind = ShaderGraphEvaluator.KindFromCount(dim);
                string fieldName = "sg_ci_" + ParsedGraph.SanitizeIdentifier(ciName);
                var ciVal = ShaderGraphEvaluator.EvaluateBlockInput(ctx, blk, ciKind, EvalValue.FromExpr(ShaderGraphEvaluator.ZeroLiteral(ciKind), ciKind));
                result.CustomInterpolators.Add(new CustomInterpInfo
                {
                    Name = ciName,
                    FieldName = fieldName,
                    Kind = ciKind,
                    Expr = ciVal.Expr,
                });
                result.HasCustomVertex = true;
            }

            return result;
        }

        private static Dictionary<string, (string fieldName, ValueKind kind)> BuildCustomInterpMap(EvaluatedVertex vEval)
        {
            if (vEval == null || vEval.CustomInterpolators.Count == 0)
                return null;
            var map = new Dictionary<string, (string, ValueKind)>(StringComparer.Ordinal);
            for (int i = 0; i < vEval.CustomInterpolators.Count; i++)
            {
                var ci = vEval.CustomInterpolators[i];
                if (!map.ContainsKey(ci.Name))
                    map[ci.Name] = (ci.FieldName, ci.Kind);
            }
            return map;
        }

        private static EvaluatedSurface EvaluateSurfaceGraph(
            ParsedGraph graph,
            ParsedTarget target,
            bool alphaOnly,
            Action<string> onDep,
            EvaluatedVertex vEval = null)
        {
            var res = new EvaluatedSurface();
            var ctx = new EvalContext(graph, EvalStage.Fragment, "sgf", null, onDep, 0, null, BuildCustomInterpMap(vEval));
            res.Ctx = ctx;

            bool isSprite = target.SubTargetKind == SubTargetKind.SpriteLit ||
                            target.SubTargetKind == SubTargetKind.SpriteCustomLit ||
                            target.SubTargetKind == SubTargetKind.SpriteUnlit;

            var alphaBlock = FindBlock(graph.FragmentBlocks, "SurfaceDescription.Alpha");
            var clipBlock = FindBlock(graph.FragmentBlocks, "SurfaceDescription.AlphaClipThreshold");
            var baseColorBlock = FindBlock(graph.FragmentBlocks, "SurfaceDescription.BaseColor");
            var spriteColorBlock = FindBlock(graph.FragmentBlocks, "SurfaceDescription.SpriteColor");

            // Check legacy MasterNode if no modern blocks exist
            ParsedNode legacyMaster = graph.FragmentBlocks.Count == 0
                ? ParsedGraph.FindLegacyMasterNode(graph)
                : null;

            // If SpriteColor is used without a separate Alpha block, extract both RGB and A from SpriteColor
            string spriteColorTmp = null;
            if (alphaBlock == null && baseColorBlock == null && spriteColorBlock != null)
            {
                var scVal = ShaderGraphEvaluator.EvaluateBlockInput(ctx, spriteColorBlock, ValueKind.Float4, EvalValue.FromExpr("float4(1.0, 1.0, 1.0, 1.0)", ValueKind.Float4));
                spriteColorTmp = ctx.NextTemp("sc");
                ctx.Statements.Add($"float4 {spriteColorTmp} = {scVal.Expr};");
                res.BaseColorExpr = $"{spriteColorTmp}.rgb";
                res.AlphaExpr = $"{spriteColorTmp}.a";
            }
            else if (alphaBlock != null)
                res.AlphaExpr = ShaderGraphEvaluator.EvaluateBlockInput(ctx, alphaBlock, ValueKind.Float1, EvalValue.FromExpr("1.0", ValueKind.Float1)).Expr;
            else if (legacyMaster != null)
                res.AlphaExpr = EvalLegacyMasterSlot(ctx, legacyMaster, "Alpha", ValueKind.Float1, "1.0");

            if (clipBlock != null)
                res.AlphaClipThresholdExpr = ShaderGraphEvaluator.EvaluateBlockInput(ctx, clipBlock, ValueKind.Float1, EvalValue.FromExpr("0.5", ValueKind.Float1)).Expr;
            else if (legacyMaster != null)
                res.AlphaClipThresholdExpr = EvalLegacyMasterSlot(ctx, legacyMaster, "AlphaClipThreshold", ValueKind.Float1, "0.5");

            if (alphaOnly)
                return res;

            if (spriteColorTmp == null)
            {
                var colorBlock = baseColorBlock ?? spriteColorBlock;
                if (colorBlock != null)
                {
                    string defCol = isSprite ? "float3(1.0, 1.0, 1.0)" : "float3(0.5, 0.5, 0.5)";
                    res.BaseColorExpr = ShaderGraphEvaluator.EvaluateBlockInput(ctx, colorBlock, ValueKind.Float3, EvalValue.FromExpr(defCol, ValueKind.Float3)).Expr;
                }
                else if (legacyMaster != null)
                {
                    res.BaseColorExpr = EvalLegacyMasterSlot(ctx, legacyMaster, "Albedo", ValueKind.Float3,
                        EvalLegacyMasterSlot(ctx, legacyMaster, "Color", ValueKind.Float3, "float3(1.0, 1.0, 1.0)"));
                }
            }

            var normalTS = FindBlock(graph.FragmentBlocks, "SurfaceDescription.NormalTS");
            var normalOS = FindBlock(graph.FragmentBlocks, "SurfaceDescription.NormalOS");
            var normalWS = FindBlock(graph.FragmentBlocks, "SurfaceDescription.NormalWS");
            if (normalTS != null && (normalTS.Slots.Count == 0 || ShaderGraphEvaluator.IsSlotConnected(ctx, normalTS, normalTS.Slots[0].Id)))
            {
                res.NormalExpr = ShaderGraphEvaluator.EvaluateBlockInput(ctx, normalTS, ValueKind.Float3, EvalValue.FromExpr("float3(0.0, 0.0, 1.0)", ValueKind.Float3)).Expr;
                res.NormalSpace = 0;
                res.HasNormalBlock = true;
            }
            else if (normalWS != null && (normalWS.Slots.Count == 0 || ShaderGraphEvaluator.IsSlotConnected(ctx, normalWS, normalWS.Slots[0].Id)))
            {
                res.NormalExpr = ShaderGraphEvaluator.EvaluateBlockInput(ctx, normalWS, ValueKind.Float3, EvalValue.FromExpr("sg_NormalWS", ValueKind.Float3)).Expr;
                res.NormalSpace = 2;
                res.HasNormalBlock = true;
            }
            else if (normalOS != null && (normalOS.Slots.Count == 0 || ShaderGraphEvaluator.IsSlotConnected(ctx, normalOS, normalOS.Slots[0].Id)))
            {
                res.NormalExpr = ShaderGraphEvaluator.EvaluateBlockInput(ctx, normalOS, ValueKind.Float3, EvalValue.FromExpr("sg_NormalOS", ValueKind.Float3)).Expr;
                res.NormalSpace = 1;
                res.HasNormalBlock = true;
            }
            else if (legacyMaster != null)
            {
                string ln = EvalLegacyMasterSlot(ctx, legacyMaster, "Normal", ValueKind.Float3, null);
                if (ln != null)
                {
                    res.NormalExpr = ln;
                    int dropOff = legacyMaster.Raw?["m_NormalDropOffSpace"]?.AsInt(0) ?? 0;
                    res.NormalSpace = (dropOff >= 0 && dropOff <= 2) ? dropOff : 0;
                    res.HasNormalBlock = true;
                }
            }

            var metallicBlock = FindBlock(graph.FragmentBlocks, "SurfaceDescription.Metallic");
            if (metallicBlock != null)
                res.MetallicExpr = ShaderGraphEvaluator.EvaluateBlockInput(ctx, metallicBlock, ValueKind.Float1, EvalValue.FromExpr("0.0", ValueKind.Float1)).Expr;
            else if (legacyMaster != null)
                res.MetallicExpr = EvalLegacyMasterSlot(ctx, legacyMaster, "Metallic", ValueKind.Float1, "0.0");

            var specBlock = FindBlock(graph.FragmentBlocks, "SurfaceDescription.Specular");
            if (specBlock != null)
                res.SpecularExpr = ShaderGraphEvaluator.EvaluateBlockInput(ctx, specBlock, ValueKind.Float3, EvalValue.FromExpr("float3(0.5, 0.5, 0.5)", ValueKind.Float3)).Expr;
            else if (legacyMaster != null)
                res.SpecularExpr = EvalLegacyMasterSlot(ctx, legacyMaster, "Specular", ValueKind.Float3, "float3(0.5, 0.5, 0.5)");

            var smoothBlock = FindBlock(graph.FragmentBlocks, "SurfaceDescription.Smoothness");
            if (smoothBlock != null)
                res.SmoothnessExpr = ShaderGraphEvaluator.EvaluateBlockInput(ctx, smoothBlock, ValueKind.Float1, EvalValue.FromExpr("0.5", ValueKind.Float1)).Expr;
            else if (legacyMaster != null)
                res.SmoothnessExpr = EvalLegacyMasterSlot(ctx, legacyMaster, "Smoothness", ValueKind.Float1, "0.5");

            var occBlock = FindBlock(graph.FragmentBlocks, "SurfaceDescription.Occlusion");
            if (occBlock != null)
                res.OcclusionExpr = ShaderGraphEvaluator.EvaluateBlockInput(ctx, occBlock, ValueKind.Float1, EvalValue.FromExpr("1.0", ValueKind.Float1)).Expr;
            else if (legacyMaster != null)
                res.OcclusionExpr = EvalLegacyMasterSlot(ctx, legacyMaster, "Occlusion", ValueKind.Float1, "1.0");

            var emisBlock = FindBlock(graph.FragmentBlocks, "SurfaceDescription.Emission");
            if (emisBlock != null)
                res.EmissionExpr = ShaderGraphEvaluator.EvaluateBlockInput(ctx, emisBlock, ValueKind.Float3, EvalValue.FromExpr("float3(0.0, 0.0, 0.0)", ValueKind.Float3)).Expr;
            else if (legacyMaster != null)
                res.EmissionExpr = EvalLegacyMasterSlot(ctx, legacyMaster, "Emission", ValueKind.Float3, "float3(0.0, 0.0, 0.0)");

            var maskBlock = FindBlock(graph.FragmentBlocks, "SurfaceDescription.SpriteMask");
            if (maskBlock != null)
                res.SpriteMaskExpr = ShaderGraphEvaluator.EvaluateBlockInput(ctx, maskBlock, ValueKind.Float4, EvalValue.FromExpr("float4(1.0, 1.0, 1.0, 1.0)", ValueKind.Float4)).Expr;

            var coatMaskBlock = FindBlock(graph.FragmentBlocks, "SurfaceDescription.CoatMask");
            if (coatMaskBlock != null)
                res.CoatMaskExpr = ShaderGraphEvaluator.EvaluateBlockInput(ctx, coatMaskBlock, ValueKind.Float1, EvalValue.FromExpr("0.0", ValueKind.Float1)).Expr;

            var coatSmoothBlock = FindBlock(graph.FragmentBlocks, "SurfaceDescription.CoatSmoothness");
            if (coatSmoothBlock != null)
                res.CoatSmoothnessExpr = ShaderGraphEvaluator.EvaluateBlockInput(ctx, coatSmoothBlock, ValueKind.Float1, EvalValue.FromExpr("0.0", ValueKind.Float1)).Expr;

            return res;
        }

        private static string EvalLegacyMasterSlot(EvalContext ctx, ParsedNode master, string slotName, ValueKind kind, string fallback)
        {
            for (int i = 0; i < master.Slots.Count; i++)
            {
                var s = master.Slots[i];
                if (s.SlotType == 0 &&
                    (string.Equals(s.ShaderOutputName, slotName, StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(s.DisplayName, slotName, StringComparison.OrdinalIgnoreCase)))
                {
                    if (fallback == null && !ShaderGraphEvaluator.IsSlotConnected(ctx, master, s.Id))
                        return null;
                    return ShaderGraphEvaluator.EvaluateInputSlot(ctx, master, s.Id, kind).Expr;
                }
            }
            return fallback;
        }

        internal static ParsedNode FindBlock(List<ParsedNode> blocks, string descriptor)
        {
            for (int i = 0; i < blocks.Count; i++)
            {
                if (string.Equals(blocks[i].SerializedDescriptor, descriptor, StringComparison.Ordinal))
                    return blocks[i];
            }
            return null;
        }

        private static void EmitKeywordPragmas(ShaderStringBuilder sb, ParsedGraph graph, EvalContext vCtx = null, EvalContext fCtx = null)
        {
            var emittedRefs = new HashSet<string>(StringComparer.Ordinal);
            void EmitList(List<ParsedKeyword> list)
            {
                if (list == null) return;
                for (int i = 0; i < list.Count; i++)
                {
                    var kw = list[i];
                    if (kw == null || kw.KeywordDefinition == 2 || string.IsNullOrEmpty(kw.ReferenceName))
                        continue;
                    if (!emittedRefs.Add(kw.ReferenceName))
                        continue;
                    string directive = kw.KeywordDefinition == 1
                        ? (kw.KeywordScope == 0 ? "#pragma multi_compile_local" : "#pragma multi_compile")
                        : (kw.KeywordScope == 0 ? "#pragma shader_feature_local" : "#pragma shader_feature");
                    if (kw.KeywordType == 0)
                    {
                        sb.AppendLine($"{directive} _ {kw.ReferenceName}");
                    }
                    else if (kw.Entries.Count > 0)
                    {
                        var line = new StringBuilder(directive);
                        for (int e = 0; e < kw.Entries.Count; e++)
                            line.Append(' ').Append(kw.ReferenceName).Append('_').Append(kw.Entries[e].referenceName);
                        sb.AppendLine(line.ToString());
                    }
                }
            }
            EmitList(graph.Keywords);
            if (vCtx != null) EmitList(vCtx.RequiredSubGraphKeywords);
            if (fCtx != null) EmitList(fCtx.RequiredSubGraphKeywords);
        }

        private static void EmitPassUniformsAndHelpers(
            ShaderStringBuilder sb,
            ParsedGraph graph,
            EvalContext vCtx,
            EvalContext fCtx,
            bool is2DPass,
            bool isFullscreenPass = false)
        {
            var helpers = new HashSet<string>(StringComparer.Ordinal);
            var inlineSamplers = new HashSet<string>(StringComparer.Ordinal);
            var customIncludes = new HashSet<string>(StringComparer.Ordinal);
            var inlineTextures = new Dictionary<string, (string guid, ValueKind kind)>(StringComparer.Ordinal);
            var customDefs = new List<string>();
            var seenCustomDefs = new HashSet<string>(StringComparer.Ordinal);

            void Collect(EvalContext c)
            {
                if (c == null) return;
                foreach (var h in c.RequiredHelperBlocks) helpers.Add(h);
                foreach (var s in c.RequiredInlineSamplers) inlineSamplers.Add(s);
                foreach (var inc in c.RequiredCustomIncludes) customIncludes.Add(inc);
                foreach (var kv in c.InlineTextureProps)
                {
                    if (!inlineTextures.ContainsKey(kv.Key))
                        inlineTextures[kv.Key] = kv.Value;
                }
                for (int i = 0; i < c.CustomFunctionDefs.Count; i++)
                {
                    if (seenCustomDefs.Add(c.CustomFunctionDefs[i]))
                        customDefs.Add(c.CustomFunctionDefs[i]);
                }
            }
            Collect(vCtx);
            Collect(fCtx);

            // Emit Texture / Sampler declarations
            var declaredTex = new HashSet<string>(s_UrpBuiltinTextures, StringComparer.Ordinal);
            var declaredSamplers = new HashSet<string>(StringComparer.Ordinal);
            foreach (var bt in declaredTex)
                declaredSamplers.Add("sampler" + bt);

            var declaredUnif = new HashSet<string>(s_UrpBuiltinUniforms, StringComparer.Ordinal);

            bool needBlit = isFullscreenPass ||
                            (vCtx != null && vCtx.NeedsBlitTexture) ||
                            (fCtx != null && fCtx.NeedsBlitTexture);
            if (needBlit)
            {
                if (declaredTex.Add("_BlitTexture"))
                    sb.AppendLine("TEXTURE2D(_BlitTexture);");
                if (declaredSamplers.Add("sampler_BlitTexture"))
                    sb.AppendLine("SAMPLER(sampler_BlitTexture);");
                if (declaredUnif.Add("_BlitScaleBias"))
                    sb.AppendLine("float4 _BlitScaleBias;");
                if (declaredUnif.Add("_BlitTexture_TexelSize"))
                    sb.AppendLine("float4 _BlitTexture_TexelSize;");
            }

            for (int i = 0; i < graph.Properties.Count; i++)
            {
                var p = graph.Properties[i];
                if (string.IsNullOrEmpty(p.ReferenceName)) continue;
                if (p.Kind == ValueKind.Texture2D && declaredTex.Add(p.ReferenceName))
                {
                    bool guardSortingLayer2D = is2DPass && p.ReferenceName == "_CameraSortingLayerTexture";
                    if (guardSortingLayer2D) sb.AppendLine("#if !defined(UNBOUND_URP_LIGHTING_UTILITY_2D_INCLUDED)");
                    sb.AppendLine($"TEXTURE2D({p.ReferenceName});");
                    if (declaredSamplers.Add("sampler" + p.ReferenceName))
                        sb.AppendLine($"SAMPLER(sampler{p.ReferenceName});");
                    if (guardSortingLayer2D) sb.AppendLine("#endif");
                }
                else if (p.Kind == ValueKind.Texture2DArray && declaredTex.Add(p.ReferenceName))
                {
                    sb.AppendLine($"TEXTURE2D_ARRAY({p.ReferenceName});");
                    if (declaredSamplers.Add("sampler" + p.ReferenceName))
                        sb.AppendLine($"SAMPLER(sampler{p.ReferenceName});");
                }
                else if (p.Kind == ValueKind.Texture3D && declaredTex.Add(p.ReferenceName))
                {
                    sb.AppendLine($"TEXTURE3D({p.ReferenceName});");
                    if (declaredSamplers.Add("sampler" + p.ReferenceName))
                        sb.AppendLine($"SAMPLER(sampler{p.ReferenceName});");
                }
                else if (p.Kind == ValueKind.Cubemap && declaredTex.Add(p.ReferenceName))
                {
                    sb.AppendLine($"TEXTURECUBE({p.ReferenceName});");
                    if (declaredSamplers.Add("sampler" + p.ReferenceName))
                        sb.AppendLine($"SAMPLER(sampler{p.ReferenceName});");
                }
            }

            foreach (var kv in inlineTextures)
            {
                string propName = kv.Key;
                ValueKind tKind = kv.Value.kind;
                if (declaredTex.Add(propName))
                {
                    if (tKind == ValueKind.Cubemap) sb.AppendLine($"TEXTURECUBE({propName});");
                    else if (tKind == ValueKind.Texture3D) sb.AppendLine($"TEXTURE3D({propName});");
                    else if (tKind == ValueKind.Texture2DArray) sb.AppendLine($"TEXTURE2D_ARRAY({propName});");
                    else sb.AppendLine($"TEXTURE2D({propName});");
                    if (declaredSamplers.Add("sampler" + propName))
                        sb.AppendLine($"SAMPLER(sampler{propName});");
                }
            }

            foreach (var samp in inlineSamplers)
            {
                if (declaredSamplers.Add(samp))
                    sb.AppendLine($"SAMPLER({samp});");
            }

            // Emit scalar/vector/matrix material uniforms and Texture2D _ST/_TexelSize in CBUFFER_START(UnityPerMaterial)
            if (is2DPass)
            {
                sb.AppendLine("#if defined(UNBOUND_URP_CORE_2D_INCLUDED)");
                sb.AppendLine("half4 unity_SpriteColor;");
                sb.AppendLine("#endif");
            }
            var cbufLines = new List<string>();
            if (is2DPass && declaredUnif.Add("_RendererColor"))
                cbufLines.Add("float4 _RendererColor;");
            for (int i = 0; i < graph.Properties.Count; i++)
            {
                var p = graph.Properties[i];
                if (string.IsNullOrEmpty(p.ReferenceName))
                    continue;

                if (p.Kind == ValueKind.Texture2D)
                {
                    string stName = p.ReferenceName + "_ST";
                    string tsName = p.ReferenceName + "_TexelSize";
                    if (declaredUnif.Add(stName))
                        cbufLines.Add($"float4 {stName};");
                    if (declaredUnif.Add(tsName))
                        cbufLines.Add($"float4 {tsName};");
                    continue;
                }

                if (!declaredUnif.Add(p.ReferenceName))
                    continue;

                switch (p.Kind)
                {
                    case ValueKind.Float1:
                    case ValueKind.Bool:
                        cbufLines.Add($"float {p.ReferenceName};");
                        break;
                    case ValueKind.Float2:
                        cbufLines.Add($"float2 {p.ReferenceName};");
                        break;
                    case ValueKind.Float3:
                        cbufLines.Add($"float3 {p.ReferenceName};");
                        break;
                    case ValueKind.Float4:
                        cbufLines.Add($"float4 {p.ReferenceName};");
                        break;
                    case ValueKind.Matrix2:
                        cbufLines.Add($"float2x2 {p.ReferenceName};");
                        break;
                    case ValueKind.Matrix3:
                        cbufLines.Add($"float3x3 {p.ReferenceName};");
                        break;
                    case ValueKind.Matrix4:
                        cbufLines.Add($"float4x4 {p.ReferenceName};");
                        break;
                }
            }

            foreach (var kv in inlineTextures)
            {
                if (kv.Value.kind == ValueKind.Texture2D)
                {
                    string stName = kv.Key + "_ST";
                    string tsName = kv.Key + "_TexelSize";
                    if (declaredUnif.Add(stName)) cbufLines.Add($"float4 {stName};");
                    if (declaredUnif.Add(tsName)) cbufLines.Add($"float4 {tsName};");
                }
            }

            if (cbufLines.Count > 0)
            {
                sb.AppendLine("CBUFFER_START(UnityPerMaterial)");
                for (int i = 0; i < cbufLines.Count; i++)
                    sb.AppendLine("    " + cbufLines[i]);
                sb.AppendLine("CBUFFER_END");
            }

            foreach (var inc in customIncludes)
                sb.AppendLine($"#include_with_pragmas \"{inc}\"");

            ShaderGraphEvaluator.EmitRequestedHelpers(sb, helpers);

            for (int i = 0; i < customDefs.Count; i++)
                sb.AppendLines(customDefs[i]);
        }

        private static void EmitCommonAttributesAndVaryings(
            ShaderStringBuilder sb,
            bool needUv2,
            bool needUv3,
            bool is3D,
            List<CustomInterpInfo> customInterps = null)
        {
            sb.AppendLine("struct Attributes");
            using (sb.BlockSemicolonScope())
            {
                sb.AppendLine("float4 positionOS : POSITION;");
                sb.AppendLine("float3 normalOS : NORMAL;");
                sb.AppendLine("float4 tangentOS : TANGENT;");
                sb.AppendLine("float4 uv0 : TEXCOORD0;");
                sb.AppendLine("float4 uv1 : TEXCOORD1;");
                if (needUv2) sb.AppendLine("float4 uv2 : TEXCOORD2;");
                if (needUv3) sb.AppendLine("float4 uv3 : TEXCOORD3;");
                sb.AppendLine("float4 color : COLOR;");
                sb.AppendLine("UNITY_VERTEX_INPUT_INSTANCE_ID");
            }

            sb.AppendLine("struct Varyings");
            using (sb.BlockSemicolonScope())
            {
                sb.AppendLine("float4 positionCS : SV_POSITION;");
                sb.AppendLine("float3 positionWS : TEXCOORD0;");
                sb.AppendLine("float3 normalWS : TEXCOORD1;");
                sb.AppendLine("float4 tangentWS : TEXCOORD2;");
                sb.AppendLine("float4 uv0 : TEXCOORD3;");
                sb.AppendLine("float4 uv1 : TEXCOORD4;");
                sb.AppendLine("float4 screenPos : TEXCOORD5;");
                if (is3D)
                {
                    sb.AppendLine("float4 shadowCoord : TEXCOORD6;");
                    sb.AppendLine("float fogCoord : TEXCOORD7;");
                }
                if (needUv2) sb.AppendLine("float4 uv2 : TEXCOORD8;");
                if (needUv3) sb.AppendLine("float4 uv3 : TEXCOORD9;");
                if (customInterps != null)
                {
                    int tc = 10;
                    for (int i = 0; i < customInterps.Count; i++)
                        sb.AppendLine($"{ShaderGraphEvaluator.HlslType(customInterps[i].Kind)} {customInterps[i].FieldName} : TEXCOORD{tc++};");
                }
                sb.AppendLine("float4 color : COLOR;");
                sb.AppendLine("UNITY_VERTEX_INPUT_INSTANCE_ID");
            }
        }

        private static void EmitUrpVertexBody(ShaderStringBuilder sb, EvaluatedVertex vEval, bool needUv2, bool needUv3, bool is3D, bool shadowCaster = false)
        {
            sb.AppendLine("Varyings Vert(Attributes input)");
            using (sb.BlockScope())
            {
                sb.AppendLine("Varyings output;");
                sb.AppendLine("UNITY_SETUP_INSTANCE_ID(input);");
                sb.AppendLine("UNITY_TRANSFER_INSTANCE_ID(input, output);");
                if (!is3D)
                    sb.AppendLine("SetUpSpriteInstanceProperties();");

                sb.AppendLine("float3 sg_PositionOS = input.positionOS.xyz;");
                sb.AppendLine("float3 sg_NormalOS = input.normalOS;");
                sb.AppendLine("float3 sg_TangentOS = input.tangentOS.xyz;");
                sb.AppendLine("float4 sg_UV0 = input.uv0;");
                sb.AppendLine("float4 sg_UV1 = input.uv1;");
                if (needUv2) sb.AppendLine("float4 sg_UV2 = input.uv2;");
                if (needUv3) sb.AppendLine("float4 sg_UV3 = input.uv3;");
                sb.AppendLine(is3D ? "float4 sg_VertexColor = input.color;" : "float4 sg_VertexColor = input.color * unity_SpriteColor;");

                if (vEval.HasCustomVertex)
                {
                    sb.AppendLine("float3 sg_PositionWS = TransformObjectToWorld(sg_PositionOS);");
                    sb.AppendLine("float3 sg_NormalWS = TransformObjectToWorldNormal(sg_NormalOS);");
                    sb.AppendLine("float3 sg_TangentWS = TransformObjectToWorldDir(sg_TangentOS);");
                    sb.AppendLine("float sg_Sign = (input.tangentOS.w != 0.0 ? input.tangentOS.w : 1.0) * (unity_WorldTransformParams.w != 0.0 ? unity_WorldTransformParams.w : 1.0);");
                    sb.AppendLine("float3 sg_BitangentWS = cross(sg_NormalWS, sg_TangentWS) * sg_Sign;");
                    sb.AppendLine("float3x3 sg_TangentToWorld = float3x3(sg_TangentWS, sg_BitangentWS, sg_NormalWS);");
                    sb.AppendLine("float3 sg_ViewDirWS = GetWorldSpaceNormalizeViewDir(sg_PositionWS);");
                    sb.AppendLine("float4 sg_ScreenPosRaw = ComputeScreenPos(TransformWorldToHClip(sg_PositionWS), _ProjectionParams.x);");
                    sb.AppendLine("float4 sg_ScreenPosNorm = float4(sg_ScreenPosRaw.xy / max(sg_ScreenPosRaw.w, 1e-5), sg_ScreenPosRaw.zw);");
                    sb.AppendLine("float2 sg_NDCPos = sg_ScreenPosNorm.xy;");
                    sb.AppendLine("float2 sg_PixelPos = sg_NDCPos * _ScaledScreenParams.xy;");

                    for (int i = 0; i < vEval.Ctx.Statements.Count; i++)
                        sb.AppendLine(vEval.Ctx.Statements[i]);

                    sb.AppendLine($"sg_PositionOS = {vEval.PosExpr};");
                    sb.AppendLine($"sg_NormalOS = {vEval.NormExpr};");
                    sb.AppendLine($"sg_TangentOS = {vEval.TangExpr};");
                    for (int i = 0; i < vEval.CustomInterpolators.Count; i++)
                    {
                        var ci = vEval.CustomInterpolators[i];
                        sb.AppendLine($"output.{ci.FieldName} = {ci.Expr};");
                    }
                }

                sb.AppendLine("VertexPositionInputs posInputs = GetVertexPositionInputs(sg_PositionOS);");
                sb.AppendLine("VertexNormalInputs normInputs = GetVertexNormalInputs(sg_NormalOS, float4(sg_TangentOS, input.tangentOS.w));");
                sb.AppendLine("output.positionWS = posInputs.positionWS;");
                sb.AppendLine("output.normalWS = normInputs.normalWS;");
                sb.AppendLine("float tSign = (input.tangentOS.w != 0.0 ? input.tangentOS.w : 1.0) * (unity_WorldTransformParams.w != 0.0 ? unity_WorldTransformParams.w : 1.0);");
                sb.AppendLine("output.tangentWS = float4(normInputs.tangentWS, tSign);");
                sb.AppendLine("output.uv0 = input.uv0;");
                sb.AppendLine("output.uv1 = input.uv1;");
                if (needUv2) sb.AppendLine("output.uv2 = input.uv2;");
                if (needUv3) sb.AppendLine("output.uv3 = input.uv3;");
                sb.AppendLine(is3D ? "output.color = input.color;" : "output.color = input.color * unity_SpriteColor;");
                sb.AppendLine("output.screenPos = posInputs.positionNDC;");
                if (is3D)
                {
                    if (shadowCaster)
                    {
                        sb.AppendLine("output.shadowCoord = float4(0.0, 0.0, 0.0, 0.0);");
                        sb.AppendLine("output.fogCoord = 0.0;");
                        sb.AppendLine("#if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)");
                        sb.AppendLine("    float3 sg_ShadowLightDir = SafeNormalize(_LightPosition.xyz - posInputs.positionWS);");
                        sb.AppendLine("#else");
                        sb.AppendLine("    float3 sg_ShadowLightDir = _LightDirection;");
                        sb.AppendLine("#endif");
                        sb.AppendLine("output.positionCS = TransformWorldToHClip(ApplyShadowBias(posInputs.positionWS, normInputs.normalWS, sg_ShadowLightDir));");
                    }
                    else
                    {
                        sb.AppendLine("output.shadowCoord = GetShadowCoord(posInputs);");
                        sb.AppendLine("output.fogCoord = (float)ComputeFogFactorZ0ToFar(max(0.0, -posInputs.positionVS.z));");
                        sb.AppendLine("output.positionCS = posInputs.positionCS;");
                    }
                }
                else
                {
                    sb.AppendLine("output.positionCS = posInputs.positionCS;");
                }
                sb.AppendLine("return output;");
            }
        }

        private static void EmitFragmentStagePreamble(
            ShaderStringBuilder sb,
            EvalContext fCtx,
            bool needUv2,
            bool needUv3,
            bool is3D,
            List<CustomInterpInfo> customInterps = null)
        {
            sb.AppendLine("UNITY_SETUP_INSTANCE_ID(input);");
            sb.AppendLine("float3 sg_PositionWS = input.positionWS;");
            sb.AppendLine("float3 sg_PositionOS = TransformWorldToObject(sg_PositionWS);");
            sb.AppendLine("float3 sg_NormalWS = SafeNormalize(input.normalWS);");
            sb.AppendLine("float3 sg_NormalOS = TransformWorldToObjectNormal(sg_NormalWS);");
            sb.AppendLine("float3 sg_TangentWS = SafeNormalize(input.tangentWS.xyz);");
            sb.AppendLine("float3 sg_TangentOS = TransformWorldToObjectDir(sg_TangentWS);");
            sb.AppendLine("float3 sg_BitangentWS = SafeNormalize(cross(sg_NormalWS, sg_TangentWS) * input.tangentWS.w);");
            sb.AppendLine("float3x3 sg_TangentToWorld = float3x3(sg_TangentWS, sg_BitangentWS, sg_NormalWS);");
            sb.AppendLine("float3 sg_ViewDirWS = (float3)GetWorldSpaceNormalizeViewDir(sg_PositionWS);");
            sb.AppendLine("float4 sg_UV0 = input.uv0;");
            sb.AppendLine("float4 sg_UV1 = input.uv1;");
            if (needUv2) sb.AppendLine("float4 sg_UV2 = input.uv2;");
            if (needUv3) sb.AppendLine("float4 sg_UV3 = input.uv3;");
            if (customInterps != null)
            {
                for (int i = 0; i < customInterps.Count; i++)
                {
                    var ci = customInterps[i];
                    sb.AppendLine($"{ShaderGraphEvaluator.HlslType(ci.Kind)} {ci.FieldName} = input.{ci.FieldName};");
                }
            }
            sb.AppendLine("float4 sg_VertexColor = input.color;");
            sb.AppendLine("float4 sg_ScreenPosRaw = input.screenPos;");
            sb.AppendLine("float4 sg_ScreenPosNorm = float4(input.screenPos.xy / max(input.screenPos.w, 1e-5), input.screenPos.zw);");
            sb.AppendLine("float2 sg_ScaledScreenSize = (_ScaledScreenParams.x > 0.0 && _ScaledScreenParams.y > 0.0) ? _ScaledScreenParams.xy : _ScreenParams.xy;");
            sb.AppendLine("#if UNITY_UV_STARTS_AT_TOP");
            sb.AppendLine("float2 sg_PixelPos = float2(input.positionCS.x, (_ProjectionParams.x < 0.0) ? (sg_ScaledScreenSize.y - input.positionCS.y) : input.positionCS.y);");
            sb.AppendLine("#else");
            sb.AppendLine("float2 sg_PixelPos = float2(input.positionCS.x, (_ProjectionParams.x > 0.0) ? (sg_ScaledScreenSize.y - input.positionCS.y) : input.positionCS.y);");
            sb.AppendLine("#endif");
            sb.AppendLine("float2 sg_NDCPos = sg_PixelPos / sg_ScaledScreenSize;");
            sb.AppendLine("sg_NDCPos.y = 1.0 - sg_NDCPos.y;");
            if (is3D)
                sb.AppendLine("float sg_FogFactor = input.fogCoord;");
            else
                sb.AppendLine("float sg_FogFactor = 1.0;");
            if (fCtx != null && fCtx.NeedsFrontFace)
                sb.AppendLine("bool sg_IsFrontFace = isFrontFace;");

            if (fCtx != null)
            {
                for (int i = 0; i < fCtx.Statements.Count; i++)
                    sb.AppendLine(fCtx.Statements[i]);
            }
        }

        private static void EmitUrpSceneIncludes(ShaderStringBuilder sb, bool includeLighting, bool includeGBuffer, bool includeShadows, bool includeLodCrossFade = false)
        {
            sb.AppendLine("#include \"Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl\"");
            if (includeLodCrossFade)
                sb.AppendLine("#include \"Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl\"");
            sb.AppendLine("#ifndef UNITY_MATRIX_I_M");
            sb.AppendLine("#define UNITY_MATRIX_I_M unity_WorldToObject");
            sb.AppendLine("#endif");
            sb.AppendLine("#ifndef UNITY_MATRIX_I_V");
            sb.AppendLine("#define UNITY_MATRIX_I_V unity_MatrixInvV");
            sb.AppendLine("#endif");
            sb.AppendLine("#ifndef UNITY_MATRIX_I_P");
            sb.AppendLine("#define UNITY_MATRIX_I_P unity_MatrixInvP");
            sb.AppendLine("#endif");
            sb.AppendLine("#ifndef UNITY_MATRIX_I_VP");
            sb.AppendLine("#define UNITY_MATRIX_I_VP unity_MatrixInvVP");
            sb.AppendLine("#endif");
            if (includeLighting)
            {
                sb.AppendLine("#include \"Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl\"");
                sb.AppendLine("#ifndef UNITY_LOOP");
                sb.AppendLine("#define UNITY_LOOP");
                sb.AppendLine("#endif");
                sb.AppendLine("#ifndef URP_FP_DIRECTIONAL_LIGHTS_COUNT");
                sb.AppendLine("#define URP_FP_DIRECTIONAL_LIGHTS_COUNT 0u");
                sb.AppendLine("#endif");
                sb.AppendLine("#ifndef MAX_VISIBLE_LIGHTS");
                sb.AppendLine("#define MAX_VISIBLE_LIGHTS 32u");
                sb.AppendLine("#endif");
                sb.AppendLine("#ifndef LIGHT_LOOP_BEGIN");
                sb.AppendLine("#define LIGHT_LOOP_BEGIN(lightCount) for (uint lightIndex = 0u; lightIndex < (uint)(lightCount); ++lightIndex) {");
                sb.AppendLine("#endif");
                sb.AppendLine("#ifndef LIGHT_LOOP_END");
                sb.AppendLine("#define LIGHT_LOOP_END }");
                sb.AppendLine("#endif");
                sb.AppendLine("#ifndef UNBOUND_SG_NORM_SCREEN_UV_3");
                sb.AppendLine("#define UNBOUND_SG_NORM_SCREEN_UV_3");
                sb.AppendLine("float2 GetNormalizedScreenSpaceUV(float3 positionCS) { return GetNormalizedScreenSpaceUV(positionCS.xy); }");
                sb.AppendLine("#endif");
            }
            if (includeGBuffer)
                sb.AppendLine("#include \"Packages/com.unity.render-pipelines.universal/ShaderLibrary/UnityGBuffer.hlsl\"");
            if (includeShadows)
                sb.AppendLine("#include \"Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl\"");
            sb.AppendLine("#include \"Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl\"");
            sb.AppendLine("#include \"Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl\"");
            sb.AppendLine("#include \"Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl\"");
            sb.AppendLine("#ifndef SHADERGRAPH_SAMPLE_SCENE_DEPTH");
            sb.AppendLine("#define SHADERGRAPH_SAMPLE_SCENE_DEPTH(uv) SampleSceneDepth(uv)");
            sb.AppendLine("#endif");
            sb.AppendLine("#ifndef SHADERGRAPH_SAMPLE_SCENE_COLOR");
            sb.AppendLine("#define SHADERGRAPH_SAMPLE_SCENE_COLOR(uv) SampleSceneColor(uv)");
            sb.AppendLine("#endif");
            sb.AppendLine("#ifndef SHADERGRAPH_SAMPLE_SCENE_NORMAL");
            sb.AppendLine("#define SHADERGRAPH_SAMPLE_SCENE_NORMAL(uv) SampleSceneNormals(uv)");
            sb.AppendLine("#endif");
            sb.AppendLine("#include \"Packages/com.unity.shadergraph/ShaderGraphLibrary/Functions.hlsl\"");
        }

        private static void RecordInlineTextures(EvalContext ctx, Dictionary<string, (string guid, ValueKind kind)> into)
        {
            if (ctx == null || into == null) return;
            foreach (var kv in ctx.InlineTextureProps)
            {
                if (!into.ContainsKey(kv.Key))
                    into[kv.Key] = kv.Value;
            }
        }

        private static void EmitUniversalSubShader(
            ShaderStringBuilder sb,
            ParsedGraph graph,
            ParsedTarget target,
            Action<string> onDep,
            Dictionary<string, (string guid, ValueKind kind)> inlineTextures)
        {
            if (target.SubTargetKind == SubTargetKind.Fullscreen)
            {
                var fsEval = EvaluateSurfaceGraph(graph, target, alphaOnly: false, onDep);
                RecordInlineTextures(fsEval.Ctx, inlineTextures);
                sb.AppendLine("SubShader");
                using (sb.BlockScope())
                {
                    sb.AppendLine("Tags { \"RenderPipeline\" = \"UniversalPipeline\" \"RenderType\" = \"Opaque\" }");
                    EmitUniversalFullscreenPasses(sb, graph, target, fsEval);
                }
                return;
            }

            bool is2DSprite = target.SubTargetKind == SubTargetKind.SpriteLit ||
                              target.SubTargetKind == SubTargetKind.SpriteCustomLit ||
                              target.SubTargetKind == SubTargetKind.SpriteUnlit;
            bool isLit = target.SubTargetKind == SubTargetKind.Lit || target.SubTargetKind == SubTargetKind.SixWay;
            bool isSpriteLit = target.SubTargetKind == SubTargetKind.SpriteLit || target.SubTargetKind == SubTargetKind.SpriteCustomLit;

            var vEval = EvaluateVertexGraph(graph, onDep);
            var vPrevEval = (!is2DSprite && target.SurfaceType != 1 && target.AdditionalMotionVectorMode == 1 && vEval.HasCustomVertex)
                ? EvaluateVertexGraph(graph, onDep, "sgvp", "_LastTimeParameters")
                : null;
            var fEval = EvaluateSurfaceGraph(graph, target, alphaOnly: false, onDep, vEval);
            var fAlphaEval = (target.AlphaClip || (!is2DSprite && target.AllowMaterialOverride))
                ? EvaluateSurfaceGraph(graph, target, alphaOnly: true, onDep, vEval)
                : null;
            RecordInlineTextures(vEval.Ctx, inlineTextures);
            RecordInlineTextures(vPrevEval?.Ctx, inlineTextures);
            RecordInlineTextures(fEval.Ctx, inlineTextures);
            RecordInlineTextures(fAlphaEval?.Ctx, inlineTextures);

            bool needUv2 = vEval.Ctx.NeedsUv2 || fEval.Ctx.NeedsUv2;
            bool needUv3 = vEval.Ctx.NeedsUv3 || fEval.Ctx.NeedsUv3;
            string queue = GetRenderQueue(target);
            string renderType = GetRenderType(target);
            string blendCmd = (!is2DSprite && target.AllowMaterialOverride)
                ? "Blend [_SrcBlend] [_DstBlend]"
                : GetBlendCommand(target, is2DSprite);
            string zWrite = (!is2DSprite && target.AllowMaterialOverride)
                ? "ZWrite [_ZWrite]"
                : GetZWriteCommand(target);
            string cull = (!is2DSprite && target.AllowMaterialOverride)
                ? "Cull [_Cull]"
                : GetCullCommand(target);

            sb.AppendLine("SubShader");
            using (sb.BlockScope())
            {
                var tagParts = new List<string>
                {
                    "\"RenderPipeline\" = \"UniversalPipeline\"",
                    $"\"RenderType\" = \"{renderType}\""
                };
                if (isLit)
                    tagParts.Add("\"UniversalMaterialType\" = \"Lit\"");
                tagParts.Add($"\"Queue\" = \"{queue}\"");
                if (!is2DSprite && target.SupportsLODCrossFade)
                    tagParts.Add("\"DisableBatching\" = \"LODFading\"");
                if (!is2DSprite && target.SurfaceType != 1 && target.AdditionalMotionVectorMode != 0)
                    tagParts.Add("\"AlwaysRenderMotionVectors\" = \"true\"");
                sb.AppendLine($"Tags {{ {string.Join(" ", tagParts)} }}");

                if (is2DSprite)
                {
                    EmitUniversal2DPasses(sb, graph, target, vEval, fEval, isSpriteLit, needUv2, needUv3, blendCmd, zWrite, cull);
                }
                else
                {
                    EmitUniversal3DPasses(sb, graph, target, vEval, vPrevEval, fEval, fAlphaEval, isLit, needUv2, needUv3, blendCmd, zWrite, cull);
                }
            }
        }

        private static string GetFullscreenBlendCommand(int fullscreenBlendMode)
        {
            switch (fullscreenBlendMode)
            {
                case 1: return "Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha";
                case 2: return "Blend One OneMinusSrcAlpha, One OneMinusSrcAlpha";
                case 3: return "Blend SrcAlpha One, One One";
                case 4: return "Blend DstColor Zero";
                default: return "Blend One Zero";
            }
        }

        private static void EmitUniversalFullscreenPasses(
            ShaderStringBuilder sb,
            ParsedGraph graph,
            ParsedTarget target,
            EvaluatedSurface fEval)
        {
            string blendCmd = GetFullscreenBlendCommand(target.FullscreenBlendMode);
            string zWrite = target.FullscreenDepthWrite ? "ZWrite On" : "ZWrite Off";
            bool needUv2 = fEval.Ctx.NeedsUv2;
            bool needUv3 = fEval.Ctx.NeedsUv3;

            for (int passIdx = 0; passIdx < 2; passIdx++)
            {
                bool procedural = passIdx == 0;
                sb.AppendLine("Pass");
                using (sb.BlockScope())
                {
                    sb.AppendLine(procedural ? "Name \"DrawProcedural\"" : "Name \"Blit\"");
                    sb.AppendLine("Cull Off");
                    sb.AppendLine(blendCmd);
                    sb.AppendLine(zWrite);
                    sb.AppendLine("ZTest Always");
                    sb.AppendLine("HLSLPROGRAM");
                    sb.AppendLine("#pragma target 3.5");
                    sb.AppendLine("#pragma vertex Vert");
                    sb.AppendLine("#pragma fragment Frag");
                    sb.AppendLine("#pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT");
                    if (target.AlphaClip) sb.AppendLine("#define _ALPHATEST_ON 1");
                    EmitKeywordPragmas(sb, graph, null, fEval.Ctx);

                    EmitUrpSceneIncludes(sb, includeLighting: true, includeGBuffer: false, includeShadows: true);
                    EmitPassUniformsAndHelpers(sb, graph, null, fEval.Ctx, is2DPass: false, isFullscreenPass: true);

                    sb.AppendLine("struct Attributes");
                    using (sb.BlockSemicolonScope())
                    {
                        if (procedural)
                        {
                            sb.AppendLine("uint vertexID : SV_VertexID;");
                        }
                        else
                        {
                            sb.AppendLine("float4 positionOS : POSITION;");
                            sb.AppendLine("float4 uv0 : TEXCOORD0;");
                        }
                        sb.AppendLine("UNITY_VERTEX_INPUT_INSTANCE_ID");
                    }

                    sb.AppendLine("struct Varyings");
                    using (sb.BlockSemicolonScope())
                    {
                        sb.AppendLine("float4 positionCS : SV_POSITION;");
                        sb.AppendLine("float4 uv0 : TEXCOORD0;");
                        sb.AppendLine("UNITY_VERTEX_INPUT_INSTANCE_ID");
                    }

                    sb.AppendLine("Varyings Vert(Attributes input)");
                    using (sb.BlockScope())
                    {
                        sb.AppendLine("Varyings output;");
                        sb.AppendLine("UNITY_SETUP_INSTANCE_ID(input);");
                        sb.AppendLine("UNITY_TRANSFER_INSTANCE_ID(input, output);");
                        sb.AppendLine("float2 sg_blitScale = (_BlitScaleBias.x == 0.0 && _BlitScaleBias.y == 0.0) ? float2(1.0, 1.0) : _BlitScaleBias.xy;");
                        if (procedural)
                        {
                            sb.AppendLine("output.positionCS = GetFullScreenTriangleVertexPosition(input.vertexID);");
                            sb.AppendLine("float2 sg_fsUv = GetFullScreenTriangleTexCoord(input.vertexID);");
                            sb.AppendLine("output.uv0 = float4(sg_fsUv * sg_blitScale + _BlitScaleBias.zw, 0.0, 0.0);");
                        }
                        else
                        {
                            sb.AppendLine("output.positionCS = TransformObjectToHClip(input.positionOS.xyz);");
                            sb.AppendLine("output.uv0 = float4(input.uv0.xy * sg_blitScale + _BlitScaleBias.zw, 0.0, 0.0);");
                        }
                        sb.AppendLine("return output;");
                    }

                    sb.AppendLine("half4 Frag(Varyings input) : SV_Target");
                    using (sb.BlockScope())
                    {
                        sb.AppendLine("UNITY_SETUP_INSTANCE_ID(input);");
                        sb.AppendLine("float4 sg_UV0 = input.uv0;");
                        sb.AppendLine("float4 sg_UV1 = input.uv0;");
                        if (needUv2) sb.AppendLine("float4 sg_UV2 = input.uv0;");
                        if (needUv3) sb.AppendLine("float4 sg_UV3 = input.uv0;");
                        sb.AppendLine("float sg_fsDepth = SampleSceneDepth(input.uv0.xy);");
                        sb.AppendLine("float sg_fsClipZ = sg_fsDepth;");
                        sb.AppendLine("#if !UNITY_REVERSED_Z");
                        sb.AppendLine("sg_fsClipZ = sg_fsDepth * 2.0 - 1.0;");
                        sb.AppendLine("#endif");
                        sb.AppendLine("float4 sg_fsClip = float4(input.uv0.xy * 2.0 - 1.0, sg_fsClipZ, 1.0);");
                        sb.AppendLine("#if UNITY_UV_STARTS_AT_TOP");
                        sb.AppendLine("sg_fsClip.y = -sg_fsClip.y;");
                        sb.AppendLine("#endif");
                        sb.AppendLine("float4 sg_fsHPos = mul(UNITY_MATRIX_I_VP, sg_fsClip);");
                        sb.AppendLine("float3 sg_PositionWS = abs(sg_fsHPos.w) > 1e-7 ? (sg_fsHPos.xyz / sg_fsHPos.w) : float3(0.0, 0.0, 0.0);");
                        sb.AppendLine("float3 sg_PositionOS = sg_PositionWS;");
                        sb.AppendLine("float3 sg_NormalWS = float3(0.0, 0.0, 1.0);");
                        sb.AppendLine("float3 sg_NormalOS = float3(0.0, 0.0, 1.0);");
                        sb.AppendLine("float3 sg_TangentWS = float3(1.0, 0.0, 0.0);");
                        sb.AppendLine("float3 sg_TangentOS = float3(1.0, 0.0, 0.0);");
                        sb.AppendLine("float3 sg_BitangentWS = float3(0.0, 1.0, 0.0);");
                        sb.AppendLine("float3x3 sg_TangentToWorld = float3x3(sg_TangentWS, sg_BitangentWS, sg_NormalWS);");
                        sb.AppendLine("float3 sg_ViewDirWS = (float3)GetWorldSpaceNormalizeViewDir(sg_PositionWS);");
                        sb.AppendLine("float4 sg_VertexColor = float4(1.0, 1.0, 1.0, 1.0);");
                        sb.AppendLine("float4 sg_ScreenPosRaw = float4(input.uv0.xy, sg_fsDepth, 1.0);");
                        sb.AppendLine("float4 sg_ScreenPosNorm = float4(input.uv0.xy, sg_fsDepth, 1.0);");
                        sb.AppendLine("float2 sg_ScaledScreenSize = (_ScaledScreenParams.x > 0.0 && _ScaledScreenParams.y > 0.0) ? _ScaledScreenParams.xy : _ScreenParams.xy;");
                        sb.AppendLine("#if UNITY_UV_STARTS_AT_TOP");
                        sb.AppendLine("float2 sg_PixelPos = float2(input.positionCS.x, (_ProjectionParams.x < 0.0) ? (sg_ScaledScreenSize.y - input.positionCS.y) : input.positionCS.y);");
                        sb.AppendLine("#else");
                        sb.AppendLine("float2 sg_PixelPos = float2(input.positionCS.x, (_ProjectionParams.x > 0.0) ? (sg_ScaledScreenSize.y - input.positionCS.y) : input.positionCS.y);");
                        sb.AppendLine("#endif");
                        sb.AppendLine("float2 sg_NDCPos = sg_PixelPos / sg_ScaledScreenSize;");
                        sb.AppendLine("sg_NDCPos.y = 1.0 - sg_NDCPos.y;");
                        sb.AppendLine("float sg_FogFactor = 1.0;");
                        if (fEval.Ctx.NeedsFrontFace)
                            sb.AppendLine("bool sg_IsFrontFace = true;");

                        for (int i = 0; i < fEval.Ctx.Statements.Count; i++)
                            sb.AppendLine(fEval.Ctx.Statements[i]);

                        sb.AppendLine($"float3 sg_BaseColor = {fEval.BaseColorExpr};");
                        sb.AppendLine($"float sg_Alpha = {fEval.AlphaExpr};");
                        if (target.AlphaClip)
                            sb.AppendLine($"clip(sg_Alpha - ({fEval.AlphaClipThresholdExpr}));");
                        sb.AppendLine("return half4((half3)sg_BaseColor, (half)sg_Alpha);");
                    }
                    sb.AppendLine("ENDHLSL");
                }
            }
        }

        private static void EmitUniversal2DPasses(
            ShaderStringBuilder sb,
            ParsedGraph graph,
            ParsedTarget target,
            EvaluatedVertex vEval,
            EvaluatedSurface fEval,
            bool isSpriteLit,
            bool needUv2,
            bool needUv3,
            string blendCmd,
            string zWrite,
            string cull)
        {
            // Pass 1: Universal2D (CombinedShapeLightShared for SpriteLit / SpriteCustomLit, direct unlit for SpriteUnlit)
            sb.AppendLine("Pass");
            using (sb.BlockScope())
            {
                sb.AppendLine(isSpriteLit ? "Name \"Sprite Lit\"" : "Name \"Sprite Unlit\"");
                sb.AppendLine("Tags { \"LightMode\" = \"Universal2D\" }");
                sb.AppendLine(blendCmd);
                sb.AppendLine(zWrite);
                sb.AppendLine("ZTest LEqual");
                sb.AppendLine(cull);
                sb.AppendLine("HLSLPROGRAM");
                sb.AppendLine("#pragma target 3.5");
                sb.AppendLine("#pragma vertex Vert");
                sb.AppendLine("#pragma fragment Frag");
                sb.AppendLine("#pragma multi_compile_instancing");
                if (isSpriteLit)
                {
                    sb.AppendLine("#pragma multi_compile _ USE_SHAPE_LIGHT_TYPE_0");
                    sb.AppendLine("#pragma multi_compile _ USE_SHAPE_LIGHT_TYPE_1");
                    sb.AppendLine("#pragma multi_compile _ USE_SHAPE_LIGHT_TYPE_2");
                    sb.AppendLine("#pragma multi_compile _ USE_SHAPE_LIGHT_TYPE_3");
                }
                EmitKeywordPragmas(sb, graph, vEval.Ctx, fEval.Ctx);
                if (target.AlphaClip) sb.AppendLine("#define _ALPHATEST_ON 1");

                sb.AppendLine("#include \"Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl\"");
                sb.AppendLine("#include \"Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl\"");
                sb.AppendLine("#ifndef UNITY_MATRIX_I_VP");
                sb.AppendLine("#define UNITY_MATRIX_I_VP unity_MatrixInvVP");
                sb.AppendLine("#endif");
                if (isSpriteLit)
                {
                    sb.AppendLine("#include \"Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/LightingUtility.hlsl\"");
                    sb.AppendLine("#if USE_SHAPE_LIGHT_TYPE_0");
                    sb.AppendLine("SHAPE_LIGHT(0)");
                    sb.AppendLine("#endif");
                    sb.AppendLine("#if USE_SHAPE_LIGHT_TYPE_1");
                    sb.AppendLine("SHAPE_LIGHT(1)");
                    sb.AppendLine("#endif");
                    sb.AppendLine("#if USE_SHAPE_LIGHT_TYPE_2");
                    sb.AppendLine("SHAPE_LIGHT(2)");
                    sb.AppendLine("#endif");
                    sb.AppendLine("#if USE_SHAPE_LIGHT_TYPE_3");
                    sb.AppendLine("SHAPE_LIGHT(3)");
                    sb.AppendLine("#endif");
                    sb.AppendLine("#include \"Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/CombinedShapeLightShared.hlsl\"");
                }
                else
                {
                    sb.AppendLine("#include \"Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/LightingUtility.hlsl\"");
                }
                sb.AppendLine("#include \"Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl\"");
                sb.AppendLine("#include \"Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl\"");
                sb.AppendLine("#include \"Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl\"");
                sb.AppendLine("#ifndef SHADERGRAPH_SAMPLE_SCENE_DEPTH");
                sb.AppendLine("#define SHADERGRAPH_SAMPLE_SCENE_DEPTH(uv) SampleSceneDepth(uv)");
                sb.AppendLine("#endif");
                sb.AppendLine("#ifndef SHADERGRAPH_SAMPLE_SCENE_COLOR");
                sb.AppendLine("#define SHADERGRAPH_SAMPLE_SCENE_COLOR(uv) SampleSceneColor(uv)");
                sb.AppendLine("#endif");
                sb.AppendLine("#ifndef SHADERGRAPH_SAMPLE_SCENE_NORMAL");
                sb.AppendLine("#define SHADERGRAPH_SAMPLE_SCENE_NORMAL(uv) SampleSceneNormals(uv)");
                sb.AppendLine("#endif");
                sb.AppendLine("#include \"Packages/com.unity.shadergraph/ShaderGraphLibrary/Functions.hlsl\"");

                EmitPassUniformsAndHelpers(sb, graph, vEval.Ctx, fEval.Ctx, is2DPass: true);
                EmitCommonAttributesAndVaryings(sb, needUv2, needUv3, is3D: false, vEval.CustomInterpolators);
                EmitUrpVertexBody(sb, vEval, needUv2, needUv3, is3D: false);

                string ffParam = fEval.Ctx.NeedsFrontFace ? ", bool isFrontFace : SV_IsFrontFace" : string.Empty;
                sb.AppendLine($"half4 Frag(Varyings input{ffParam}) : SV_Target");
                using (sb.BlockScope())
                {
                    EmitFragmentStagePreamble(sb, fEval.Ctx, needUv2, needUv3, is3D: false, vEval.CustomInterpolators);
                    sb.AppendLine($"float3 sg_BaseColor = {fEval.BaseColorExpr};");
                    sb.AppendLine($"float sg_Alpha = {fEval.AlphaExpr};");
                    if (!target.DisableTint)
                    {
                        sb.AppendLine("#if !defined(HAVE_VFX_MODIFICATION) && !defined(_DISABLE_COLOR_TINT)");
                        sb.AppendLine("    float4 sg_SpriteTint = sg_VertexColor * _RendererColor;");
                        sb.AppendLine("    sg_BaseColor *= sg_SpriteTint.rgb;");
                        sb.AppendLine("    sg_Alpha *= sg_SpriteTint.a;");
                        sb.AppendLine("#endif");
                    }
                    if (target.AlphaClip)
                        sb.AppendLine($"clip(sg_Alpha - ({fEval.AlphaClipThresholdExpr}));");
                    if (target.BlendMode == 1)
                        sb.AppendLine("sg_BaseColor *= sg_Alpha;");

                    if (isSpriteLit)
                    {
                        sb.AppendLine($"float4 sg_SpriteMask = {fEval.SpriteMaskExpr};");
                        sb.AppendLine("SurfaceData2D surfaceData;");
                        sb.AppendLine("InputData2D inputData;");
                        sb.AppendLine("InitializeSurfaceData((half3)sg_BaseColor, (half)sg_Alpha, (half4)sg_SpriteMask, surfaceData);");
                        sb.AppendLine("InitializeInputData(input.uv0.xy, (half2)sg_NDCPos.xy, inputData);");
                        sb.AppendLine("return CombinedShapeLightShared(surfaceData, inputData);");
                    }
                    else
                    {
                        sb.AppendLine("return half4((half3)sg_BaseColor, (half)sg_Alpha);");
                    }
                }
                sb.AppendLine("ENDHLSL");
            }

            // Pass 2 (for SpriteLit): NormalsRendering
            if (isSpriteLit)
            {
                sb.AppendLine("Pass");
                using (sb.BlockScope())
                {
                    sb.AppendLine("Name \"Sprite Normal\"");
                    sb.AppendLine("Tags { \"LightMode\" = \"NormalsRendering\" }");
                    sb.AppendLine(blendCmd);
                    sb.AppendLine(zWrite);
                    sb.AppendLine("ZTest LEqual");
                    sb.AppendLine(cull);
                    sb.AppendLine("HLSLPROGRAM");
                    sb.AppendLine("#pragma target 3.5");
                    sb.AppendLine("#pragma vertex Vert");
                    sb.AppendLine("#pragma fragment Frag");
                    sb.AppendLine("#pragma multi_compile_instancing");
                    EmitKeywordPragmas(sb, graph, vEval.Ctx, fEval.Ctx);
                    sb.AppendLine("#include \"Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl\"");
                    sb.AppendLine("#include \"Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl\"");
                sb.AppendLine("#ifndef UNITY_MATRIX_I_VP");
                sb.AppendLine("#define UNITY_MATRIX_I_VP unity_MatrixInvVP");
                sb.AppendLine("#endif");
                    sb.AppendLine("#include \"Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/NormalsRenderingShared.hlsl\"");
                    sb.AppendLine("#include \"Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/LightingUtility.hlsl\"");
                    sb.AppendLine("#include \"Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl\"");
                    sb.AppendLine("#include \"Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl\"");
                    sb.AppendLine("#include \"Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl\"");
                    sb.AppendLine("#ifndef SHADERGRAPH_SAMPLE_SCENE_DEPTH");
                    sb.AppendLine("#define SHADERGRAPH_SAMPLE_SCENE_DEPTH(uv) SampleSceneDepth(uv)");
                    sb.AppendLine("#endif");
                    sb.AppendLine("#ifndef SHADERGRAPH_SAMPLE_SCENE_COLOR");
                    sb.AppendLine("#define SHADERGRAPH_SAMPLE_SCENE_COLOR(uv) SampleSceneColor(uv)");
                    sb.AppendLine("#endif");
                    sb.AppendLine("#ifndef SHADERGRAPH_SAMPLE_SCENE_NORMAL");
                    sb.AppendLine("#define SHADERGRAPH_SAMPLE_SCENE_NORMAL(uv) SampleSceneNormals(uv)");
                    sb.AppendLine("#endif");
                    sb.AppendLine("#include \"Packages/com.unity.shadergraph/ShaderGraphLibrary/Functions.hlsl\"");

                    EmitPassUniformsAndHelpers(sb, graph, vEval.Ctx, fEval.Ctx, is2DPass: true);
                    EmitCommonAttributesAndVaryings(sb, needUv2, needUv3, is3D: false, vEval.CustomInterpolators);
                    EmitUrpVertexBody(sb, vEval, needUv2, needUv3, is3D: false);

                    string ffParam = fEval.Ctx.NeedsFrontFace ? ", bool isFrontFace : SV_IsFrontFace" : string.Empty;
                    sb.AppendLine($"half4 Frag(Varyings input{ffParam}) : SV_Target");
                    using (sb.BlockScope())
                    {
                        EmitFragmentStagePreamble(sb, fEval.Ctx, needUv2, needUv3, is3D: false, vEval.CustomInterpolators);
                        sb.AppendLine($"float3 sg_BaseColor = {fEval.BaseColorExpr};");
                        sb.AppendLine($"float sg_Alpha = {fEval.AlphaExpr};");
                        if (!target.DisableTint)
                        {
                            sb.AppendLine("#if !defined(HAVE_VFX_MODIFICATION) && !defined(_DISABLE_COLOR_TINT)");
                            sb.AppendLine("    float4 sg_SpriteTint = sg_VertexColor * _RendererColor;");
                            sb.AppendLine("    sg_BaseColor *= sg_SpriteTint.rgb;");
                            sb.AppendLine("    sg_Alpha *= sg_SpriteTint.a;");
                            sb.AppendLine("#endif");
                        }
                        if (target.AlphaClip)
                            sb.AppendLine($"clip(sg_Alpha - ({fEval.AlphaClipThresholdExpr}));");
                        string ntsExpr = fEval.HasNormalBlock && fEval.NormalSpace == 0 ? fEval.NormalExpr : "float3(0.0, 0.0, 1.0)";
                        sb.AppendLine($"half3 nTS = (half3)({ntsExpr});");
                        sb.AppendLine("return NormalsRenderingShared(half4((half3)sg_BaseColor, (half)sg_Alpha), nTS, (half3)sg_TangentWS, (half3)sg_BitangentWS, (half3)sg_NormalWS);");
                    }
                    sb.AppendLine("ENDHLSL");
                }
            }

            // Pass 3: UniversalForward fallback
            sb.AppendLine("Pass");
            using (sb.BlockScope())
            {
                sb.AppendLine("Name \"Sprite Forward\"");
                sb.AppendLine("Tags { \"LightMode\" = \"UniversalForward\" }");
                sb.AppendLine(blendCmd);
                sb.AppendLine(zWrite);
                sb.AppendLine("ZTest LEqual");
                sb.AppendLine(cull);
                sb.AppendLine("HLSLPROGRAM");
                sb.AppendLine("#pragma target 3.5");
                sb.AppendLine("#pragma vertex Vert");
                sb.AppendLine("#pragma fragment Frag");
                sb.AppendLine("#pragma multi_compile_instancing");
                EmitKeywordPragmas(sb, graph, vEval.Ctx, fEval.Ctx);
                sb.AppendLine("#include \"Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl\"");
                sb.AppendLine("#include \"Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl\"");
                sb.AppendLine("#ifndef UNITY_MATRIX_I_VP");
                sb.AppendLine("#define UNITY_MATRIX_I_VP unity_MatrixInvVP");
                sb.AppendLine("#endif");
                sb.AppendLine("#include \"Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/LightingUtility.hlsl\"");
                sb.AppendLine("#include \"Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl\"");
                sb.AppendLine("#include \"Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl\"");
                sb.AppendLine("#include \"Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl\"");
                sb.AppendLine("#ifndef SHADERGRAPH_SAMPLE_SCENE_DEPTH");
                sb.AppendLine("#define SHADERGRAPH_SAMPLE_SCENE_DEPTH(uv) SampleSceneDepth(uv)");
                sb.AppendLine("#endif");
                sb.AppendLine("#ifndef SHADERGRAPH_SAMPLE_SCENE_COLOR");
                sb.AppendLine("#define SHADERGRAPH_SAMPLE_SCENE_COLOR(uv) SampleSceneColor(uv)");
                sb.AppendLine("#endif");
                sb.AppendLine("#ifndef SHADERGRAPH_SAMPLE_SCENE_NORMAL");
                sb.AppendLine("#define SHADERGRAPH_SAMPLE_SCENE_NORMAL(uv) SampleSceneNormals(uv)");
                sb.AppendLine("#endif");
                sb.AppendLine("#include \"Packages/com.unity.shadergraph/ShaderGraphLibrary/Functions.hlsl\"");

                EmitPassUniformsAndHelpers(sb, graph, vEval.Ctx, fEval.Ctx, is2DPass: true);
                EmitCommonAttributesAndVaryings(sb, needUv2, needUv3, is3D: false, vEval.CustomInterpolators);
                EmitUrpVertexBody(sb, vEval, needUv2, needUv3, is3D: false);

                string ffParam = fEval.Ctx.NeedsFrontFace ? ", bool isFrontFace : SV_IsFrontFace" : string.Empty;
                sb.AppendLine($"half4 Frag(Varyings input{ffParam}) : SV_Target");
                using (sb.BlockScope())
                {
                    EmitFragmentStagePreamble(sb, fEval.Ctx, needUv2, needUv3, is3D: false, vEval.CustomInterpolators);
                    sb.AppendLine($"float3 sg_BaseColor = {fEval.BaseColorExpr};");
                    sb.AppendLine($"float sg_Alpha = {fEval.AlphaExpr};");
                    if (!target.DisableTint)
                    {
                        sb.AppendLine("#if !defined(HAVE_VFX_MODIFICATION) && !defined(_DISABLE_COLOR_TINT)");
                        sb.AppendLine("    float4 sg_SpriteTint = sg_VertexColor * _RendererColor;");
                        sb.AppendLine("    sg_BaseColor *= sg_SpriteTint.rgb;");
                        sb.AppendLine("    sg_Alpha *= sg_SpriteTint.a;");
                        sb.AppendLine("#endif");
                    }
                    if (target.AlphaClip)
                        sb.AppendLine($"clip(sg_Alpha - ({fEval.AlphaClipThresholdExpr}));");
                    if (target.BlendMode == 1)
                        sb.AppendLine("sg_BaseColor *= sg_Alpha;");
                    sb.AppendLine("return half4((half3)sg_BaseColor, (half)sg_Alpha);");
                }
                sb.AppendLine("ENDHLSL");
            }
        }

        private static void EmitBuildLitSurfaceAndInput(ShaderStringBuilder sb, ParsedTarget target, EvaluatedSurface fEval)
        {
            sb.AppendLine($"float3 sg_BaseColor = {fEval.BaseColorExpr};");
            sb.AppendLine($"float sg_Alpha = {fEval.AlphaExpr};");
            if (target.AlphaClip)
            {
                sb.AppendLine($"clip(sg_Alpha - ({fEval.AlphaClipThresholdExpr}));");
            }
            else if (target.AllowMaterialOverride)
            {
                sb.AppendLine("#if defined(_ALPHATEST_ON)");
                sb.AppendLine($"    clip(sg_Alpha - ({fEval.AlphaClipThresholdExpr}));");
                sb.AppendLine("#endif");
            }

            sb.AppendLine("SurfaceData surfaceData = (SurfaceData)0;");
            sb.AppendLine("surfaceData.albedo = (half3)sg_BaseColor;");
            sb.AppendLine($"surfaceData.specular = (half3)({fEval.SpecularExpr});");
            sb.AppendLine($"surfaceData.metallic = (half)saturate({fEval.MetallicExpr});");
            sb.AppendLine($"surfaceData.smoothness = (half)saturate({fEval.SmoothnessExpr});");
            sb.AppendLine($"surfaceData.normalTS = (half3)({(fEval.HasNormalBlock && fEval.NormalSpace == 0 ? fEval.NormalExpr : "float3(0.0, 0.0, 1.0)")});");
            sb.AppendLine($"surfaceData.emission = (half3)({fEval.EmissionExpr});");
            sb.AppendLine($"surfaceData.occlusion = (half)saturate({fEval.OcclusionExpr});");
            sb.AppendLine($"surfaceData.alpha = (half){(target.SurfaceType == 1 || target.AllowMaterialOverride ? "sg_Alpha" : "1.0")};");
            sb.AppendLine($"surfaceData.clearCoatMask = (half)saturate({fEval.CoatMaskExpr});");
            sb.AppendLine($"surfaceData.clearCoatSmoothness = (half)saturate({fEval.CoatSmoothnessExpr});");

            sb.AppendLine("half3x3 tbn = half3x3((half3)sg_TangentWS, (half3)sg_BitangentWS, (half3)sg_NormalWS);");
            if (fEval.HasNormalBlock)
            {
                if (fEval.NormalSpace == 0)
                    sb.AppendLine("half3 nWS = NormalizeNormalPerPixel((half3)SafeNormalize(mul(surfaceData.normalTS, tbn)));");
                else if (fEval.NormalSpace == 1)
                    sb.AppendLine($"half3 nWS = NormalizeNormalPerPixel((half3)TransformObjectToWorldNormal({fEval.NormalExpr}));");
                else
                    sb.AppendLine($"half3 nWS = NormalizeNormalPerPixel((half3)SafeNormalize({fEval.NormalExpr}));");
            }
            else
            {
                sb.AppendLine("half3 nWS = NormalizeNormalPerPixel((half3)sg_NormalWS);");
            }

            sb.AppendLine("InputData inputData = (InputData)0;");
            sb.AppendLine("inputData.positionWS = sg_PositionWS;");
            sb.AppendLine("inputData.positionCS = input.positionCS;");
            sb.AppendLine("inputData.normalWS = nWS;");
            sb.AppendLine("inputData.viewDirectionWS = (half3)sg_ViewDirWS;");
            sb.AppendLine("#if defined(_MAIN_LIGHT_SHADOWS_CASCADE) || defined(_MAIN_LIGHT_SHADOWS_SCREEN)");
            sb.AppendLine("    inputData.shadowCoord = TransformWorldToShadowCoord(sg_PositionWS);");
            sb.AppendLine("#else");
            sb.AppendLine("    inputData.shadowCoord = input.shadowCoord;");
            sb.AppendLine("#endif");
            sb.AppendLine("inputData.fogCoord = (half)input.fogCoord;");
            sb.AppendLine("inputData.vertexLighting = half3(0.0h, 0.0h, 0.0h);");
            sb.AppendLine("#if defined(LIGHTMAP_ON)");
            sb.AppendLine("    inputData.bakedGI = SampleLightmap(input.uv1.xy * unity_LightmapST.xy + unity_LightmapST.zw, nWS);");
            sb.AppendLine("#elif defined(PROBE_VOLUMES_L1) || defined(PROBE_VOLUMES_L2)");
            sb.AppendLine("    #if defined(UNBOUND_URP_LIGHTING_INCLUDED)");
            sb.AppendLine("        inputData.bakedGI = half3(0.0h, 0.0h, 0.0h);");
            sb.AppendLine("    #else");
            sb.AppendLine("        float3 sg_ApvGI = float3(0.0, 0.0, 0.0);");
            sb.AppendLine("        EvaluateAdaptiveProbeVolume(sg_PositionWS, (float3)nWS, (float3)sg_ViewDirWS, input.positionCS.xy, sg_ApvGI);");
            sb.AppendLine("        inputData.bakedGI = (half3)sg_ApvGI;");
            sb.AppendLine("    #endif");
            sb.AppendLine("#else");
            sb.AppendLine("    inputData.bakedGI = SampleSH(nWS);");
            sb.AppendLine("#endif");
            sb.AppendLine("inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);");
            sb.AppendLine("inputData.shadowMask = half4(1.0h, 1.0h, 1.0h, 1.0h);");
            sb.AppendLine("inputData.tangentToWorld = tbn;");
        }

        private static void EmitUniversal3DPasses(
            ShaderStringBuilder sb,
            ParsedGraph graph,
            ParsedTarget target,
            EvaluatedVertex vEval,
            EvaluatedVertex vPrevEval,
            EvaluatedSurface fEval,
            EvaluatedSurface fAlphaEval,
            bool isLit,
            bool needUv2,
            bool needUv3,
            string blendCmd,
            string zWrite,
            string cull)
        {
            // Pass 1: UniversalForward (Lit, which also emits UniversalGBuffer when opaque)
            //         or UniversalForwardOnly (Unlit / non-GBuffer, so URP Deferred ForwardOnly pass draws it!)
            bool hasGBufferPass = isLit && target.SurfaceType != 1;
            sb.AppendLine("Pass");
            using (sb.BlockScope())
            {
                sb.AppendLine("Name \"Universal Forward\"");
                sb.AppendLine(hasGBufferPass
                    ? "Tags { \"LightMode\" = \"UniversalForward\" }"
                    : "Tags { \"LightMode\" = \"UniversalForwardOnly\" }");
                sb.AppendLine(blendCmd);
                sb.AppendLine(zWrite);
                sb.AppendLine(cull);
                sb.AppendLine("HLSLPROGRAM");
                sb.AppendLine("#pragma target 4.5");
                sb.AppendLine("#pragma vertex Vert");
                sb.AppendLine("#pragma fragment Frag");
                sb.AppendLine("#pragma multi_compile_instancing");
                sb.AppendLine("#pragma multi_compile_fog");
                if (isLit)
                {
                    sb.AppendLine("#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN");
                    sb.AppendLine("#pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS");
                    sb.AppendLine("#pragma multi_compile _ _FORWARD_PLUS");
                    sb.AppendLine("#pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS");
                    sb.AppendLine("#pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING");
                    sb.AppendLine("#pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION");
                    sb.AppendLine("#pragma multi_compile_fragment _ _SHADOWS_SOFT");
                    sb.AppendLine("#pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION");
                    sb.AppendLine("#pragma multi_compile _ LIGHTMAP_SHADOW_MIXING");
                    sb.AppendLine("#pragma multi_compile _ SHADOWS_SHADOWMASK");
                    sb.AppendLine("#pragma multi_compile _ DIRLIGHTMAP_COMBINED");
                    sb.AppendLine("#pragma multi_compile _ LIGHTMAP_ON");
                    sb.AppendLine("#pragma multi_compile _ PROBE_VOLUMES_L1 PROBE_VOLUMES_L2");
                    sb.AppendLine("#pragma multi_compile _ USE_LEGACY_LIGHTMAPS");
                    sb.AppendLine("#ifndef HAVE_VFX_MODIFICATION");
                    sb.AppendLine("#pragma multi_compile _ DOTS_INSTANCING_ON");
                    sb.AppendLine("#endif");
                    if (target.WorkflowMode == 0) sb.AppendLine("#define _SPECULAR_SETUP 1");
                    if (!target.ReceiveShadows) sb.AppendLine("#define _RECEIVE_SHADOWS_OFF 1");
                }
                else
                {
                    sb.AppendLine("#pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION");
                    sb.AppendLine("#pragma multi_compile _ LIGHTMAP_ON");
                    sb.AppendLine("#pragma multi_compile _ DIRLIGHTMAP_COMBINED");
                    sb.AppendLine("#pragma multi_compile _ DYNAMICLIGHTMAP_ON");
                    sb.AppendLine("#pragma multi_compile _ LIGHTMAP_SHADOW_MIXING");
                    sb.AppendLine("#pragma multi_compile_fragment _ _DBUFFER_MRT1 _DBUFFER_MRT2 _DBUFFER_MRT3");
                    sb.AppendLine("#pragma multi_compile_fragment _ DEBUG_DISPLAY");
                    sb.AppendLine("#ifndef HAVE_VFX_MODIFICATION");
                    sb.AppendLine("#pragma multi_compile _ DOTS_INSTANCING_ON");
                    sb.AppendLine("#endif");
                }
                if (target.AlphaClip) sb.AppendLine("#define _ALPHATEST_ON 1");
                else if (target.AllowMaterialOverride) sb.AppendLine("#pragma shader_feature_local _ _ALPHATEST_ON");
                if (target.AllowMaterialOverride)
                    sb.AppendLine("#pragma shader_feature_local_fragment _ _SURFACE_TYPE_TRANSPARENT");
                if (target.SupportsLODCrossFade)
                    sb.AppendLine("#pragma multi_compile _ LOD_FADE_CROSSFADE");
                EmitKeywordPragmas(sb, graph, vEval.Ctx, fEval.Ctx);

                EmitUrpSceneIncludes(sb, includeLighting: true, includeGBuffer: false, includeShadows: true, includeLodCrossFade: target.SupportsLODCrossFade);
                EmitPassUniformsAndHelpers(sb, graph, vEval.Ctx, fEval.Ctx, is2DPass: false);
                EmitCommonAttributesAndVaryings(sb, needUv2, needUv3, is3D: true, vEval.CustomInterpolators);
                EmitUrpVertexBody(sb, vEval, needUv2, needUv3, is3D: true);

                string ffParam = fEval.Ctx.NeedsFrontFace ? ", bool isFrontFace : SV_IsFrontFace" : string.Empty;
                sb.AppendLine($"half4 Frag(Varyings input{ffParam}) : SV_Target");
                using (sb.BlockScope())
                {
                    EmitFragmentStagePreamble(sb, fEval.Ctx, needUv2, needUv3, is3D: true, vEval.CustomInterpolators);
                    if (target.SupportsLODCrossFade)
                    {
                        sb.AppendLine("#ifdef LOD_FADE_CROSSFADE");
                        sb.AppendLine("    LODFadeCrossFade(input.positionCS);");
                        sb.AppendLine("#endif");
                    }
                    if (isLit)
                    {
                        EmitBuildLitSurfaceAndInput(sb, target, fEval);
                        sb.AppendLine("half4 color = UniversalFragmentPBR(inputData, surfaceData);");
                        sb.AppendLine("color.rgb = MixFog(color.rgb, inputData.fogCoord);");
                        if (target.SurfaceType != 1 && !target.AllowMaterialOverride)
                            sb.AppendLine("color.a = 1.0h;");
                        sb.AppendLine("return color;");
                    }
                    else
                    {
                        sb.AppendLine($"float3 sg_BaseColor = {fEval.BaseColorExpr};");
                        sb.AppendLine($"float sg_Alpha = {fEval.AlphaExpr};");
                        if (target.AlphaClip)
                            sb.AppendLine($"clip(sg_Alpha - ({fEval.AlphaClipThresholdExpr}));");
                        else if (target.AllowMaterialOverride)
                        {
                            sb.AppendLine("#if defined(_ALPHATEST_ON)");
                            sb.AppendLine($"    clip(sg_Alpha - ({fEval.AlphaClipThresholdExpr}));");
                            sb.AppendLine("#endif");
                        }
                        if (target.SurfaceType != 1 || target.AllowMaterialOverride)
                        {
                            sb.AppendLine("#if defined(_SCREEN_SPACE_OCCLUSION) && !defined(_SURFACE_TYPE_TRANSPARENT)");
                            sb.AppendLine("    AmbientOcclusionFactor sg_aoFactor = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(input.positionCS));");
                            sb.AppendLine("    sg_BaseColor *= sg_aoFactor.directAmbientOcclusion;");
                            sb.AppendLine("#endif");
                        }
                        sb.AppendLine("half3 col = MixFog((half3)sg_BaseColor, (half)input.fogCoord);");
                        sb.AppendLine($"return half4(col, (half){(target.SurfaceType == 1 || target.AllowMaterialOverride ? "sg_Alpha" : "1.0")});");
                    }
                }
                sb.AppendLine("ENDHLSL");
            }

            // Pass 2: UniversalGBuffer (for Opaque / AlphaTest 3D Lit)
            if (isLit && target.SurfaceType != 1)
            {
                sb.AppendLine("Pass");
                using (sb.BlockScope())
                {
                    sb.AppendLine("Name \"GBuffer\"");
                    sb.AppendLine("Tags { \"LightMode\" = \"UniversalGBuffer\" }");
                    sb.AppendLine(zWrite);
                    sb.AppendLine("ZTest LEqual");
                    sb.AppendLine(cull);
                    sb.AppendLine("HLSLPROGRAM");
                    sb.AppendLine("#pragma target 4.5");
                    sb.AppendLine("#pragma vertex Vert");
                    sb.AppendLine("#pragma fragment Frag");
                    sb.AppendLine("#pragma multi_compile_instancing");
                    sb.AppendLine("#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN");
                    sb.AppendLine("#pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING");
                    sb.AppendLine("#pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION");
                    sb.AppendLine("#pragma multi_compile_fragment _ _SHADOWS_SOFT");
                    sb.AppendLine("#pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION");
                    sb.AppendLine("#pragma multi_compile _ LIGHTMAP_SHADOW_MIXING");
                    sb.AppendLine("#pragma multi_compile _ SHADOWS_SHADOWMASK");
                    sb.AppendLine("#pragma multi_compile _ DIRLIGHTMAP_COMBINED");
                    sb.AppendLine("#pragma multi_compile _ LIGHTMAP_ON");
                    sb.AppendLine("#pragma multi_compile _ PROBE_VOLUMES_L1 PROBE_VOLUMES_L2");
                    sb.AppendLine("#pragma multi_compile _ USE_LEGACY_LIGHTMAPS");
                    sb.AppendLine("#pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT");
                    sb.AppendLine("#pragma multi_compile_fragment _ _RENDER_PASS_ENABLED");
                    sb.AppendLine("#ifndef HAVE_VFX_MODIFICATION");
                    sb.AppendLine("#pragma multi_compile _ DOTS_INSTANCING_ON");
                    sb.AppendLine("#endif");
                    if (target.WorkflowMode == 0) sb.AppendLine("#define _SPECULAR_SETUP 1");
                    if (target.AlphaClip) sb.AppendLine("#define _ALPHATEST_ON 1");
                    else if (target.AllowMaterialOverride) sb.AppendLine("#pragma shader_feature_local _ _ALPHATEST_ON");
                    if (target.SupportsLODCrossFade)
                        sb.AppendLine("#pragma multi_compile _ LOD_FADE_CROSSFADE");
                    EmitKeywordPragmas(sb, graph, vEval.Ctx, fEval.Ctx);

                    EmitUrpSceneIncludes(sb, includeLighting: true, includeGBuffer: true, includeShadows: true, includeLodCrossFade: target.SupportsLODCrossFade);
                    EmitPassUniformsAndHelpers(sb, graph, vEval.Ctx, fEval.Ctx, is2DPass: false);
                    EmitCommonAttributesAndVaryings(sb, needUv2, needUv3, is3D: true, vEval.CustomInterpolators);
                    EmitUrpVertexBody(sb, vEval, needUv2, needUv3, is3D: true);

                    string ffParam = fEval.Ctx.NeedsFrontFace ? ", bool isFrontFace : SV_IsFrontFace" : string.Empty;
                    sb.AppendLine($"FragmentOutput Frag(Varyings input{ffParam})");
                    using (sb.BlockScope())
                    {
                        EmitFragmentStagePreamble(sb, fEval.Ctx, needUv2, needUv3, is3D: true, vEval.CustomInterpolators);
                        if (target.SupportsLODCrossFade)
                        {
                            sb.AppendLine("#ifdef LOD_FADE_CROSSFADE");
                            sb.AppendLine("    LODFadeCrossFade(input.positionCS);");
                            sb.AppendLine("#endif");
                        }
                        EmitBuildLitSurfaceAndInput(sb, target, fEval);
                        sb.AppendLine("#if defined(UNBOUND_URP_GBUFFER_INCLUDED)");
                        sb.AppendLine("return UniversalFragmentGBuffer(inputData, surfaceData);");
                        sb.AppendLine("#else");
                        sb.AppendLine("BRDFData sg_brdfData;");
                        sb.AppendLine("InitializeBRDFData(surfaceData, sg_brdfData);");
                        sb.AppendLine("half3 sg_gi = GlobalIllumination(sg_brdfData, inputData.bakedGI, surfaceData.occlusion, inputData.positionWS, inputData.normalWS, inputData.viewDirectionWS) + surfaceData.emission;");
                        sb.AppendLine("return BRDFDataToGbuffer(sg_brdfData, inputData, half3(surfaceData.smoothness, 0.0h, 0.0h), sg_gi, surfaceData.occlusion);");
                        sb.AppendLine("#endif");
                    }
                    sb.AppendLine("ENDHLSL");
                }
            }

            // Pass 3: ShadowCaster
            if (target.CastShadows && target.SubTargetKind != SubTargetKind.Fullscreen && target.SubTargetKind != SubTargetKind.Canvas)
            {
                var scFrag = fAlphaEval;
                bool scUv2 = vEval.Ctx.NeedsUv2 || (scFrag != null && scFrag.Ctx.NeedsUv2);
                bool scUv3 = vEval.Ctx.NeedsUv3 || (scFrag != null && scFrag.Ctx.NeedsUv3);

                sb.AppendLine("Pass");
                using (sb.BlockScope())
                {
                    sb.AppendLine("Name \"ShadowCaster\"");
                    sb.AppendLine("Tags { \"LightMode\" = \"ShadowCaster\" }");
                    sb.AppendLine("ZWrite On");
                    sb.AppendLine("ZTest LEqual");
                    sb.AppendLine("ColorMask 0");
                    sb.AppendLine(cull);
                    sb.AppendLine("HLSLPROGRAM");
                    sb.AppendLine("#pragma target 4.5");
                    sb.AppendLine("#pragma vertex Vert");
                    sb.AppendLine("#pragma fragment Frag");
                    sb.AppendLine("#pragma multi_compile_instancing");
                    sb.AppendLine("#ifndef HAVE_VFX_MODIFICATION");
                    sb.AppendLine("#pragma multi_compile _ DOTS_INSTANCING_ON");
                    sb.AppendLine("#endif");
                    sb.AppendLine("#pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW");
                    if (target.AlphaClip) sb.AppendLine("#define _ALPHATEST_ON 1");
                    else if (target.AllowMaterialOverride) sb.AppendLine("#pragma shader_feature_local _ _ALPHATEST_ON");
                    if (target.SupportsLODCrossFade)
                        sb.AppendLine("#pragma multi_compile _ LOD_FADE_CROSSFADE");
                    EmitKeywordPragmas(sb, graph, vEval.Ctx, scFrag?.Ctx);

                    EmitUrpSceneIncludes(sb, includeLighting: true, includeGBuffer: false, includeShadows: true, includeLodCrossFade: target.SupportsLODCrossFade);
                    sb.AppendLine("#if !defined(UNBOUND_URP_SHADOWS_INCLUDED)");
                    sb.AppendLine("float3 _LightDirection;");
                    sb.AppendLine("float4 _LightPosition;");
                    sb.AppendLine("#endif");
                    EmitPassUniformsAndHelpers(sb, graph, vEval.Ctx, scFrag?.Ctx, is2DPass: false);
                    EmitCommonAttributesAndVaryings(sb, scUv2, scUv3, is3D: true, vEval.CustomInterpolators);
                    EmitUrpVertexBody(sb, vEval, scUv2, scUv3, is3D: true, shadowCaster: true);

                    string ffParam = scFrag != null && scFrag.Ctx.NeedsFrontFace ? ", bool isFrontFace : SV_IsFrontFace" : string.Empty;
                    sb.AppendLine($"half4 Frag(Varyings input{ffParam}) : SV_Target");
                    using (sb.BlockScope())
                    {
                        sb.AppendLine("UNITY_SETUP_INSTANCE_ID(input);");
                        if (target.SupportsLODCrossFade)
                        {
                            sb.AppendLine("#ifdef LOD_FADE_CROSSFADE");
                            sb.AppendLine("    LODFadeCrossFade(input.positionCS);");
                            sb.AppendLine("#endif");
                        }
                        if (target.AlphaClip && scFrag != null)
                        {
                            using (sb.BlockScope())
                            {
                                EmitFragmentStagePreamble(sb, scFrag.Ctx, scUv2, scUv3, is3D: true, vEval.CustomInterpolators);
                                sb.AppendLine($"clip(({scFrag.AlphaExpr}) - ({scFrag.AlphaClipThresholdExpr}));");
                            }
                        }
                        else if (target.AllowMaterialOverride && scFrag != null)
                        {
                            sb.AppendLine("#if defined(_ALPHATEST_ON)");
                            using (sb.BlockScope())
                            {
                                EmitFragmentStagePreamble(sb, scFrag.Ctx, scUv2, scUv3, is3D: true, vEval.CustomInterpolators);
                                sb.AppendLine($"clip(({scFrag.AlphaExpr}) - ({scFrag.AlphaClipThresholdExpr}));");
                            }
                            sb.AppendLine("#endif");
                        }
                        sb.AppendLine("return half4(0.0h, 0.0h, 0.0h, 1.0h);");
                    }
                    sb.AppendLine("ENDHLSL");
                }
            }

            // Pass 4: DepthOnly
            if (target.SurfaceType != 1 || target.ZWriteControl == 1)
            {
                var doFrag = fAlphaEval;
                bool doUv2 = vEval.Ctx.NeedsUv2 || (doFrag != null && doFrag.Ctx.NeedsUv2);
                bool doUv3 = vEval.Ctx.NeedsUv3 || (doFrag != null && doFrag.Ctx.NeedsUv3);

                sb.AppendLine("Pass");
                using (sb.BlockScope())
                {
                    sb.AppendLine("Name \"DepthOnly\"");
                    sb.AppendLine("Tags { \"LightMode\" = \"DepthOnly\" }");
                    sb.AppendLine("ZWrite On");
                    sb.AppendLine("ColorMask 0");
                    sb.AppendLine(cull);
                    sb.AppendLine("HLSLPROGRAM");
                    sb.AppendLine("#pragma target 4.5");
                    sb.AppendLine("#pragma vertex Vert");
                    sb.AppendLine("#pragma fragment Frag");
                    sb.AppendLine("#pragma multi_compile_instancing");
                    sb.AppendLine("#ifndef HAVE_VFX_MODIFICATION");
                    sb.AppendLine("#pragma multi_compile _ DOTS_INSTANCING_ON");
                    sb.AppendLine("#endif");
                    if (target.AlphaClip) sb.AppendLine("#define _ALPHATEST_ON 1");
                    else if (target.AllowMaterialOverride) sb.AppendLine("#pragma shader_feature_local _ _ALPHATEST_ON");
                    if (target.SupportsLODCrossFade)
                        sb.AppendLine("#pragma multi_compile _ LOD_FADE_CROSSFADE");
                    EmitKeywordPragmas(sb, graph, vEval.Ctx, doFrag?.Ctx);

                    EmitUrpSceneIncludes(sb, includeLighting: true, includeGBuffer: false, includeShadows: true, includeLodCrossFade: target.SupportsLODCrossFade);
                    EmitPassUniformsAndHelpers(sb, graph, vEval.Ctx, doFrag?.Ctx, is2DPass: false);
                    EmitCommonAttributesAndVaryings(sb, doUv2, doUv3, is3D: true, vEval.CustomInterpolators);
                    EmitUrpVertexBody(sb, vEval, doUv2, doUv3, is3D: true);

                    string ffParam = doFrag != null && doFrag.Ctx.NeedsFrontFace ? ", bool isFrontFace : SV_IsFrontFace" : string.Empty;
                    sb.AppendLine($"half4 Frag(Varyings input{ffParam}) : SV_Target");
                    using (sb.BlockScope())
                    {
                        sb.AppendLine("UNITY_SETUP_INSTANCE_ID(input);");
                        if (target.SupportsLODCrossFade)
                        {
                            sb.AppendLine("#ifdef LOD_FADE_CROSSFADE");
                            sb.AppendLine("    LODFadeCrossFade(input.positionCS);");
                            sb.AppendLine("#endif");
                        }
                        if (target.AlphaClip && doFrag != null)
                        {
                            using (sb.BlockScope())
                            {
                                EmitFragmentStagePreamble(sb, doFrag.Ctx, doUv2, doUv3, is3D: true, vEval.CustomInterpolators);
                                sb.AppendLine($"clip(({doFrag.AlphaExpr}) - ({doFrag.AlphaClipThresholdExpr}));");
                            }
                        }
                        else if (target.AllowMaterialOverride && doFrag != null)
                        {
                            sb.AppendLine("#if defined(_ALPHATEST_ON)");
                            using (sb.BlockScope())
                            {
                                EmitFragmentStagePreamble(sb, doFrag.Ctx, doUv2, doUv3, is3D: true, vEval.CustomInterpolators);
                                sb.AppendLine($"clip(({doFrag.AlphaExpr}) - ({doFrag.AlphaClipThresholdExpr}));");
                            }
                            sb.AppendLine("#endif");
                        }
                        sb.AppendLine("return half4(0.0h, 0.0h, 0.0h, 1.0h);");
                    }
                    sb.AppendLine("ENDHLSL");
                }
            }

            // Pass 5: DepthNormals
            if (target.SurfaceType != 1)
            {
                sb.AppendLine("Pass");
                using (sb.BlockScope())
                {
                    sb.AppendLine("Name \"DepthNormals\"");
                    sb.AppendLine("Tags { \"LightMode\" = \"DepthNormals\" }");
                    sb.AppendLine("ZWrite On");
                    sb.AppendLine(cull);
                    sb.AppendLine("HLSLPROGRAM");
                    sb.AppendLine("#pragma target 4.5");
                    sb.AppendLine("#pragma vertex Vert");
                    sb.AppendLine("#pragma fragment Frag");
                    sb.AppendLine("#pragma multi_compile_instancing");
                    sb.AppendLine("#pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT");
                    sb.AppendLine("#ifndef HAVE_VFX_MODIFICATION");
                    sb.AppendLine("#pragma multi_compile _ DOTS_INSTANCING_ON");
                    sb.AppendLine("#endif");
                    if (target.AlphaClip) sb.AppendLine("#define _ALPHATEST_ON 1");
                    else if (target.AllowMaterialOverride) sb.AppendLine("#pragma shader_feature_local _ _ALPHATEST_ON");
                    if (target.SupportsLODCrossFade)
                        sb.AppendLine("#pragma multi_compile _ LOD_FADE_CROSSFADE");
                    EmitKeywordPragmas(sb, graph, vEval.Ctx, fEval.Ctx);

                    EmitUrpSceneIncludes(sb, includeLighting: true, includeGBuffer: false, includeShadows: true, includeLodCrossFade: target.SupportsLODCrossFade);
                    EmitPassUniformsAndHelpers(sb, graph, vEval.Ctx, fEval.Ctx, is2DPass: false);
                    EmitCommonAttributesAndVaryings(sb, needUv2, needUv3, is3D: true, vEval.CustomInterpolators);
                    EmitUrpVertexBody(sb, vEval, needUv2, needUv3, is3D: true);

                    string ffParam = fEval.Ctx.NeedsFrontFace ? ", bool isFrontFace : SV_IsFrontFace" : string.Empty;
                    sb.AppendLine($"half4 Frag(Varyings input{ffParam}) : SV_Target");
                    using (sb.BlockScope())
                    {
                        EmitFragmentStagePreamble(sb, fEval.Ctx, needUv2, needUv3, is3D: true, vEval.CustomInterpolators);
                        if (target.SupportsLODCrossFade)
                        {
                            sb.AppendLine("#ifdef LOD_FADE_CROSSFADE");
                            sb.AppendLine("    LODFadeCrossFade(input.positionCS);");
                            sb.AppendLine("#endif");
                        }
                        if (target.AlphaClip)
                            sb.AppendLine($"clip(({fEval.AlphaExpr}) - ({fEval.AlphaClipThresholdExpr}));");
                        else if (target.AllowMaterialOverride)
                        {
                            sb.AppendLine("#if defined(_ALPHATEST_ON)");
                            sb.AppendLine($"    clip(({fEval.AlphaExpr}) - ({fEval.AlphaClipThresholdExpr}));");
                            sb.AppendLine("#endif");
                        }
                        if (fEval.HasNormalBlock)
                        {
                            if (fEval.NormalSpace == 0)
                                sb.AppendLine($"float3 dn = SafeNormalize(mul({fEval.NormalExpr}, sg_TangentToWorld));");
                            else if (fEval.NormalSpace == 1)
                                sb.AppendLine($"float3 dn = TransformObjectToWorldNormal({fEval.NormalExpr});");
                            else
                                sb.AppendLine($"float3 dn = SafeNormalize({fEval.NormalExpr});");
                        }
                        else
                        {
                            sb.AppendLine("float3 dn = SafeNormalize(sg_NormalWS);");
                        }
                        sb.AppendLine("dn = dot(dn, dn) > 1e-12 ? dn : float3(0.0, 0.0, 1.0);");
                        sb.AppendLine("#if defined(UNBOUND_URP_LIGHTING_INCLUDED)");
                        sb.AppendLine("    #if defined(_GBUFFER_NORMALS_OCT)");
                        sb.AppendLine("        float3 sg_OctV = dn / (abs(dn.x) + abs(dn.y) + abs(dn.z) + 1e-7);");
                        sb.AppendLine("        if (sg_OctV.z < 0.0)");
                        sb.AppendLine("            sg_OctV.xy = (1.0 - abs(sg_OctV.yx)) * float2(sg_OctV.x >= 0.0 ? 1.0 : -1.0, sg_OctV.y >= 0.0 ? 1.0 : -1.0);");
                        sb.AppendLine("        return half4((half2)(sg_OctV.xy * 0.5 + 0.5), 0.0h, 0.0h);");
                        sb.AppendLine("    #else");
                        sb.AppendLine("        return half4((half3)(dn * 0.5 + 0.5), 0.0h);");
                        sb.AppendLine("    #endif");
                        sb.AppendLine("#else");
                        sb.AppendLine("    #if defined(_GBUFFER_NORMALS_OCT)");
                        sb.AppendLine("        float2 sg_OctN = PackNormalOctQuadEncode(dn);");
                        sb.AppendLine("        float2 sg_RemappedOctN = saturate(sg_OctN * 0.5 + 0.5);");
                        sb.AppendLine("        half3 sg_PackedN = PackFloat2To888(sg_RemappedOctN);");
                        sb.AppendLine("        return half4(sg_PackedN, 0.0h);");
                        sb.AppendLine("    #else");
                        sb.AppendLine("        return half4(NormalizeNormalPerPixel((half3)dn), 0.0h);");
                        sb.AppendLine("    #endif");
                        sb.AppendLine("#endif");
                    }
                    sb.AppendLine("ENDHLSL");
                }
            }

            // Pass 6: MotionVectors (per-object motion vectors for STP/TAA/MotionBlur)
            if (target.SurfaceType != 1)
            {
                EmitMotionVectorsPass(sb, graph, target, vEval, vPrevEval, fAlphaEval, cull);
            }
        }

        private static void EmitMotionVectorsPass(
            ShaderStringBuilder sb,
            ParsedGraph graph,
            ParsedTarget target,
            EvaluatedVertex vEval,
            EvaluatedVertex vPrevEval,
            EvaluatedSurface mvFrag,
            string cull)
        {
            bool hasAlphaFrag = mvFrag != null && (target.AlphaClip || target.AllowMaterialOverride);
            bool mvUv2 = vEval.Ctx.NeedsUv2 || (vPrevEval != null && vPrevEval.Ctx.NeedsUv2) || (hasAlphaFrag && mvFrag.Ctx.NeedsUv2);
            bool mvUv3 = vEval.Ctx.NeedsUv3 || (vPrevEval != null && vPrevEval.Ctx.NeedsUv3) || (hasAlphaFrag && mvFrag.Ctx.NeedsUv3);
            bool useCustomMv = target.AdditionalMotionVectorMode == 2 && vEval.HasMotionVector;
            bool useTimeBasedMv = target.AdditionalMotionVectorMode == 1 && vPrevEval != null && vEval.HasCustomVertex;

            sb.AppendLine("Pass");
            using (sb.BlockScope())
            {
                sb.AppendLine("Name \"MotionVectors\"");
                sb.AppendLine("Tags { \"LightMode\" = \"MotionVectors\" }");
                sb.AppendLine("ColorMask RG");
                sb.AppendLine("ZWrite On");
                sb.AppendLine("ZTest LEqual");
                sb.AppendLine(cull);
                sb.AppendLine("HLSLPROGRAM");
                sb.AppendLine("#pragma target 4.5");
                sb.AppendLine("#pragma vertex Vert");
                sb.AppendLine("#pragma fragment Frag");
                sb.AppendLine("#pragma multi_compile_instancing");
                sb.AppendLine("#ifndef HAVE_VFX_MODIFICATION");
                sb.AppendLine("#pragma multi_compile _ DOTS_INSTANCING_ON");
                sb.AppendLine("#endif");
                if (target.AlphaClip) sb.AppendLine("#define _ALPHATEST_ON 1");
                else if (target.AllowMaterialOverride) sb.AppendLine("#pragma shader_feature_local _ _ALPHATEST_ON");
                if (target.SupportsLODCrossFade)
                    sb.AppendLine("#pragma multi_compile _ LOD_FADE_CROSSFADE");
                EmitKeywordPragmas(sb, graph, vEval.Ctx, hasAlphaFrag ? mvFrag.Ctx : null);

                EmitUrpSceneIncludes(sb, includeLighting: true, includeGBuffer: false, includeShadows: true, includeLodCrossFade: target.SupportsLODCrossFade);
                sb.AppendLine("#include \"Packages/com.unity.render-pipelines.universal/ShaderLibrary/MotionVectorsCommon.hlsl\"");
                EmitPassUniformsAndHelpers(sb, graph, vEval.Ctx, hasAlphaFrag ? mvFrag.Ctx : null, is2DPass: false);

                sb.AppendLine("struct Attributes");
                using (sb.BlockSemicolonScope())
                {
                    sb.AppendLine("float4 positionOS : POSITION;");
                    sb.AppendLine("float3 normalOS : NORMAL;");
                    sb.AppendLine("float4 tangentOS : TANGENT;");
                    sb.AppendLine("float4 uv0 : TEXCOORD0;");
                    sb.AppendLine("float4 uv1 : TEXCOORD1;");
                    if (mvUv2) sb.AppendLine("float4 uv2 : TEXCOORD2;");
                    if (mvUv3) sb.AppendLine("float4 uv3 : TEXCOORD3;");
                    sb.AppendLine("float3 positionOld : TEXCOORD4;");
                    sb.AppendLine("float4 color : COLOR;");
                    sb.AppendLine("UNITY_VERTEX_INPUT_INSTANCE_ID");
                }

                sb.AppendLine("struct Varyings");
                using (sb.BlockSemicolonScope())
                {
                    sb.AppendLine("float4 positionCS : SV_POSITION;");
                    sb.AppendLine("float4 positionCSNoJitter : TEXCOORD0;");
                    sb.AppendLine("float4 prevPositionCSNoJitter : TEXCOORD1;");
                    if (hasAlphaFrag)
                    {
                        sb.AppendLine("float3 positionWS : TEXCOORD2;");
                        sb.AppendLine("float3 normalWS : TEXCOORD3;");
                        sb.AppendLine("float4 tangentWS : TEXCOORD4;");
                        sb.AppendLine("float4 uv0 : TEXCOORD5;");
                        sb.AppendLine("float4 uv1 : TEXCOORD6;");
                        sb.AppendLine("float4 screenPos : TEXCOORD7;");
                        sb.AppendLine("float fogCoord : TEXCOORD8;");
                        if (mvUv2) sb.AppendLine("float4 uv2 : TEXCOORD9;");
                        if (mvUv3) sb.AppendLine("float4 uv3 : TEXCOORD10;");
                        int tc = 11;
                        for (int i = 0; i < vEval.CustomInterpolators.Count; i++)
                            sb.AppendLine($"{ShaderGraphEvaluator.HlslType(vEval.CustomInterpolators[i].Kind)} {vEval.CustomInterpolators[i].FieldName} : TEXCOORD{tc++};");
                        sb.AppendLine("float4 color : COLOR;");
                    }
                    sb.AppendLine("UNITY_VERTEX_INPUT_INSTANCE_ID");
                }

                sb.AppendLine("Varyings Vert(Attributes input)");
                using (sb.BlockScope())
                {
                    sb.AppendLine("Varyings output = (Varyings)0;");
                    sb.AppendLine("UNITY_SETUP_INSTANCE_ID(input);");
                    sb.AppendLine("UNITY_TRANSFER_INSTANCE_ID(input, output);");

                    sb.AppendLine("float3 sg_PositionOS = input.positionOS.xyz;");
                    sb.AppendLine("float3 sg_NormalOS = input.normalOS;");
                    sb.AppendLine("float3 sg_TangentOS = input.tangentOS.xyz;");
                    sb.AppendLine("float4 sg_UV0 = input.uv0;");
                    sb.AppendLine("float4 sg_UV1 = input.uv1;");
                    if (mvUv2) sb.AppendLine("float4 sg_UV2 = input.uv2;");
                    if (mvUv3) sb.AppendLine("float4 sg_UV3 = input.uv3;");
                    sb.AppendLine("float4 sg_VertexColor = input.color;");

                    if (vEval.HasCustomVertex)
                    {
                        sb.AppendLine("float3 sg_PositionWS = TransformObjectToWorld(sg_PositionOS);");
                        sb.AppendLine("float3 sg_NormalWS = TransformObjectToWorldNormal(sg_NormalOS);");
                        sb.AppendLine("float3 sg_TangentWS = TransformObjectToWorldDir(sg_TangentOS);");
                        sb.AppendLine("float sg_Sign = (input.tangentOS.w != 0.0 ? input.tangentOS.w : 1.0) * (unity_WorldTransformParams.w != 0.0 ? unity_WorldTransformParams.w : 1.0);");
                        sb.AppendLine("float3 sg_BitangentWS = cross(sg_NormalWS, sg_TangentWS) * sg_Sign;");
                        sb.AppendLine("float3x3 sg_TangentToWorld = float3x3(sg_TangentWS, sg_BitangentWS, sg_NormalWS);");
                        sb.AppendLine("float3 sg_ViewDirWS = GetWorldSpaceNormalizeViewDir(sg_PositionWS);");
                        sb.AppendLine("float4 sg_ScreenPosRaw = ComputeScreenPos(TransformWorldToHClip(sg_PositionWS), _ProjectionParams.x);");
                        sb.AppendLine("float4 sg_ScreenPosNorm = float4(sg_ScreenPosRaw.xy / max(sg_ScreenPosRaw.w, 1e-5), sg_ScreenPosRaw.zw);");
                        sb.AppendLine("float2 sg_NDCPos = sg_ScreenPosNorm.xy;");
                        sb.AppendLine("float2 sg_PixelPos = sg_NDCPos * _ScaledScreenParams.xy;");

                        for (int i = 0; i < vEval.Ctx.Statements.Count; i++)
                            sb.AppendLine(vEval.Ctx.Statements[i]);

                        sb.AppendLine($"float3 sg_CurrPosOS = {vEval.PosExpr};");
                        sb.AppendLine($"float3 sg_CurrNormalOS = {vEval.NormExpr};");
                        sb.AppendLine($"float3 sg_CurrTangentOS = {vEval.TangExpr};");
                        if (hasAlphaFrag)
                        {
                            for (int i = 0; i < vEval.CustomInterpolators.Count; i++)
                            {
                                var ci = vEval.CustomInterpolators[i];
                                sb.AppendLine($"output.{ci.FieldName} = {ci.Expr};");
                            }
                        }
                        if (useCustomMv)
                        {
                            sb.AppendLine($"float3 sg_MotionVector = {vEval.MotionVectorExpr};");
                            sb.AppendLine("float3 sg_BasePrevPosOS = (unity_MotionVectorsParams.x > 0.0) ? (input.positionOld + (sg_CurrPosOS - input.positionOS.xyz)) : sg_CurrPosOS;");
                            sb.AppendLine("float3 sg_PrevPosOS = sg_BasePrevPosOS - sg_MotionVector;");
                        }
                        else if (useTimeBasedMv)
                        {
                            sb.AppendLine("sg_PositionOS = (unity_MotionVectorsParams.x > 0.0) ? input.positionOld : input.positionOS.xyz;");
                            sb.AppendLine("sg_PositionWS = mul(UNITY_PREV_MATRIX_M, float4(sg_PositionOS, 1.0)).xyz;");
                            sb.AppendLine("sg_NormalOS = input.normalOS;");
                            sb.AppendLine("sg_TangentOS = input.tangentOS.xyz;");
                            sb.AppendLine("sg_NormalWS = TransformObjectToWorldNormal(sg_NormalOS);");
                            sb.AppendLine("sg_TangentWS = TransformObjectToWorldDir(sg_TangentOS);");
                            sb.AppendLine("sg_BitangentWS = cross(sg_NormalWS, sg_TangentWS) * sg_Sign;");
                            sb.AppendLine("sg_TangentToWorld = float3x3(sg_TangentWS, sg_BitangentWS, sg_NormalWS);");
                            sb.AppendLine("sg_ViewDirWS = GetWorldSpaceNormalizeViewDir(sg_PositionWS);");
                            for (int i = 0; i < vPrevEval.Ctx.Statements.Count; i++)
                                sb.AppendLine(vPrevEval.Ctx.Statements[i]);
                            sb.AppendLine($"float3 sg_PrevPosOS = {vPrevEval.PosExpr};");
                        }
                        else
                        {
                            sb.AppendLine("float3 sg_PrevPosOS = (unity_MotionVectorsParams.x > 0.0) ? (input.positionOld + (sg_CurrPosOS - input.positionOS.xyz)) : sg_CurrPosOS;");
                        }
                        sb.AppendLine("sg_PositionOS = sg_CurrPosOS;");
                        sb.AppendLine("sg_NormalOS = sg_CurrNormalOS;");
                        sb.AppendLine("sg_TangentOS = sg_CurrTangentOS;");
                    }
                    else
                    {
                        sb.AppendLine("float3 sg_PrevPosOS = (unity_MotionVectorsParams.x > 0.0) ? input.positionOld : sg_PositionOS;");
                    }

                    sb.AppendLine("VertexPositionInputs posInputs = GetVertexPositionInputs(sg_PositionOS);");
                    sb.AppendLine("output.positionCS = posInputs.positionCS;");
                    sb.AppendLine("output.positionCSNoJitter = mul(_NonJitteredViewProjMatrix, float4(posInputs.positionWS, 1.0));");
                    sb.AppendLine("float3 sg_PrevPosWS = mul(UNITY_PREV_MATRIX_M, float4(sg_PrevPosOS, 1.0)).xyz;");
                    sb.AppendLine("output.prevPositionCSNoJitter = mul(_PrevViewProjMatrix, float4(sg_PrevPosWS, 1.0));");

                    if (hasAlphaFrag)
                    {
                        sb.AppendLine("VertexNormalInputs normInputs = GetVertexNormalInputs(sg_NormalOS, float4(sg_TangentOS, input.tangentOS.w));");
                        sb.AppendLine("output.positionWS = posInputs.positionWS;");
                        sb.AppendLine("output.normalWS = normInputs.normalWS;");
                        sb.AppendLine("float tSign = (input.tangentOS.w != 0.0 ? input.tangentOS.w : 1.0) * (unity_WorldTransformParams.w != 0.0 ? unity_WorldTransformParams.w : 1.0);");
                        sb.AppendLine("output.tangentWS = float4(normInputs.tangentWS, tSign);");
                        sb.AppendLine("output.uv0 = input.uv0;");
                        sb.AppendLine("output.uv1 = input.uv1;");
                        if (mvUv2) sb.AppendLine("output.uv2 = input.uv2;");
                        if (mvUv3) sb.AppendLine("output.uv3 = input.uv3;");
                        sb.AppendLine("output.color = input.color;");
                        sb.AppendLine("output.screenPos = posInputs.positionNDC;");
                        sb.AppendLine("output.fogCoord = (float)ComputeFogFactorZ0ToFar(max(0.0, -posInputs.positionVS.z));");
                    }
                    sb.AppendLine("return output;");
                }

                string ffParam = hasAlphaFrag && mvFrag.Ctx.NeedsFrontFace ? ", bool isFrontFace : SV_IsFrontFace" : string.Empty;
                sb.AppendLine($"half4 Frag(Varyings input{ffParam}) : SV_Target");
                using (sb.BlockScope())
                {
                    sb.AppendLine("UNITY_SETUP_INSTANCE_ID(input);");
                    if (target.SupportsLODCrossFade)
                    {
                        sb.AppendLine("#ifdef LOD_FADE_CROSSFADE");
                        sb.AppendLine("    LODFadeCrossFade(input.positionCS);");
                        sb.AppendLine("#endif");
                    }
                    if (target.AlphaClip && mvFrag != null)
                    {
                        using (sb.BlockScope())
                        {
                            EmitFragmentStagePreamble(sb, mvFrag.Ctx, mvUv2, mvUv3, is3D: true, vEval.CustomInterpolators);
                            sb.AppendLine($"clip(({mvFrag.AlphaExpr}) - ({mvFrag.AlphaClipThresholdExpr}));");
                        }
                    }
                    else if (target.AllowMaterialOverride && mvFrag != null)
                    {
                        sb.AppendLine("#if defined(_ALPHATEST_ON)");
                        using (sb.BlockScope())
                        {
                            EmitFragmentStagePreamble(sb, mvFrag.Ctx, mvUv2, mvUv3, is3D: true, vEval.CustomInterpolators);
                            sb.AppendLine($"clip(({mvFrag.AlphaExpr}) - ({mvFrag.AlphaClipThresholdExpr}));");
                        }
                        sb.AppendLine("#endif");
                    }
                    sb.AppendLine("if (unity_MotionVectorsParams.y == 0.0)");
                    sb.AppendLine("    return half4(0.0h, 0.0h, 0.0h, 0.0h);");
                    sb.AppendLine("float2 sg_MotionVec = CalcNdcMotionVectorFromCsPositions(input.positionCSNoJitter, input.prevPositionCSNoJitter);");
                    sb.AppendLine("return half4((half2)sg_MotionVec, 0.0h, 0.0h);");
                }
                sb.AppendLine("ENDHLSL");
            }
        }

        private static void EmitBuiltInOrGenericSubShader(
            ShaderStringBuilder sb,
            ParsedGraph graph,
            ParsedTarget target,
            Action<string> onDep,
            Dictionary<string, (string guid, ValueKind kind)> inlineTextures)
        {
            var vEval = EvaluateVertexGraph(graph, onDep);
            var fEval = EvaluateSurfaceGraph(graph, target, alphaOnly: false, onDep, vEval);
            RecordInlineTextures(vEval.Ctx, inlineTextures);
            RecordInlineTextures(fEval.Ctx, inlineTextures);
            bool needUv2 = vEval.Ctx.NeedsUv2 || fEval.Ctx.NeedsUv2;
            bool needUv3 = vEval.Ctx.NeedsUv3 || fEval.Ctx.NeedsUv3;
            bool isLit = target.SubTargetKind == SubTargetKind.Lit;

            string queue = GetRenderQueue(target);
            string renderType = GetRenderType(target);
            string blendCmd = GetBlendCommand(target, is2D: false);
            string zWrite = GetZWriteCommand(target);
            string cull = GetCullCommand(target);

            sb.AppendLine("SubShader");
            using (sb.BlockScope())
            {
                string rpTag = target.PipelineKind == TargetPipelineKind.HDRP
                    ? "\"RenderPipeline\" = \"HDRenderPipeline\" "
                    : string.Empty;
                sb.AppendLine($"Tags {{ {rpTag}\"RenderType\" = \"{renderType}\" \"Queue\" = \"{queue}\" }}");
                sb.AppendLine("Pass");
                using (sb.BlockScope())
                {
                    if (target.PipelineKind == TargetPipelineKind.BuiltIn && isLit)
                        sb.AppendLine("Tags { \"LightMode\" = \"ForwardBase\" }");
                    sb.AppendLine(blendCmd);
                    sb.AppendLine(zWrite);
                    sb.AppendLine(cull);
                    sb.AppendLine("HLSLPROGRAM");
                    sb.AppendLine("#pragma target 3.5");
                    sb.AppendLine("#pragma vertex Vert");
                    sb.AppendLine("#pragma fragment Frag");
                    if (target.AlphaClip) sb.AppendLine("#define _ALPHATEST_ON 1");
                    EmitKeywordPragmas(sb, graph, vEval.Ctx, fEval.Ctx);

                    sb.AppendLine("#include \"Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl\"");
                    sb.AppendLine("#include \"Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl\"");
                    sb.AppendLine("#include \"Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl\"");
                    sb.AppendLine("#include \"Packages/com.unity.render-pipelines.core/ShaderLibrary/Texture.hlsl\"");
                    sb.AppendLine("float4x4 unity_ObjectToWorld;");
                    sb.AppendLine("float4x4 unity_WorldToObject;");
                    sb.AppendLine("float4x4 unity_MatrixPreviousM;");
                    sb.AppendLine("float4x4 unity_MatrixPreviousMI;");
                    sb.AppendLine("float4x4 unity_MatrixV;");
                    sb.AppendLine("float4x4 unity_MatrixInvV;");
                    sb.AppendLine("float4x4 unity_MatrixVP;");
                    sb.AppendLine("float4x4 glstate_matrix_projection;");
                    sb.AppendLine("float4x4 unity_MatrixInvP;");
                    sb.AppendLine("float4x4 unity_MatrixInvVP;");
                    sb.AppendLine("#ifndef UNITY_MATRIX_M");
                    sb.AppendLine("#define UNITY_MATRIX_M unity_ObjectToWorld");
                    sb.AppendLine("#endif");
                    sb.AppendLine("#ifndef UNITY_MATRIX_I_M");
                    sb.AppendLine("#define UNITY_MATRIX_I_M unity_WorldToObject");
                    sb.AppendLine("#endif");
                    sb.AppendLine("#ifndef UNITY_PREV_MATRIX_M");
                    sb.AppendLine("#define UNITY_PREV_MATRIX_M unity_MatrixPreviousM");
                    sb.AppendLine("#endif");
                    sb.AppendLine("#ifndef UNITY_PREV_MATRIX_I_M");
                    sb.AppendLine("#define UNITY_PREV_MATRIX_I_M unity_MatrixPreviousMI");
                    sb.AppendLine("#endif");
                    sb.AppendLine("#ifndef UNITY_MATRIX_V");
                    sb.AppendLine("#define UNITY_MATRIX_V unity_MatrixV");
                    sb.AppendLine("#endif");
                    sb.AppendLine("#ifndef UNITY_MATRIX_I_V");
                    sb.AppendLine("#define UNITY_MATRIX_I_V unity_MatrixInvV");
                    sb.AppendLine("#endif");
                    sb.AppendLine("#ifndef UNITY_MATRIX_P");
                    sb.AppendLine("#define UNITY_MATRIX_P glstate_matrix_projection");
                    sb.AppendLine("#endif");
                    sb.AppendLine("#ifndef UNITY_MATRIX_I_P");
                    sb.AppendLine("#define UNITY_MATRIX_I_P unity_MatrixInvP");
                    sb.AppendLine("#endif");
                    sb.AppendLine("#ifndef UNITY_MATRIX_VP");
                    sb.AppendLine("#define UNITY_MATRIX_VP unity_MatrixVP");
                    sb.AppendLine("#endif");
                    sb.AppendLine("#ifndef UNITY_MATRIX_I_VP");
                    sb.AppendLine("#define UNITY_MATRIX_I_VP unity_MatrixInvVP");
                    sb.AppendLine("#endif");
                    sb.AppendLine("float4 _Time; float4 _SinTime; float4 _CosTime; float4 unity_DeltaTime;");
                    sb.AppendLine("#define _TimeParameters float4(_Time.y, _SinTime.w, _CosTime.w, 0.0)");
                    sb.AppendLine("float3 _WorldSpaceCameraPos; float4 _ProjectionParams; float4 _ScreenParams; float4 _ZBufferParams; float4 unity_OrthoParams; float4 unity_WorldTransformParams;");
                    sb.AppendLine("#define _ScaledScreenParams _ScreenParams");
                    sb.AppendLine("float4 unity_AmbientSky; float4 unity_AmbientEquator; float4 unity_AmbientGround; float4 unity_FogColor;");
                    sb.AppendLine("float4 _WorldSpaceLightPos0; float4 _LightColor0;");
                    sb.AppendLine("#ifndef _MainLightPosition");
                    sb.AppendLine("#define _MainLightPosition _WorldSpaceLightPos0");
                    sb.AppendLine("#endif");
                    sb.AppendLine("half3 SampleSH(half3 n) { return (half3)unity_AmbientSky.rgb; }");
                    sb.AppendLine("half3 GlossyEnvironmentReflection(half3 reflectVector, half perceptualRoughness, half occlusion) { return (half3)unity_AmbientSky.rgb * occlusion; }");
                    sb.AppendLine("#include \"Packages/com.unity.render-pipelines.core/ShaderLibrary/SpaceTransforms.hlsl\"");
                    sb.AppendLine("#include \"Packages/com.unity.shadergraph/ShaderGraphLibrary/Functions.hlsl\"");

                    EmitPassUniformsAndHelpers(sb, graph, vEval.Ctx, fEval.Ctx, is2DPass: false);

                    sb.AppendLine("struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float4 uv0 : TEXCOORD0; float4 uv1 : TEXCOORD1;" + (needUv2 ? " float4 uv2 : TEXCOORD2;" : "") + (needUv3 ? " float4 uv3 : TEXCOORD3;" : "") + " float4 color : COLOR; };");
                    var varyingsSb = new StringBuilder();
                    varyingsSb.Append("struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float4 tangentWS : TEXCOORD2; float4 uv0 : TEXCOORD3; float4 uv1 : TEXCOORD4; float4 screenPos : TEXCOORD5;");
                    int nextTc = 6;
                    if (needUv2) varyingsSb.Append($" float4 uv2 : TEXCOORD{nextTc++};");
                    if (needUv3) varyingsSb.Append($" float4 uv3 : TEXCOORD{nextTc++};");
                    for (int i = 0; i < vEval.CustomInterpolators.Count; i++)
                    {
                        var ci = vEval.CustomInterpolators[i];
                        varyingsSb.Append($" {ShaderGraphEvaluator.HlslType(ci.Kind)} {ci.FieldName} : TEXCOORD{nextTc++};");
                    }
                    varyingsSb.Append(" float4 color : COLOR; };");
                    sb.AppendLine(varyingsSb.ToString());

                    sb.AppendLine("Varyings Vert(Attributes input)");
                    using (sb.BlockScope())
                    {
                        sb.AppendLine("Varyings output;");
                        sb.AppendLine("float3 sg_PositionOS = input.positionOS.xyz;");
                        sb.AppendLine("float3 sg_NormalOS = input.normalOS;");
                        sb.AppendLine("float3 sg_TangentOS = input.tangentOS.xyz;");
                        sb.AppendLine("float4 sg_UV0 = input.uv0; float4 sg_UV1 = input.uv1;");
                        if (needUv2) sb.AppendLine("float4 sg_UV2 = input.uv2;");
                        if (needUv3) sb.AppendLine("float4 sg_UV3 = input.uv3;");
                        sb.AppendLine("float4 sg_VertexColor = input.color;");
                        sb.AppendLine("float sg_Sign = (input.tangentOS.w != 0.0 ? input.tangentOS.w : 1.0) * (unity_WorldTransformParams.w != 0.0 ? unity_WorldTransformParams.w : 1.0);");
                        if (vEval.HasCustomVertex)
                        {
                            sb.AppendLine("float3 sg_PositionWS = TransformObjectToWorld(sg_PositionOS);");
                            sb.AppendLine("float3 sg_NormalWS = TransformObjectToWorldNormal(sg_NormalOS);");
                            sb.AppendLine("float3 sg_TangentWS = TransformObjectToWorldDir(sg_TangentOS);");
                            sb.AppendLine("float3 sg_BitangentWS = cross(sg_NormalWS, sg_TangentWS) * sg_Sign;");
                            sb.AppendLine("float3x3 sg_TangentToWorld = float3x3(sg_TangentWS, sg_BitangentWS, sg_NormalWS);");
                            sb.AppendLine("float3 sg_ViewDirWS = SafeNormalize(_WorldSpaceCameraPos - sg_PositionWS);");
                            sb.AppendLine("float4 sg_ScreenPosRaw = ComputeScreenPos(TransformWorldToHClip(sg_PositionWS), _ProjectionParams.x);");
                            sb.AppendLine("float4 sg_ScreenPosNorm = float4(sg_ScreenPosRaw.xy / max(sg_ScreenPosRaw.w, 1e-5), sg_ScreenPosRaw.zw);");
                            sb.AppendLine("float2 sg_NDCPos = sg_ScreenPosNorm.xy;");
                            sb.AppendLine("float2 sg_PixelPos = sg_NDCPos * _ScaledScreenParams.xy;");
                            for (int i = 0; i < vEval.Ctx.Statements.Count; i++)
                                sb.AppendLine(vEval.Ctx.Statements[i]);
                            sb.AppendLine($"sg_PositionOS = {vEval.PosExpr};");
                            sb.AppendLine($"sg_NormalOS = {vEval.NormExpr};");
                            sb.AppendLine($"sg_TangentOS = {vEval.TangExpr};");
                            for (int i = 0; i < vEval.CustomInterpolators.Count; i++)
                            {
                                var ci = vEval.CustomInterpolators[i];
                                sb.AppendLine($"output.{ci.FieldName} = {ci.Expr};");
                            }
                        }
                        sb.AppendLine("output.positionWS = TransformObjectToWorld(sg_PositionOS);");
                        sb.AppendLine("output.positionCS = TransformWorldToHClip(output.positionWS);");
                        sb.AppendLine("output.normalWS = TransformObjectToWorldNormal(sg_NormalOS);");
                        sb.AppendLine("output.tangentWS = float4(TransformObjectToWorldDir(sg_TangentOS), sg_Sign);");
                        sb.AppendLine("output.uv0 = input.uv0; output.uv1 = input.uv1; output.color = input.color;");
                        if (needUv2) sb.AppendLine("output.uv2 = input.uv2;");
                        if (needUv3) sb.AppendLine("output.uv3 = input.uv3;");
                        sb.AppendLine("output.screenPos = ComputeScreenPos(output.positionCS, _ProjectionParams.x);");
                        sb.AppendLine("return output;");
                    }

                    string ffParam = fEval.Ctx.NeedsFrontFace ? ", bool isFrontFace : SV_IsFrontFace" : string.Empty;
                    sb.AppendLine($"float4 Frag(Varyings input{ffParam}) : SV_Target");
                    using (sb.BlockScope())
                    {
                        sb.AppendLine("float3 sg_PositionWS = input.positionWS;");
                        sb.AppendLine("float3 sg_PositionOS = TransformWorldToObject(sg_PositionWS);");
                        sb.AppendLine("float3 sg_NormalWS = SafeNormalize(input.normalWS);");
                        sb.AppendLine("float3 sg_NormalOS = TransformWorldToObjectNormal(sg_NormalWS);");
                        sb.AppendLine("float3 sg_TangentWS = SafeNormalize(input.tangentWS.xyz);");
                        sb.AppendLine("float3 sg_TangentOS = TransformWorldToObjectDir(sg_TangentWS);");
                        sb.AppendLine("float3 sg_BitangentWS = SafeNormalize(cross(sg_NormalWS, sg_TangentWS) * input.tangentWS.w);");
                        sb.AppendLine("float3x3 sg_TangentToWorld = float3x3(sg_TangentWS, sg_BitangentWS, sg_NormalWS);");
                        sb.AppendLine("float3 sg_ViewDirWS = SafeNormalize(_WorldSpaceCameraPos - sg_PositionWS);");
                        sb.AppendLine("float4 sg_UV0 = input.uv0; float4 sg_UV1 = input.uv1;");
                        if (needUv2) sb.AppendLine("float4 sg_UV2 = input.uv2;");
                        if (needUv3) sb.AppendLine("float4 sg_UV3 = input.uv3;");
                        for (int i = 0; i < vEval.CustomInterpolators.Count; i++)
                        {
                            var ci = vEval.CustomInterpolators[i];
                            sb.AppendLine($"{ShaderGraphEvaluator.HlslType(ci.Kind)} {ci.FieldName} = input.{ci.FieldName};");
                        }
                        sb.AppendLine("float4 sg_VertexColor = input.color;");
                        sb.AppendLine("float4 sg_ScreenPosRaw = input.screenPos;");
                        sb.AppendLine("float4 sg_ScreenPosNorm = float4(input.screenPos.xy / max(input.screenPos.w, 1e-5), input.screenPos.zw);");
                        sb.AppendLine("float2 sg_ScaledScreenSize = (_ScaledScreenParams.x > 0.0 && _ScaledScreenParams.y > 0.0) ? _ScaledScreenParams.xy : _ScreenParams.xy;");
                        sb.AppendLine("#if UNITY_UV_STARTS_AT_TOP");
                        sb.AppendLine("float2 sg_PixelPos = float2(input.positionCS.x, (_ProjectionParams.x < 0.0) ? (sg_ScaledScreenSize.y - input.positionCS.y) : input.positionCS.y);");
                        sb.AppendLine("#else");
                        sb.AppendLine("float2 sg_PixelPos = float2(input.positionCS.x, (_ProjectionParams.x > 0.0) ? (sg_ScaledScreenSize.y - input.positionCS.y) : input.positionCS.y);");
                        sb.AppendLine("#endif");
                        sb.AppendLine("float2 sg_NDCPos = sg_PixelPos / sg_ScaledScreenSize;");
                        sb.AppendLine("sg_NDCPos.y = 1.0 - sg_NDCPos.y;");
                        sb.AppendLine("float sg_FogFactor = 1.0;");
                        if (fEval.Ctx.NeedsFrontFace)
                            sb.AppendLine("bool sg_IsFrontFace = isFrontFace;");
                        for (int i = 0; i < fEval.Ctx.Statements.Count; i++)
                            sb.AppendLine(fEval.Ctx.Statements[i]);

                        sb.AppendLine($"float3 sg_BaseColor = {fEval.BaseColorExpr};");
                        sb.AppendLine($"float sg_Alpha = {fEval.AlphaExpr};");
                        if (target.AlphaClip)
                            sb.AppendLine($"clip(sg_Alpha - ({fEval.AlphaClipThresholdExpr}));");

                        if (isLit)
                        {
                            string nWsExpr = "sg_NormalWS";
                            if (fEval.HasNormalBlock)
                            {
                                if (fEval.NormalSpace == 0)
                                    nWsExpr = $"SafeNormalize(mul({fEval.NormalExpr}, sg_TangentToWorld))";
                                else if (fEval.NormalSpace == 1)
                                    nWsExpr = $"TransformObjectToWorldNormal({fEval.NormalExpr})";
                                else
                                    nWsExpr = $"SafeNormalize({fEval.NormalExpr})";
                            }
                            sb.AppendLine($"float3 nWS = {nWsExpr};");
                            sb.AppendLine($"float sg_Smoothness = saturate({fEval.SmoothnessExpr});");
                            sb.AppendLine($"float sg_Occlusion = saturate({fEval.OcclusionExpr});");
                            sb.AppendLine($"float3 sg_Emission = {fEval.EmissionExpr};");
                            if (target.WorkflowMode == 0)
                            {
                                sb.AppendLine($"float3 sg_SpecColor = saturate({fEval.SpecularExpr});");
                                sb.AppendLine("float3 sg_DiffColor = sg_BaseColor * (1.0 - max(sg_SpecColor.r, max(sg_SpecColor.g, sg_SpecColor.b)));");
                            }
                            else
                            {
                                sb.AppendLine($"float sg_Metallic = saturate({fEval.MetallicExpr});");
                                sb.AppendLine("float3 sg_SpecColor = lerp(float3(0.04, 0.04, 0.04), sg_BaseColor, sg_Metallic);");
                                sb.AppendLine("float3 sg_DiffColor = sg_BaseColor * (1.0 - sg_Metallic);");
                            }
                            if (target.SurfaceType == 1 && target.BlendMode == 1)
                                sb.AppendLine("sg_DiffColor *= sg_Alpha;");
                            sb.AppendLine("float3 lightDir = SafeNormalize(_WorldSpaceLightPos0.w > 0.5 ? (_WorldSpaceLightPos0.xyz - sg_PositionWS) : _WorldSpaceLightPos0.xyz);");
                            sb.AppendLine("float ndl = saturate(dot(nWS, lightDir));");
                            sb.AppendLine("float3 halfDir = SafeNormalize(lightDir + sg_ViewDirWS);");
                            sb.AppendLine("float ndh = saturate(dot(nWS, halfDir));");
                            sb.AppendLine("float specPow = exp2(10.0 * sg_Smoothness + 1.0);");
                            sb.AppendLine("float3 directLight = (sg_DiffColor + sg_SpecColor * (PositivePow(ndh, specPow) * ((specPow + 2.0) * 0.125))) * _LightColor0.rgb * ndl;");
                            sb.AppendLine("float3 amb = unity_AmbientSky.rgb * sg_Occlusion;");
                            sb.AppendLine("float3 col = sg_DiffColor * amb + directLight + sg_Emission;");
                            sb.AppendLine($"return float4(col, {(target.SurfaceType == 1 ? "sg_Alpha" : "1.0")});");
                        }
                        else
                        {
                            if (target.SurfaceType == 1 && target.BlendMode == 1)
                                sb.AppendLine("sg_BaseColor *= sg_Alpha;");
                            sb.AppendLine($"return float4(sg_BaseColor, {(target.SurfaceType == 1 ? "sg_Alpha" : "1.0")});");
                        }
                    }
                    sb.AppendLine("ENDHLSL");
                }
            }
        }
    }
}
