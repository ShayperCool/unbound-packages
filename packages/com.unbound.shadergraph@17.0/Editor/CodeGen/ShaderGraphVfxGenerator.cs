using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor.ShaderGraph.Internal;
using UnityEngine;

namespace UnityEditor.ShaderGraph.CodeGen
{
    /// <summary>
    /// Clean-room target/template-driven ShaderGraph code generator for GenerationMode.VFX
    /// (and caller-configured Target[] pipelines). Evaluates Target.Setup / GetActiveBlocks /
    /// GetFields, splices AdditionalCommandDescriptors (VFXDefines, VFXParameterBuffer,
    /// VFXSetFragInputs, etc.), expands target templates or synthesizes a complete clean-room
    /// VFX procedural-quad pass with HAVE_VFX_MODIFICATION and VertVFX.
    /// </summary>
    internal static class ShaderGraphVfxGenerator
    {
        private static readonly Regex s_IncludeRegex = new Regex(
            @"\$include\s*\(\s*""([^""]+)""\s*\)",
            RegexOptions.Compiled);

        private static readonly Regex s_SpliceRegex = new Regex(
            @"\$splice\s*\(\s*([A-Za-z0-9_.\-]+)\s*\)",
            RegexOptions.Compiled);

        private static readonly Regex s_PredicatePrefixRegex = new Regex(
            @"^(\s*)\$(!?)([A-Za-z0-9_]+(?:\.[A-Za-z0-9_]+)*)\s*:\s?(.*)$",
            RegexOptions.Compiled);

        private static readonly string[] s_ConflictingVfxInstancingPragmas =
        {
            "multi_compile_instancing",
            "DOTS_INSTANCING_ON",
            "instancing_options renderinglayer",
            "instancing_options nolightprobe",
            "instancing_options nolodfade",
        };

        public static string Generate(
            string graphName,
            ParsedGraph parsed,
            GraphData graph,
            Target[] targets,
            AssetCollection assetCollection,
            Action<string> onSourceDependency,
            out List<PropertyCollector.TextureInfo> configuredTextures)
        {
            configuredTextures = new List<PropertyCollector.TextureInfo>();
            if (parsed == null || !parsed.IsValid || targets == null || targets.Length == 0)
                return null;

            string shaderName = string.IsNullOrEmpty(parsed.MenuPath) ? graphName : $"{parsed.MenuPath}/{graphName}";
            var allInlineTextures = new Dictionary<string, (string guid, ValueKind kind)>(StringComparer.Ordinal);
            var subShaderOutputs = new List<string>();
            string shaderFallback = "Hidden/Universal Render Pipeline/FallbackError";
            string customEditor = null;

            var targetCollector = new PropertyCollector();
            for (int tIdx = 0; tIdx < targets.Length; tIdx++)
            {
                Target target = targets[tIdx];
                if (target == null)
                    continue;

                var setupContext = new TargetSetupContext(assetCollection);
                try
                {
                    target.Setup(ref setupContext);
                }
                catch
                {
                    continue;
                }

                try
                {
                    target.CollectShaderProperties(targetCollector, GenerationMode.VFX);
                }
                catch
                {
                }

                for (int sIdx = 0; sIdx < setupContext.subShaders.Count; sIdx++)
                {
                    var subDesc = setupContext.subShaders[sIdx];
                    if (!string.IsNullOrEmpty(subDesc.shaderFallback))
                        shaderFallback = subDesc.shaderFallback;
                    if (!string.IsNullOrEmpty(subDesc.shaderCustomEditor))
                        customEditor = subDesc.shaderCustomEditor;

                    string subText = GenerateSubShader(parsed, target, subDesc, onSourceDependency, allInlineTextures);
                    if (!string.IsNullOrEmpty(subText))
                        subShaderOutputs.Add(subText);
                }
            }

            if (subShaderOutputs.Count == 0)
                return null;

            PopulateConfiguredTextures(parsed, allInlineTextures, configuredTextures);

            using var sb = new ShaderStringBuilder();
            sb.AppendLine($"Shader \"{shaderName}\"");
            using (sb.BlockScope())
            {
                EmitPropertiesBlock(sb, parsed, allInlineTextures);
                for (int i = 0; i < subShaderOutputs.Count; i++)
                    sb.AppendLines(subShaderOutputs[i]);

                if (!string.IsNullOrEmpty(customEditor))
                    sb.AppendLine($"CustomEditor \"{customEditor}\"");
                sb.AppendLine($"FallBack \"{shaderFallback}\"");
            }

            return sb.ToString();
        }

        internal static void PopulateConfiguredTextures(
            ParsedGraph parsed,
            Dictionary<string, (string guid, ValueKind kind)> inlineTextures,
            List<PropertyCollector.TextureInfo> configuredTextures)
        {
            if (configuredTextures == null || parsed == null)
                return;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < parsed.Properties.Count; i++)
            {
                var p = parsed.Properties[i];
                if (p == null || string.IsNullOrEmpty(p.ReferenceName))
                    continue;
                if (p.Kind != ValueKind.Texture2D && p.Kind != ValueKind.Texture2DArray &&
                    p.Kind != ValueKind.Texture3D && p.Kind != ValueKind.Cubemap)
                    continue;
                if (!seen.Add(p.ReferenceName))
                    continue;
                int texId = ResolveTextureInstanceId(p.DefaultTexGuid);
                configuredTextures.Add(new PropertyCollector.TextureInfo
                {
                    name = p.ReferenceName,
                    textureId = texId,
                    modifiable = p.GeneratePropertyBlock && !p.Hidden,
                });
            }
            if (inlineTextures != null)
            {
                foreach (var kv in inlineTextures)
                {
                    if (!seen.Add(kv.Key))
                        continue;
                    configuredTextures.Add(new PropertyCollector.TextureInfo
                    {
                        name = kv.Key,
                        textureId = ResolveTextureInstanceId(kv.Value.guid),
                        modifiable = false,
                    });
                }
            }
        }

        private static int ResolveTextureInstanceId(string guid)
        {
            if (string.IsNullOrEmpty(guid))
                return 0;
            try
            {
                string texPath = AssetDatabase.GUIDToAssetPath(guid);
                if (!string.IsNullOrEmpty(texPath))
                {
                    var tex = AssetDatabase.LoadAssetAtPath<Texture>(texPath);
                    if (tex != null)
                        return tex.GetInstanceID();
                }
            }
            catch
            {
            }
            return 0;
        }

        private static void EmitPropertiesBlock(
            ShaderStringBuilder sb,
            ParsedGraph parsed,
            Dictionary<string, (string guid, ValueKind kind)> inlineTextures)
        {
            sb.AppendLine("Properties");
            using (sb.BlockScope())
            {
                var seen = new HashSet<string>(StringComparer.Ordinal);
                for (int i = 0; i < parsed.Properties.Count; i++)
                {
                    var p = parsed.Properties[i];
                    if (!p.GeneratePropertyBlock || string.IsNullOrEmpty(p.ReferenceName))
                        continue;
                    if (ShaderGraphCodeGenerator.s_UrpBuiltinTextures.Contains(p.ReferenceName) ||
                        ShaderGraphCodeGenerator.s_UrpBuiltinUniforms.Contains(p.ReferenceName))
                        continue;
                    if (!seen.Add(p.ReferenceName))
                        continue;
                    ShaderGraphCodeGenerator.EmitShaderLabProperty(sb, p);
                }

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
            }
        }

        private static string GenerateSubShader(
            ParsedGraph parsed,
            Target target,
            SubShaderDescriptor subDesc,
            Action<string> onDep,
            Dictionary<string, (string guid, ValueKind kind)> allInlineTextures)
        {
            using var sb = new ShaderStringBuilder();
            sb.AppendLine("SubShader");
            using (sb.BlockScope())
            {
                sb.AppendLine("Tags");
                using (sb.BlockScope())
                {
                    if (!string.IsNullOrEmpty(subDesc.pipelineTag))
                        sb.AppendLine($"\"RenderPipeline\" = \"{subDesc.pipelineTag}\"");
                    if (!string.IsNullOrEmpty(subDesc.renderType))
                        sb.AppendLine($"\"RenderType\" = \"{subDesc.renderType}\"");
                    if (!string.IsNullOrEmpty(subDesc.renderQueue))
                        sb.AppendLine($"\"Queue\" = \"{subDesc.renderQueue}\"");
                    if (!string.IsNullOrEmpty(subDesc.disableBatchingTag))
                        sb.AppendLine($"\"DisableBatching\" = \"{subDesc.disableBatchingTag}\"");
                    if (!string.IsNullOrEmpty(subDesc.CanUseSpriteAtlas))
                        sb.AppendLine($"\"CanUseSpriteAtlas\" = \"{subDesc.CanUseSpriteAtlas}\"");
                    if (!string.IsNullOrEmpty(subDesc.IgnoreProjector))
                        sb.AppendLine($"\"IgnoreProjector\" = \"{subDesc.IgnoreProjector}\"");
                    if (!string.IsNullOrEmpty(subDesc.PreviewType))
                        sb.AppendLine($"\"PreviewType\" = \"{subDesc.PreviewType}\"");
                    if (!string.IsNullOrEmpty(subDesc.customTags))
                        sb.AppendLines(subDesc.customTags);
                }

                if (subDesc.passes != null)
                {
                    foreach (var passItem in subDesc.passes)
                    {
                        if (passItem == null)
                            continue;
                        var pass = passItem.descriptor;
                        var activeFields = CollectActiveFields(parsed, target, pass);
                        if (!EvaluateFieldConditions(passItem.fieldConditions, activeFields))
                            continue;

                        string passText = GeneratePass(parsed, target, pass, activeFields, onDep, allInlineTextures);
                        if (!string.IsNullOrEmpty(passText))
                            sb.AppendLines(passText);
                    }
                }
            }
            return sb.ToString();
        }

        private static HashSet<string> CollectActiveFields(ParsedGraph parsed, Target target, PassDescriptor pass)
        {
            var active = new HashSet<string>(StringComparer.Ordinal);

            void AddField(FieldDescriptor f)
            {
                if (f == null || string.IsNullOrEmpty(f.name)) return;
                if (!string.IsNullOrEmpty(f.tag))
                    active.Add(f.tag + "." + f.name);
                active.Add(f.name);
            }

            AddField(Fields.GraphVFX);
            AddField(Fields.GraphVertex);
            AddField(Fields.GraphPixel);

            var currentBlocks = BuildBlockFieldDescriptors(parsed);
            var activeBlockCtx = new TargetActiveBlockContext(currentBlocks, pass);
            try { target.GetActiveBlocks(ref activeBlockCtx); } catch { }

            var activeBlockPairs = new List<(BlockFieldDescriptor descriptor, bool isDefaultValue)>();
            var connectedBlocks = new List<BlockFieldDescriptor>();
            for (int i = 0; i < currentBlocks.Count; i++)
            {
                var blk = currentBlocks[i];
                AddField(blk);
                activeBlockPairs.Add((blk, false));
                connectedBlocks.Add(blk);
            }
            for (int i = 0; i < activeBlockCtx.activeBlocks.Count; i++)
                AddField(activeBlockCtx.activeBlocks[i]);

            var fieldCtx = new TargetFieldContext(pass, activeBlockPairs, connectedBlocks, hasDotsProperties: false);
            try { target.GetFields(ref fieldCtx); } catch { }
            for (int i = 0; i < fieldCtx.conditionalFields.Count; i++)
            {
                var cf = fieldCtx.conditionalFields[i];
                if (cf.condition && cf.field != null)
                    AddField(cf.field);
            }

            if (pass.requiredFields != null)
            {
                foreach (var rf in pass.requiredFields)
                    AddField(rf.field);
            }

            // Always enable core attributes, varyings, and surface/vertex inputs that VFX & graphs use
            AddField(StructFields.Attributes.positionOS);
            AddField(StructFields.Attributes.normalOS);
            AddField(StructFields.Attributes.tangentOS);
            AddField(StructFields.Attributes.uv0);
            AddField(StructFields.Attributes.uv1);
            AddField(StructFields.Attributes.color);
            AddField(StructFields.Attributes.vertexID);
            AddField(StructFields.Attributes.instanceID);

            AddField(StructFields.Varyings.positionCS);
            AddField(StructFields.Varyings.positionWS);
            AddField(StructFields.Varyings.normalWS);
            AddField(StructFields.Varyings.tangentWS);
            AddField(StructFields.Varyings.texCoord0);
            AddField(StructFields.Varyings.texCoord1);
            AddField(StructFields.Varyings.color);
            AddField(StructFields.Varyings.screenPosition);
            AddField(StructFields.Varyings.instanceID);

            AddField(StructFields.SurfaceDescriptionInputs.ObjectSpacePosition);
            AddField(StructFields.SurfaceDescriptionInputs.WorldSpacePosition);
            AddField(StructFields.SurfaceDescriptionInputs.AbsoluteWorldSpacePosition);
            AddField(StructFields.SurfaceDescriptionInputs.ObjectSpaceNormal);
            AddField(StructFields.SurfaceDescriptionInputs.WorldSpaceNormal);
            AddField(StructFields.SurfaceDescriptionInputs.ObjectSpaceTangent);
            AddField(StructFields.SurfaceDescriptionInputs.WorldSpaceTangent);
            AddField(StructFields.SurfaceDescriptionInputs.WorldSpaceBiTangent);
            AddField(StructFields.SurfaceDescriptionInputs.WorldSpaceViewDirection);
            AddField(StructFields.SurfaceDescriptionInputs.ScreenPosition);
            AddField(StructFields.SurfaceDescriptionInputs.NDCPosition);
            AddField(StructFields.SurfaceDescriptionInputs.PixelPosition);
            AddField(StructFields.SurfaceDescriptionInputs.uv0);
            AddField(StructFields.SurfaceDescriptionInputs.uv1);
            AddField(StructFields.SurfaceDescriptionInputs.VertexColor);
            AddField(StructFields.SurfaceDescriptionInputs.TimeParameters);
            AddField(StructFields.SurfaceDescriptionInputs.FaceSign);

            // Propagate field dependencies to fixed point
            if (pass.fieldDependencies != null)
            {
                bool changed = true;
                int guard = 0;
                while (changed && guard++ < 16)
                {
                    changed = false;
                    foreach (var depItem in pass.fieldDependencies)
                    {
                        var dep = depItem.dependency;
                        if (dep.field == null || dep.dependsOn == null)
                            continue;
                        string fk = string.IsNullOrEmpty(dep.field.tag) ? dep.field.name : dep.field.tag + "." + dep.field.name;
                        if (active.Contains(fk))
                        {
                            string dk = string.IsNullOrEmpty(dep.dependsOn.tag) ? dep.dependsOn.name : dep.dependsOn.tag + "." + dep.dependsOn.name;
                            if (active.Add(dk))
                            {
                                active.Add(dep.dependsOn.name);
                                changed = true;
                            }
                        }
                    }
                }
            }

            return active;
        }

        private static List<BlockFieldDescriptor> BuildBlockFieldDescriptors(ParsedGraph parsed)
        {
            var list = new List<BlockFieldDescriptor>();
            void MapBlock(ParsedNode blk)
            {
                string d = blk?.SerializedDescriptor ?? string.Empty;
                switch (d)
                {
                    case "VertexDescription.Position": list.Add(BlockFields.VertexDescription.Position); break;
                    case "VertexDescription.Normal": list.Add(BlockFields.VertexDescription.Normal); break;
                    case "VertexDescription.Tangent": list.Add(BlockFields.VertexDescription.Tangent); break;
                    case "SurfaceDescription.BaseColor": list.Add(BlockFields.SurfaceDescription.BaseColor); break;
                    case "SurfaceDescription.SpriteColor": list.Add(BlockFields.SurfaceDescriptionLegacy.SpriteColor); break;
                    case "SurfaceDescription.NormalTS": list.Add(BlockFields.SurfaceDescription.NormalTS); break;
                    case "SurfaceDescription.NormalOS": list.Add(BlockFields.SurfaceDescription.NormalOS); break;
                    case "SurfaceDescription.NormalWS": list.Add(BlockFields.SurfaceDescription.NormalWS); break;
                    case "SurfaceDescription.Emission": list.Add(BlockFields.SurfaceDescription.Emission); break;
                    case "SurfaceDescription.Metallic": list.Add(BlockFields.SurfaceDescription.Metallic); break;
                    case "SurfaceDescription.Specular": list.Add(BlockFields.SurfaceDescription.Specular); break;
                    case "SurfaceDescription.Smoothness": list.Add(BlockFields.SurfaceDescription.Smoothness); break;
                    case "SurfaceDescription.Occlusion": list.Add(BlockFields.SurfaceDescription.Occlusion); break;
                    case "SurfaceDescription.Alpha": list.Add(BlockFields.SurfaceDescription.Alpha); break;
                    case "SurfaceDescription.AlphaClipThreshold": list.Add(BlockFields.SurfaceDescription.AlphaClipThreshold); break;
                    case "SurfaceDescription.CoatMask": list.Add(BlockFields.SurfaceDescription.CoatMask); break;
                    case "SurfaceDescription.CoatSmoothness": list.Add(BlockFields.SurfaceDescription.CoatSmoothness); break;
                }
            }
            for (int i = 0; i < parsed.VertexBlocks.Count; i++) MapBlock(parsed.VertexBlocks[i]);
            for (int i = 0; i < parsed.FragmentBlocks.Count; i++) MapBlock(parsed.FragmentBlocks[i]);
            return list;
        }

        private static bool EvaluateFieldConditions(FieldCondition[] conditions, HashSet<string> activeFields)
        {
            if (conditions == null || conditions.Length == 0)
                return true;
            for (int i = 0; i < conditions.Length; i++)
            {
                var c = conditions[i];
                if (c == null || c.field == null) continue;
                string key = string.IsNullOrEmpty(c.field.tag) ? c.field.name : c.field.tag + "." + c.field.name;
                bool isSet = activeFields.Contains(key) || activeFields.Contains(c.field.name);
                if (isSet != c.condition)
                    return false;
            }
            return true;
        }

        private static string GeneratePass(
            ParsedGraph parsed,
            Target target,
            PassDescriptor pass,
            HashSet<string> activeFields,
            Action<string> onDep,
            Dictionary<string, (string guid, ValueKind kind)> allInlineTextures)
        {
            bool is2DPass = string.Equals(pass.lightMode, "Universal2D", StringComparison.Ordinal) ||
                            string.Equals(pass.lightMode, "NormalsRendering", StringComparison.Ordinal) ||
                            (pass.displayName != null && pass.displayName.IndexOf("Sprite", StringComparison.OrdinalIgnoreCase) >= 0);

            // Evaluate vertex & fragment stages via ShaderGraphEvaluator
            var vCtx = new EvalContext(parsed, EvalStage.Vertex, "sgv", null, onDep);
            var fCtx = new EvalContext(parsed, EvalStage.Fragment, "sgf", null, onDep);

            string vPosExpr = EvaluateBlockOrDefault(vCtx, parsed.VertexBlocks, "VertexDescription.Position", ValueKind.Float3, "sg_PositionOS");
            string vNormExpr = EvaluateBlockOrDefault(vCtx, parsed.VertexBlocks, "VertexDescription.Normal", ValueKind.Float3, "sg_NormalOS");
            string vTangExpr = EvaluateBlockOrDefault(vCtx, parsed.VertexBlocks, "VertexDescription.Tangent", ValueKind.Float3, "sg_TangentOS");

            string fBaseColorExpr = "float3(1.0, 1.0, 1.0)";
            string fAlphaExpr = "1.0";
            var spriteColorBlk = ShaderGraphCodeGenerator.FindBlock(parsed.FragmentBlocks, "SurfaceDescription.SpriteColor");
            var baseColorBlk = ShaderGraphCodeGenerator.FindBlock(parsed.FragmentBlocks, "SurfaceDescription.BaseColor");
            var alphaBlk = ShaderGraphCodeGenerator.FindBlock(parsed.FragmentBlocks, "SurfaceDescription.Alpha");
            if (spriteColorBlk != null && baseColorBlk == null && alphaBlk == null)
            {
                var sc = ShaderGraphEvaluator.EvaluateBlockInput(fCtx, spriteColorBlk, ValueKind.Float4, EvalValue.FromExpr("float4(1.0, 1.0, 1.0, 1.0)", ValueKind.Float4));
                string tmp = fCtx.NextTemp("sc");
                fCtx.Statements.Add($"float4 {tmp} = {sc.Expr};");
                fBaseColorExpr = $"{tmp}.rgb";
                fAlphaExpr = $"{tmp}.a";
            }
            else
            {
                if (baseColorBlk != null)
                    fBaseColorExpr = ShaderGraphEvaluator.EvaluateBlockInput(fCtx, baseColorBlk, ValueKind.Float3, EvalValue.FromExpr("float3(1.0, 1.0, 1.0)", ValueKind.Float3)).Expr;
                else if (spriteColorBlk != null)
                    fBaseColorExpr = ShaderGraphEvaluator.EvaluateBlockInput(fCtx, spriteColorBlk, ValueKind.Float3, EvalValue.FromExpr("float3(1.0, 1.0, 1.0)", ValueKind.Float3)).Expr;
                if (alphaBlk != null)
                    fAlphaExpr = ShaderGraphEvaluator.EvaluateBlockInput(fCtx, alphaBlk, ValueKind.Float1, EvalValue.FromExpr("1.0", ValueKind.Float1)).Expr;
            }
            string fAlphaClipExpr = EvaluateBlockOrDefault(fCtx, parsed.FragmentBlocks, "SurfaceDescription.AlphaClipThreshold", ValueKind.Float1, "0.5");
            string fNormalTSExpr = EvaluateBlockOrDefault(fCtx, parsed.FragmentBlocks, "SurfaceDescription.NormalTS", ValueKind.Float3, "float3(0.0, 0.0, 1.0)");
            string fNormalWSExpr = EvaluateBlockOrDefault(fCtx, parsed.FragmentBlocks, "SurfaceDescription.NormalWS", ValueKind.Float3, "sg_NormalWS");
            string fNormalOSExpr = EvaluateBlockOrDefault(fCtx, parsed.FragmentBlocks, "SurfaceDescription.NormalOS", ValueKind.Float3, "sg_NormalOS");
            string fEmissionExpr = EvaluateBlockOrDefault(fCtx, parsed.FragmentBlocks, "SurfaceDescription.Emission", ValueKind.Float3, "float3(0.0, 0.0, 0.0)");
            string fMetallicExpr = EvaluateBlockOrDefault(fCtx, parsed.FragmentBlocks, "SurfaceDescription.Metallic", ValueKind.Float1, "0.0");
            string fSpecularExpr = EvaluateBlockOrDefault(fCtx, parsed.FragmentBlocks, "SurfaceDescription.Specular", ValueKind.Float3, "float3(0.5, 0.5, 0.5)");
            string fSmoothnessExpr = EvaluateBlockOrDefault(fCtx, parsed.FragmentBlocks, "SurfaceDescription.Smoothness", ValueKind.Float1, "0.5");
            string fOcclusionExpr = EvaluateBlockOrDefault(fCtx, parsed.FragmentBlocks, "SurfaceDescription.Occlusion", ValueKind.Float1, "1.0");
            string fSpriteMaskExpr = EvaluateBlockOrDefault(fCtx, parsed.FragmentBlocks, "SurfaceDescription.SpriteMask", ValueKind.Float4, "float4(1.0, 1.0, 1.0, 1.0)");

            if (vCtx.NeedsUv2 || fCtx.NeedsUv2) { activeFields.Add("Attributes.uv2"); activeFields.Add("Varyings.texCoord2"); activeFields.Add("SurfaceDescriptionInputs.uv2"); }
            if (vCtx.NeedsUv3 || fCtx.NeedsUv3) { activeFields.Add("Attributes.uv3"); activeFields.Add("Varyings.texCoord3"); activeFields.Add("SurfaceDescriptionInputs.uv3"); }
            if (fCtx.NeedsFrontFace) { activeFields.Add("Varyings.cullFace"); activeFields.Add("SurfaceDescriptionInputs.FaceSign"); }

            foreach (var kv in vCtx.InlineTextureProps) if (!allInlineTextures.ContainsKey(kv.Key)) allInlineTextures[kv.Key] = kv.Value;
            foreach (var kv in fCtx.InlineTextureProps) if (!allInlineTextures.ContainsKey(kv.Key)) allInlineTextures[kv.Key] = kv.Value;

            // Collect additionalCommands into splice dictionary
            var splices = new Dictionary<string, string>(StringComparer.Ordinal);
            var combinedVfxCommands = new StringBuilder();
            if (pass.additionalCommands != null)
            {
                foreach (var cmd in pass.additionalCommands)
                {
                    if (string.IsNullOrEmpty(cmd.token))
                        continue;
                    string content = cmd.content ?? string.Empty;
                    if (splices.TryGetValue(cmd.token, out var existing) && !string.IsNullOrEmpty(existing))
                        splices[cmd.token] = existing + "\n" + content;
                    else
                        splices[cmd.token] = content;
                    combinedVfxCommands.AppendLine(content);
                }
            }
            string allVfxCmdText = combinedVfxCommands.ToString();

            // Build all standard ShaderGraph splice blocks
            var vfxFragProps = CollectVfxFragmentProperties(parsed, splices, allVfxCmdText);
            splices["PassName"] = !string.IsNullOrEmpty(pass.displayName) ? $"Name \"{pass.displayName}\"" : string.Empty;
            splices["LightMode"] = !string.IsNullOrEmpty(pass.lightMode) ? $"\"LightMode\" = \"{pass.lightMode}\"" : string.Empty;
            splices["PassTags"] = splices["LightMode"];
            splices["RenderState"] = BuildRenderStateSplice(pass, activeFields);
            splices["PassPragmas"] = BuildPragmasSplice(pass, activeFields);
            splices["PassKeywords"] = BuildKeywordsSplice(pass, parsed, vCtx, fCtx, activeFields);
            splices["PassDefines"] = BuildDefinesSplice(pass, activeFields);
            string preGraphInc = BuildIncludesSplice(pass, IncludeLocation.Pregraph, activeFields);
            if (is2DPass && !string.IsNullOrWhiteSpace(preGraphInc) &&
                preGraphInc.IndexOf("LightingUtility.hlsl", StringComparison.OrdinalIgnoreCase) < 0)
            {
                bool hasSortingLayerTex = false;
                for (int pi = 0; pi < parsed.Properties.Count; pi++)
                {
                    if (parsed.Properties[pi].ReferenceName == "_CameraSortingLayerTexture")
                    {
                        hasSortingLayerTex = true;
                        break;
                    }
                }
                if (hasSortingLayerTex)
                    preGraphInc = preGraphInc.TrimEnd() + "\n#include \"Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/LightingUtility.hlsl\"";
            }
            splices["PreGraphIncludes"] = preGraphInc;
            splices["PostGraphIncludes"] = BuildIncludesSplice(pass, IncludeLocation.Postgraph, activeFields);
            splices["GraphProperties"] = BuildGraphPropertiesSplice(parsed, vCtx, fCtx, is2DPass, allVfxCmdText, vfxFragProps);
            splices["GraphDefines"] = "#define HAVE_VFX_MODIFICATION 1";
            splices["GraphFunctions"] = BuildGraphFunctionsSplice(vCtx, fCtx);

            var validVertexSet = CollectValidBlockNames(pass.validVertexBlocks);
            var validPixelSet = CollectValidBlockNames(pass.validPixelBlocks);

            splices["GraphVertex"] = BuildGraphVertexSplice(vCtx, validVertexSet, vPosExpr, vNormExpr, vTangExpr);
            splices["GraphPixel"] = BuildGraphPixelSplice(
                fCtx, validPixelSet, parsed, vfxFragProps,
                fBaseColorExpr, fAlphaExpr, fAlphaClipExpr,
                fNormalTSExpr, fNormalWSExpr, fNormalOSExpr,
                fEmissionExpr, fMetallicExpr, fSpecularExpr,
                fSmoothnessExpr, fOcclusionExpr, fSpriteMaskExpr);

            BuildStructSplices(pass, activeFields, splices, splices["PassDefines"], vfxFragProps);
            splices["VertexDescriptionInputsBody"] = BuildVertexInputsBody(activeFields);
            splices["SurfaceDescriptionInputsBody"] = BuildSurfaceInputsBody(activeFields, splices);

            // Try expanding pass.passTemplatePath when it exists AND is a full template (not our minimal PassMesh stub)
            string templateDiskPath = ShaderGraphEvaluator.ResolveAssetDiskPath(pass.passTemplatePath);
            if (!string.IsNullOrEmpty(templateDiskPath))
            {
                string rawTemplate = File.ReadAllText(templateDiskPath, Encoding.UTF8);
                bool hasGraphPipelineTokens =
                    rawTemplate.Contains("$splice(GraphPixel)") ||
                    rawTemplate.Contains("$splice(VFXDefines)") ||
                    rawTemplate.Contains("$include(") ||
                    rawTemplate.Contains("BuildSurfaceDescriptionInputs");

                if (hasGraphPipelineTokens)
                {
                    var searchDirs = new List<string>();
                    if (pass.sharedTemplateDirectories != null)
                        searchDirs.AddRange(pass.sharedTemplateDirectories);
                    var defDirs = GenerationUtils.GetDefaultSharedTemplateDirectories();
                    if (defDirs != null)
                        searchDirs.AddRange(defDirs);

                    string expanded = ExpandTemplate(rawTemplate, pass, activeFields, splices, searchDirs, 0);
                    if (!string.IsNullOrWhiteSpace(expanded))
                    {
                        expanded = PostProcessExpandedVfxPass(expanded, pass, splices);
                        return expanded;
                    }
                }
            }

            // Clean-room complete VFX Pass synthesis (for minimal templates or synthetic targets)
            return EmitCleanRoomVfxPass(pass, activeFields, splices, is2DPass);
        }

        private static string EvaluateBlockOrDefault(EvalContext ctx, List<ParsedNode> blocks, string descriptor, ValueKind kind, string fallbackExpr)
        {
            var blk = ShaderGraphCodeGenerator.FindBlock(blocks, descriptor);
            if (blk == null)
                return fallbackExpr;
            return ShaderGraphEvaluator.EvaluateBlockInput(ctx, blk, kind, EvalValue.FromExpr(fallbackExpr, kind)).Expr;
        }

        private static HashSet<string> CollectValidBlockNames(BlockFieldDescriptor[] blocks)
        {
            if (blocks == null || blocks.Length == 0)
                return null;
            var set = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < blocks.Length; i++)
            {
                if (blocks[i] != null && !string.IsNullOrEmpty(blocks[i].name))
                    set.Add(blocks[i].name);
            }
            return set;
        }

        private static string BuildRenderStateSplice(PassDescriptor pass, HashSet<string> activeFields)
        {
            var sb = new StringBuilder();
            if (pass.renderStates != null)
            {
                foreach (var item in pass.renderStates)
                {
                    if (item == null || !EvaluateFieldConditions(item.fieldConditions, activeFields))
                        continue;
                    if (!string.IsNullOrWhiteSpace(item.descriptor.value))
                        sb.AppendLine(item.descriptor.value);
                }
            }
            return sb.ToString().TrimEnd();
        }

        private static bool IsConflictingVfxPragma(string pragmaValue)
        {
            if (string.IsNullOrWhiteSpace(pragmaValue))
                return false;
            for (int i = 0; i < s_ConflictingVfxInstancingPragmas.Length; i++)
            {
                if (pragmaValue.IndexOf(s_ConflictingVfxInstancingPragmas[i], StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }

        private static string BuildPragmasSplice(PassDescriptor pass, HashSet<string> activeFields)
        {
            var sb = new StringBuilder();
            bool hasVertex = false;
            bool hasFragment = false;
            bool hasTarget = false;

            if (pass.pragmas != null)
            {
                foreach (var item in pass.pragmas)
                {
                    if (item == null || !EvaluateFieldConditions(item.fieldConditions, activeFields))
                        continue;
                    string val = item.descriptor.value?.Trim();
                    if (string.IsNullOrEmpty(val) || IsConflictingVfxPragma(val))
                        continue;
                    if (val.StartsWith("vertex ", StringComparison.Ordinal))
                    {
                        hasVertex = true;
                        // Ensure VFX vertex entry point is VertVFX
                        sb.AppendLine("#pragma vertex VertVFX");
                        continue;
                    }
                    if (val.StartsWith("fragment ", StringComparison.Ordinal))
                        hasFragment = true;
                    if (val.StartsWith("target ", StringComparison.Ordinal))
                        hasTarget = true;
                    sb.AppendLine("#pragma " + val);
                }
            }

            if (!hasTarget) sb.Insert(0, "#pragma target 4.5\n");
            if (!hasVertex) sb.AppendLine("#pragma vertex VertVFX");
            if (!hasFragment) sb.AppendLine("#pragma fragment frag");
            return sb.ToString().TrimEnd();
        }

        private static string BuildKeywordsSplice(
            PassDescriptor pass,
            ParsedGraph parsed,
            EvalContext vCtx,
            EvalContext fCtx,
            HashSet<string> activeFields)
        {
            using var sb = new ShaderStringBuilder();
            var emitted = new HashSet<string>(StringComparer.Ordinal);

            if (pass.keywords != null)
            {
                foreach (var item in pass.keywords)
                {
                    if (item == null || !EvaluateFieldConditions(item.fieldConditions, activeFields))
                        continue;
                    var kw = item.descriptor;
                    if (!string.IsNullOrEmpty(kw.referenceName) && emitted.Add(kw.referenceName))
                        kw.AppendKeywordDeclarationStrings(sb);
                }
            }

            void EmitParsedKeywords(List<ParsedKeyword> list)
            {
                if (list == null) return;
                for (int i = 0; i < list.Count; i++)
                {
                    var kw = list[i];
                    if (kw == null || kw.KeywordDefinition == 2 || string.IsNullOrEmpty(kw.ReferenceName))
                        continue;
                    if (!emitted.Add(kw.ReferenceName))
                        continue;
                    string directive = kw.KeywordDefinition == 1
                        ? (kw.KeywordScope == 0 ? "#pragma multi_compile_local" : "#pragma multi_compile")
                        : (kw.KeywordScope == 0 ? "#pragma shader_feature_local" : "#pragma shader_feature");
                    if (kw.KeywordType == 0)
                        sb.AppendLine($"{directive} _ {kw.ReferenceName}");
                    else if (kw.Entries.Count > 0)
                    {
                        var line = new StringBuilder(directive);
                        for (int e = 0; e < kw.Entries.Count; e++)
                            line.Append(' ').Append(kw.ReferenceName).Append('_').Append(kw.Entries[e].referenceName);
                        sb.AppendLine(line.ToString());
                    }
                }
            }

            EmitParsedKeywords(parsed.Keywords);
            EmitParsedKeywords(vCtx?.RequiredSubGraphKeywords);
            EmitParsedKeywords(fCtx?.RequiredSubGraphKeywords);
            return sb.ToString().TrimEnd();
        }

        private static string BuildDefinesSplice(PassDescriptor pass, HashSet<string> activeFields)
        {
            var sb = new StringBuilder();
            var emitted = new HashSet<string>(StringComparer.Ordinal);

            void EmitDefine(string def)
            {
                if (string.IsNullOrWhiteSpace(def)) return;
                string trimmed = def.Trim();
                if (emitted.Add(trimmed))
                    sb.AppendLine("#define " + trimmed);
            }

            EmitDefine("HAVE_VFX_MODIFICATION");

            if (pass.defines != null)
            {
                foreach (var item in pass.defines)
                {
                    if (item == null || !EvaluateFieldConditions(item.fieldConditions, activeFields))
                        continue;
                    var desc = item.descriptor;
                    if (string.IsNullOrEmpty(desc.referenceName))
                        continue;
                    if (desc.type == KeywordType.Boolean)
                    {
                        if (item.index != 0)
                            EmitDefine(desc.referenceName + " 1");
                    }
                    else if (desc.entries != null && item.index >= 0 && item.index < desc.entries.Length)
                    {
                        EmitDefine($"{desc.referenceName}_{desc.entries[item.index].referenceName} 1");
                    }
                }
            }

            if (pass.requiredFields != null)
            {
                foreach (var rf in pass.requiredFields)
                {
                    if (rf.field != null && !string.IsNullOrEmpty(rf.field.define))
                        EmitDefine(rf.field.define);
                }
            }

            // Emit struct field defines for active fields
            if (pass.structs != null)
            {
                foreach (var sItem in pass.structs)
                {
                    if (sItem == null || !EvaluateFieldConditions(sItem.fieldConditions, activeFields))
                        continue;
                    var fields = sItem.descriptor.fields;
                    if (fields == null) continue;
                    for (int i = 0; i < fields.Length; i++)
                    {
                        var f = fields[i];
                        if (f == null || string.IsNullOrEmpty(f.define)) continue;
                        if (IsStructFieldActive(sItem.descriptor.name, f, activeFields))
                            EmitDefine(f.define);
                    }
                }
            }

            return sb.ToString().TrimEnd();
        }

        private static string BuildIncludesSplice(PassDescriptor pass, IncludeLocation location, HashSet<string> activeFields)
        {
            var sb = new StringBuilder();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            if (pass.includes != null)
            {
                foreach (var inc in pass.includes)
                {
                    if (inc == null || inc.location != location || string.IsNullOrWhiteSpace(inc.value))
                        continue;
                    if (!EvaluateFieldConditions(inc.fieldConditions, activeFields))
                        continue;
                    if (!seen.Add(inc.value))
                        continue;
                    string directive = inc.shouldIncludeWithPragmas ? "#include_with_pragmas" : "#include";
                    sb.AppendLine($"{directive} \"{inc.value}\"");
                }
            }
            return sb.ToString().TrimEnd();
        }

        private static bool IsDeclaredInVfxBuffer(string vfxText, string refName)
        {
            if (string.IsNullOrEmpty(vfxText) || string.IsNullOrEmpty(refName))
                return false;
            return vfxText.Contains($" {refName};") ||
                   vfxText.Contains($"({refName})") ||
                   vfxText.Contains($"\t{refName};") ||
                   vfxText.Contains($" {refName} =");
        }

        private static List<ParsedProperty> CollectVfxFragmentProperties(
            ParsedGraph parsed,
            Dictionary<string, string> splices,
            string allVfxCmdText)
        {
            var result = new List<ParsedProperty>();
            if (parsed == null || parsed.Properties == null)
                return result;

            splices.TryGetValue("FragInputsVFX", out var fragInputsVfx);
            splices.TryGetValue("VFXSetFragInputs", out var setFragInputs);
            splices.TryGetValue("VFXPixelPropertiesAssign", out var pixelAssign);
            string combinedFrag = (fragInputsVfx ?? string.Empty) + "\n" + (setFragInputs ?? string.Empty) + "\n" + (pixelAssign ?? string.Empty);

            for (int i = 0; i < parsed.Properties.Count; i++)
            {
                var p = parsed.Properties[i];
                if (p == null || string.IsNullOrEmpty(p.ReferenceName))
                    continue;
                if (p.Kind == ValueKind.Texture2D || p.Kind == ValueKind.Texture2DArray ||
                    p.Kind == ValueKind.Texture3D || p.Kind == ValueKind.Cubemap ||
                    p.Kind == ValueKind.SamplerState)
                    continue;
                if (IsDeclaredInVfxBuffer(combinedFrag, p.ReferenceName) ||
                    combinedFrag.Contains("." + p.ReferenceName))
                {
                    result.Add(p);
                }
            }
            return result;
        }

        private static string PostProcessExpandedVfxPass(
            string expanded,
            PassDescriptor pass,
            Dictionary<string, string> splices)
        {
            // Ensure Pass Name and LightMode Tags are present even if template used alternate tokens
            if (!string.IsNullOrEmpty(pass.lightMode) &&
                expanded.IndexOf("\"LightMode\"", StringComparison.Ordinal) < 0)
            {
                var tagsRx = new Regex(@"Tags\s*\{\s*\}", RegexOptions.Multiline);
                if (tagsRx.IsMatch(expanded))
                {
                    string namePrefix = !string.IsNullOrEmpty(pass.displayName)
                        ? $"Name \"{pass.displayName}\"\n    "
                        : string.Empty;
                    expanded = tagsRx.Replace(expanded, $"{namePrefix}Tags\n    {{\n        \"LightMode\" = \"{pass.lightMode}\"\n    }}", 1);
                }
            }

            // Ensure core structs + PackVaryings/UnpackVaryings are emitted before Graph section
            // Note: use word boundary so "struct AttributesElement" (from VFX) does not match "struct Attributes".
            if (!Regex.IsMatch(expanded, @"\bstruct\s+Attributes\b"))
            {
                var sb = new StringBuilder();
                if (splices.TryGetValue("Attributes", out var attrs) && !string.IsNullOrWhiteSpace(attrs)) sb.AppendLine(attrs);
                if (splices.TryGetValue("Varyings", out var varys) && !string.IsNullOrWhiteSpace(varys)) sb.AppendLine(varys);
                if (splices.TryGetValue("VertexDescriptionInputs", out var vdi) && !string.IsNullOrWhiteSpace(vdi)) sb.AppendLine(vdi);
                if (splices.TryGetValue("SurfaceDescriptionInputs", out var sdi) && !string.IsNullOrWhiteSpace(sdi)) sb.AppendLine(sdi);
                if (splices.TryGetValue("PackedVaryings", out var pv) && !string.IsNullOrWhiteSpace(pv)) sb.AppendLine(pv);
                if (splices.TryGetValue("PackVaryings", out var pack) && !string.IsNullOrWhiteSpace(pack)) sb.AppendLine(pack);
                if (splices.TryGetValue("UnpackVaryings", out var unpack) && !string.IsNullOrWhiteSpace(unpack)) sb.AppendLine(unpack);
                string structsBlock = sb.ToString();

                int anchor = expanded.IndexOf("// Graph Properties", StringComparison.Ordinal);
                if (anchor < 0) anchor = expanded.IndexOf("struct GraphProperties", StringComparison.Ordinal);
                if (anchor < 0) anchor = expanded.IndexOf("struct VertexDescription", StringComparison.Ordinal);
                if (anchor >= 0)
                    expanded = expanded.Insert(anchor, structsBlock + "\n");
            }

            // Ensure any additional pass.structs (such as VFX's InternalAttributesElement) are emitted before use
            if (pass.structs != null)
            {
                var extraSb = new StringBuilder();
                var emittedExtra = new HashSet<string>(StringComparer.Ordinal);
                foreach (var sItem in pass.structs)
                {
                    if (sItem == null) continue;
                    string sName = sItem.descriptor.name;
                    if (string.IsNullOrEmpty(sName) ||
                        sName == "Attributes" || sName == "Varyings" ||
                        sName == "VertexDescriptionInputs" || sName == "SurfaceDescriptionInputs" ||
                        sName == "PackedVaryings")
                        continue;
                    if (!emittedExtra.Add(sName))
                        continue;
                    if (!Regex.IsMatch(expanded, $@"\bstruct\s+{Regex.Escape(sName)}\b") &&
                        splices.TryGetValue(sName, out var sDef) && !string.IsNullOrWhiteSpace(sDef))
                    {
                        extraSb.AppendLine(sDef);
                    }
                }
                if (extraSb.Length > 0)
                {
                    int anchor = expanded.IndexOf("struct AttributesElement", StringComparison.Ordinal);
                    if (anchor < 0) anchor = expanded.IndexOf("// Graph Properties", StringComparison.Ordinal);
                    if (anchor >= 0)
                        expanded = expanded.Insert(anchor, extraSb.ToString() + "\n");
                }
            }

            return expanded;
        }

        private static string BuildGraphPropertiesSplice(
            ParsedGraph parsed,
            EvalContext vCtx,
            EvalContext fCtx,
            bool is2DPass,
            string vfxCmdText,
            List<ParsedProperty> vfxFragProps)
        {
            using var sb = new ShaderStringBuilder();
            var declaredTex = new HashSet<string>(ShaderGraphCodeGenerator.s_UrpBuiltinTextures, StringComparer.Ordinal);
            var declaredSamplers = new HashSet<string>(StringComparer.Ordinal);
            foreach (var bt in declaredTex)
                declaredSamplers.Add("sampler" + bt);
            var declaredUnif = new HashSet<string>(ShaderGraphCodeGenerator.s_UrpBuiltinUniforms, StringComparer.Ordinal);

            var inlineSamplers = new HashSet<string>(StringComparer.Ordinal);
            var inlineTextures = new Dictionary<string, (string guid, ValueKind kind)>(StringComparer.Ordinal);
            void Collect(EvalContext c)
            {
                if (c == null) return;
                foreach (var s in c.RequiredInlineSamplers) inlineSamplers.Add(s);
                foreach (var kv in c.InlineTextureProps)
                    if (!inlineTextures.ContainsKey(kv.Key)) inlineTextures[kv.Key] = kv.Value;
            }
            Collect(vCtx);
            Collect(fCtx);

            // Declare textures/samplers not already declared by VFX parameter buffer
            for (int i = 0; i < parsed.Properties.Count; i++)
            {
                var p = parsed.Properties[i];
                if (string.IsNullOrEmpty(p.ReferenceName) || IsDeclaredInVfxBuffer(vfxCmdText, p.ReferenceName))
                    continue;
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
                if (declaredTex.Add(kv.Key))
                {
                    string macro = kv.Value.kind == ValueKind.Cubemap ? "TEXTURECUBE"
                        : (kv.Value.kind == ValueKind.Texture3D ? "TEXTURE3D"
                        : (kv.Value.kind == ValueKind.Texture2DArray ? "TEXTURE2D_ARRAY" : "TEXTURE2D"));
                    sb.AppendLine($"{macro}({kv.Key});");
                    if (declaredSamplers.Add("sampler" + kv.Key))
                        sb.AppendLine($"SAMPLER(sampler{kv.Key});");
                }
            }

            foreach (var samp in inlineSamplers)
            {
                if (declaredSamplers.Add(samp))
                    sb.AppendLine($"SAMPLER({samp});");
            }

            // CBUFFER_START(UnityPerMaterial) for scalar/vector/matrix properties not declared in VFXParameterBuffer
            var cbuf = new List<string>();
            for (int i = 0; i < parsed.Properties.Count; i++)
            {
                var p = parsed.Properties[i];
                if (string.IsNullOrEmpty(p.ReferenceName)) continue;
                if (p.Kind == ValueKind.Texture2D)
                {
                    string st = p.ReferenceName + "_ST";
                    string ts = p.ReferenceName + "_TexelSize";
                    if (!IsDeclaredInVfxBuffer(vfxCmdText, st) && declaredUnif.Add(st)) cbuf.Add($"float4 {st};");
                    if (!IsDeclaredInVfxBuffer(vfxCmdText, ts) && declaredUnif.Add(ts)) cbuf.Add($"float4 {ts};");
                    continue;
                }
                if (IsDeclaredInVfxBuffer(vfxCmdText, p.ReferenceName) || !declaredUnif.Add(p.ReferenceName))
                    continue;
                switch (p.Kind)
                {
                    case ValueKind.Float1:
                    case ValueKind.Bool: cbuf.Add($"float {p.ReferenceName};"); break;
                    case ValueKind.Float2: cbuf.Add($"float2 {p.ReferenceName};"); break;
                    case ValueKind.Float3: cbuf.Add($"float3 {p.ReferenceName};"); break;
                    case ValueKind.Float4: cbuf.Add($"float4 {p.ReferenceName};"); break;
                    case ValueKind.Matrix2: cbuf.Add($"float2x2 {p.ReferenceName};"); break;
                    case ValueKind.Matrix3: cbuf.Add($"float3x3 {p.ReferenceName};"); break;
                    case ValueKind.Matrix4: cbuf.Add($"float4x4 {p.ReferenceName};"); break;
                }
            }
            if (cbuf.Count > 0)
            {
                sb.AppendLine("CBUFFER_START(UnityPerMaterial)");
                for (int i = 0; i < cbuf.Count; i++)
                    sb.AppendLine("    " + cbuf[i]);
                sb.AppendLine("CBUFFER_END");
            }

            // Declare struct GraphProperties used by VFX GetElementVertexProperties / GetElementPixelProperties
            sb.AppendLine("struct GraphProperties");
            using (sb.BlockSemicolonScope())
            {
                var emittedGp = new HashSet<string>(StringComparer.Ordinal);
                if (vfxFragProps != null)
                {
                    for (int i = 0; i < vfxFragProps.Count; i++)
                    {
                        var p = vfxFragProps[i];
                        if (emittedGp.Add(p.ReferenceName))
                            sb.AppendLine($"{ShaderGraphEvaluator.HlslType(p.Kind)} {p.ReferenceName};");
                    }
                }
                if (emittedGp.Count == 0)
                    sb.AppendLine("float _sg_vfx_dummy;");
            }

            return sb.ToString().TrimEnd();
        }

        private static string BuildGraphFunctionsSplice(EvalContext vCtx, EvalContext fCtx)
        {
            using var sb = new ShaderStringBuilder();
            var helpers = new HashSet<string>(StringComparer.Ordinal);
            var includes = new HashSet<string>(StringComparer.Ordinal);
            var seenDefs = new HashSet<string>(StringComparer.Ordinal);
            var defs = new List<string>();

            void Collect(EvalContext c)
            {
                if (c == null) return;
                foreach (var h in c.RequiredHelperBlocks) helpers.Add(h);
                foreach (var inc in c.RequiredCustomIncludes) includes.Add(inc);
                for (int i = 0; i < c.CustomFunctionDefs.Count; i++)
                    if (seenDefs.Add(c.CustomFunctionDefs[i])) defs.Add(c.CustomFunctionDefs[i]);
            }
            Collect(vCtx);
            Collect(fCtx);

            foreach (var inc in includes)
                sb.AppendLine($"#include_with_pragmas \"{inc}\"");

            ShaderGraphEvaluator.EmitRequestedHelpers(sb, helpers);

            for (int i = 0; i < defs.Count; i++)
                sb.AppendLines(defs[i]);

            return sb.ToString().TrimEnd();
        }

        private static string BuildGraphVertexSplice(
            EvalContext vCtx,
            HashSet<string> validBlocks,
            string posExpr,
            string normExpr,
            string tangExpr)
        {
            using var sb = new ShaderStringBuilder();
            sb.AppendLine("struct VertexDescription");
            using (sb.BlockSemicolonScope())
            {
                if (validBlocks == null || validBlocks.Contains("Position")) sb.AppendLine("float3 Position;");
                if (validBlocks == null || validBlocks.Contains("Normal")) sb.AppendLine("float3 Normal;");
                if (validBlocks == null || validBlocks.Contains("Tangent")) sb.AppendLine("float3 Tangent;");
            }
            sb.AppendLine("VertexDescription VertexDescriptionFunction(VertexDescriptionInputs IN)");
            using (sb.BlockScope())
            {
                sb.AppendLine("VertexDescription description = (VertexDescription)0;");
                sb.AppendLine("float3 sg_PositionOS = IN.ObjectSpacePosition;");
                sb.AppendLine("float3 sg_NormalOS = IN.ObjectSpaceNormal;");
                sb.AppendLine("float3 sg_TangentOS = IN.ObjectSpaceTangent;");
                sb.AppendLine("float3 sg_PositionWS = TransformObjectToWorld(sg_PositionOS);");
                sb.AppendLine("float3 sg_NormalWS = TransformObjectToWorldNormal(sg_NormalOS);");
                sb.AppendLine("float3 sg_TangentWS = TransformObjectToWorldDir(sg_TangentOS);");
                sb.AppendLine("float3 sg_BitangentWS = cross(sg_NormalWS, sg_TangentWS);");
                sb.AppendLine("float3x3 sg_TangentToWorld = float3x3(sg_TangentWS, sg_BitangentWS, sg_NormalWS);");
                sb.AppendLine("float3 sg_ViewDirWS = GetWorldSpaceNormalizeViewDir(sg_PositionWS);");
                sb.AppendLine("float4 sg_UV0 = float4(0.0, 0.0, 0.0, 0.0);");
                sb.AppendLine("float4 sg_UV1 = float4(0.0, 0.0, 0.0, 0.0);");
                if (vCtx.NeedsUv2) sb.AppendLine("float4 sg_UV2 = float4(0.0, 0.0, 0.0, 0.0);");
                if (vCtx.NeedsUv3) sb.AppendLine("float4 sg_UV3 = float4(0.0, 0.0, 0.0, 0.0);");
                sb.AppendLine("float4 sg_VertexColor = float4(1.0, 1.0, 1.0, 1.0);");
                sb.AppendLine("float4 sg_ScreenPosRaw = ComputeScreenPos(TransformWorldToHClip(sg_PositionWS), _ProjectionParams.x);");
                sb.AppendLine("float4 sg_ScreenPosNorm = float4(sg_ScreenPosRaw.xy / max(sg_ScreenPosRaw.w, 1e-5), sg_ScreenPosRaw.zw);");
                sb.AppendLine("float2 sg_NDCPos = sg_ScreenPosNorm.xy;");
                sb.AppendLine("float2 sg_PixelPos = sg_NDCPos * _ScaledScreenParams.xy;");

                for (int i = 0; i < vCtx.Statements.Count; i++)
                    sb.AppendLine(vCtx.Statements[i]);

                if (validBlocks == null || validBlocks.Contains("Position")) sb.AppendLine($"description.Position = {posExpr};");
                if (validBlocks == null || validBlocks.Contains("Normal")) sb.AppendLine($"description.Normal = {normExpr};");
                if (validBlocks == null || validBlocks.Contains("Tangent")) sb.AppendLine($"description.Tangent = {tangExpr};");
                sb.AppendLine("return description;");
            }
            sb.AppendLine("VertexDescription VertexDescriptionFunction(VertexDescriptionInputs IN, GraphProperties properties)");
            using (sb.BlockScope())
            {
                sb.AppendLine("return VertexDescriptionFunction(IN);");
            }
            return sb.ToString().TrimEnd();
        }

        private static string BuildGraphPixelSplice(
            EvalContext fCtx,
            HashSet<string> validBlocks,
            ParsedGraph parsed,
            List<ParsedProperty> vfxFragProps,
            string baseColorExpr,
            string alphaExpr,
            string alphaClipExpr,
            string normalTSExpr,
            string normalWSExpr,
            string normalOSExpr,
            string emissionExpr,
            string metallicExpr,
            string specularExpr,
            string smoothnessExpr,
            string occlusionExpr,
            string spriteMaskExpr)
        {
            bool Wants(string blockName) => validBlocks == null || validBlocks.Contains(blockName);

            using var sb = new ShaderStringBuilder();
            sb.AppendLine("struct SurfaceDescription");
            using (sb.BlockSemicolonScope())
            {
                if (Wants("BaseColor")) sb.AppendLine("float3 BaseColor;");
                if (Wants("NormalTS")) sb.AppendLine("float3 NormalTS;");
                if (Wants("NormalWS")) sb.AppendLine("float3 NormalWS;");
                if (Wants("NormalOS")) sb.AppendLine("float3 NormalOS;");
                if (Wants("Emission")) sb.AppendLine("float3 Emission;");
                if (Wants("Metallic")) sb.AppendLine("float Metallic;");
                if (Wants("Specular")) sb.AppendLine("float3 Specular;");
                if (Wants("Smoothness")) sb.AppendLine("float Smoothness;");
                if (Wants("Occlusion")) sb.AppendLine("float Occlusion;");
                if (Wants("Alpha")) sb.AppendLine("float Alpha;");
                if (Wants("AlphaClipThreshold")) sb.AppendLine("float AlphaClipThreshold;");
                if (Wants("SpriteMask")) sb.AppendLine("float4 SpriteMask;");
            }

            sb.AppendLine("SurfaceDescription SurfaceDescriptionFunction(SurfaceDescriptionInputs IN)");
            using (sb.BlockScope())
            {
                sb.AppendLine("SurfaceDescription surface = (SurfaceDescription)0;");
                if (vfxFragProps != null && vfxFragProps.Count > 0)
                {
                    var boundProps = new HashSet<string>(StringComparer.Ordinal);
                    for (int i = 0; i < vfxFragProps.Count; i++)
                    {
                        var p = vfxFragProps[i];
                        if (boundProps.Add(p.ReferenceName))
                            sb.AppendLine($"{ShaderGraphEvaluator.HlslType(p.Kind)} {p.ReferenceName} = IN.{p.ReferenceName};");
                    }
                }
                sb.AppendLine("float3 sg_PositionWS = IN.WorldSpacePosition;");
                sb.AppendLine("float3 sg_PositionOS = IN.ObjectSpacePosition;");
                sb.AppendLine("float3 sg_NormalWS = SafeNormalize(IN.WorldSpaceNormal);");
                sb.AppendLine("float3 sg_NormalOS = IN.ObjectSpaceNormal;");
                sb.AppendLine("float3 sg_TangentWS = SafeNormalize(IN.WorldSpaceTangent);");
                sb.AppendLine("float3 sg_TangentOS = IN.ObjectSpaceTangent;");
                sb.AppendLine("float3 sg_BitangentWS = SafeNormalize(IN.WorldSpaceBiTangent);");
                sb.AppendLine("float3x3 sg_TangentToWorld = float3x3(sg_TangentWS, sg_BitangentWS, sg_NormalWS);");
                sb.AppendLine("float3 sg_ViewDirWS = SafeNormalize(IN.WorldSpaceViewDirection);");
                sb.AppendLine("float4 sg_UV0 = IN.uv0;");
                sb.AppendLine("float4 sg_UV1 = IN.uv1;");
                if (fCtx.NeedsUv2) sb.AppendLine("float4 sg_UV2 = IN.uv2;");
                if (fCtx.NeedsUv3) sb.AppendLine("float4 sg_UV3 = IN.uv3;");
                sb.AppendLine("float4 sg_VertexColor = IN.VertexColor;");
                sb.AppendLine("float4 sg_ScreenPosRaw = IN.ScreenPosition;");
                sb.AppendLine("float4 sg_ScreenPosNorm = float4(IN.ScreenPosition.xy / max(IN.ScreenPosition.w, 1e-5), IN.ScreenPosition.zw);");
                sb.AppendLine("float2 sg_NDCPos = IN.NDCPosition;");
                sb.AppendLine("float2 sg_PixelPos = IN.PixelPosition;");
                sb.AppendLine("float sg_FogFactor = 1.0;");
                if (fCtx.NeedsFrontFace) sb.AppendLine("bool sg_IsFrontFace = (IN.FaceSign >= 0.0);");

                for (int i = 0; i < fCtx.Statements.Count; i++)
                    sb.AppendLine(fCtx.Statements[i]);

                if (Wants("BaseColor")) sb.AppendLine($"surface.BaseColor = {baseColorExpr};");
                if (Wants("NormalTS")) sb.AppendLine($"surface.NormalTS = {normalTSExpr};");
                if (Wants("NormalWS")) sb.AppendLine($"surface.NormalWS = {normalWSExpr};");
                if (Wants("NormalOS")) sb.AppendLine($"surface.NormalOS = {normalOSExpr};");
                if (Wants("Emission")) sb.AppendLine($"surface.Emission = {emissionExpr};");
                if (Wants("Metallic")) sb.AppendLine($"surface.Metallic = {metallicExpr};");
                if (Wants("Specular")) sb.AppendLine($"surface.Specular = {specularExpr};");
                if (Wants("Smoothness")) sb.AppendLine($"surface.Smoothness = {smoothnessExpr};");
                if (Wants("Occlusion")) sb.AppendLine($"surface.Occlusion = {occlusionExpr};");
                if (Wants("Alpha")) sb.AppendLine($"surface.Alpha = {alphaExpr};");
                if (Wants("AlphaClipThreshold")) sb.AppendLine($"surface.AlphaClipThreshold = {alphaClipExpr};");
                if (Wants("SpriteMask")) sb.AppendLine($"surface.SpriteMask = {spriteMaskExpr};");
                sb.AppendLine("return surface;");
            }
            sb.AppendLine("SurfaceDescription SurfaceDescriptionFunction(SurfaceDescriptionInputs IN, GraphProperties properties)");
            using (sb.BlockScope())
            {
                sb.AppendLine("return SurfaceDescriptionFunction(IN);");
            }
            return sb.ToString().TrimEnd();
        }

        private static bool IsStructFieldActive(string structName, FieldDescriptor f, HashSet<string> activeFields, string passDefinesText = null)
        {
            if (f == null || string.IsNullOrEmpty(f.name) || string.IsNullOrEmpty(f.type))
                return false;
            if (structName != "Attributes" && structName != "Varyings" &&
                structName != "VertexDescriptionInputs" && structName != "SurfaceDescriptionInputs" &&
                structName != "PackedVaryings")
                return true;
            if (f.subscriptOptions == StructFieldOptions.Static)
                return true;
            if (!string.IsNullOrEmpty(f.tag) && activeFields.Contains(f.tag + "." + f.name))
                return true;
            if (!string.IsNullOrEmpty(structName) && activeFields.Contains(structName + "." + f.name))
                return true;
            if (!string.IsNullOrEmpty(f.define) && !string.IsNullOrEmpty(passDefinesText) &&
                passDefinesText.IndexOf(f.define, StringComparison.Ordinal) >= 0)
                return true;
            // Always preserve custom VFX interpolator / transform fields and standard URP lighting varyings
            if (string.Equals(structName, "Varyings", StringComparison.Ordinal) &&
                (f.name.StartsWith("vfx", StringComparison.OrdinalIgnoreCase) ||
                 f.name.IndexOf("elementToWorld", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 f.name.IndexOf("worldToElement", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 f.name == "sh" || f.name == "vertexSH" ||
                 f.name == "fogFactorAndVertexLight" || f.name == "shadowCoord" ||
                 f.name == "staticLightmapUV" || f.name == "dynamicLightmapUV" ||
                 f.name == "probeOcclusion" ||
                 !string.IsNullOrEmpty(f.interpolation)))
                return true;
            return false;
        }

        private static void BuildStructSplices(
            PassDescriptor pass,
            HashSet<string> activeFields,
            Dictionary<string, string> splices,
            string passDefinesText,
            List<ParsedProperty> vfxFragProps)
        {
            var varyingsFields = new List<FieldDescriptor>();
            bool hasAttributes = false;
            bool hasVaryings = false;
            bool hasVDI = false;
            bool hasSDI = false;

            if (pass.structs != null)
            {
                foreach (var sItem in pass.structs)
                {
                    if (sItem == null || !EvaluateFieldConditions(sItem.fieldConditions, activeFields))
                        continue;
                    var desc = sItem.descriptor;
                    if (string.IsNullOrEmpty(desc.name))
                        continue;

                    using var sb = new ShaderStringBuilder();
                    sb.AppendLine($"struct {desc.name}");
                    using (sb.BlockSemicolonScope())
                    {
                        var emittedNames = new HashSet<string>(StringComparer.Ordinal);
                        if (desc.fields != null)
                        {
                            for (int i = 0; i < desc.fields.Length; i++)
                            {
                                var f = desc.fields[i];
                                if (!IsStructFieldActive(desc.name, f, activeFields, passDefinesText))
                                    continue;
                                if (!emittedNames.Add(f.name))
                                    continue;
                                if (desc.name == "Varyings")
                                    varyingsFields.Add(f);
                                EmitStructField(sb, f, includeSemantic: desc.name == "Attributes" || (desc.name == "Varyings" && !string.IsNullOrEmpty(f.semantic)));
                            }
                        }

                        // Ensure SurfaceDescriptionInputs has core fields referenced by SurfaceDescriptionFunction & VFX
                        if (desc.name == "SurfaceDescriptionInputs")
                        {
                            EnsureCoreSdiFields(sb, emittedNames, activeFields);
                            string fragVfx = splices.TryGetValue("FragInputsVFX", out var fv) ? (fv ?? string.Empty) : string.Empty;
                            if (!string.IsNullOrWhiteSpace(fragVfx))
                                AppendDeduplicatedStructLines(sb, fragVfx, emittedNames);
                            if (vfxFragProps != null)
                            {
                                for (int i = 0; i < vfxFragProps.Count; i++)
                                {
                                    var p = vfxFragProps[i];
                                    if (emittedNames.Add(p.ReferenceName))
                                        sb.AppendLine($"{ShaderGraphEvaluator.HlslType(p.Kind)} {p.ReferenceName};");
                                }
                            }
                        }
                        if (desc.name == "VertexDescriptionInputs")
                        {
                            EnsureCoreVdiFields(sb, emittedNames);
                        }
                    }

                    splices[desc.name] = sb.ToString().TrimEnd();
                    if (desc.name == "Attributes") hasAttributes = true;
                    else if (desc.name == "Varyings") hasVaryings = true;
                    else if (desc.name == "VertexDescriptionInputs") hasVDI = true;
                    else if (desc.name == "SurfaceDescriptionInputs") hasSDI = true;
                }
            }

            if (!hasAttributes)
            {
                splices["Attributes"] =
                    "struct Attributes\n{\n" +
                    "    float3 positionOS : POSITION;\n" +
                    "    float3 normalOS : NORMAL;\n" +
                    "    float4 tangentOS : TANGENT;\n" +
                    "    float4 uv0 : TEXCOORD0;\n" +
                    "    float4 uv1 : TEXCOORD1;\n" +
                    "    float4 color : COLOR;\n" +
                    "    uint vertexID : SV_VertexID;\n" +
                    "    uint instanceID : SV_InstanceID;\n" +
                    "};";
            }

            if (!hasVaryings)
            {
                varyingsFields.Add(StructFields.Varyings.positionCS);
                varyingsFields.Add(StructFields.Varyings.positionWS);
                varyingsFields.Add(StructFields.Varyings.normalWS);
                varyingsFields.Add(StructFields.Varyings.tangentWS);
                varyingsFields.Add(StructFields.Varyings.texCoord0);
                varyingsFields.Add(StructFields.Varyings.texCoord1);
                varyingsFields.Add(StructFields.Varyings.color);
                varyingsFields.Add(StructFields.Varyings.screenPosition);
                using var vsb = new ShaderStringBuilder();
                vsb.AppendLine("struct Varyings");
                using (vsb.BlockSemicolonScope())
                {
                    for (int i = 0; i < varyingsFields.Count; i++)
                        EmitStructField(vsb, varyingsFields[i], includeSemantic: !string.IsNullOrEmpty(varyingsFields[i].semantic));
                }
                splices["Varyings"] = vsb.ToString().TrimEnd();
            }

            if (!hasVDI)
            {
                using var sb = new ShaderStringBuilder();
                sb.AppendLine("struct VertexDescriptionInputs");
                using (sb.BlockSemicolonScope())
                {
                    EnsureCoreVdiFields(sb, new HashSet<string>(StringComparer.Ordinal));
                }
                splices["VertexDescriptionInputs"] = sb.ToString().TrimEnd();
            }

            if (!hasSDI)
            {
                using var sb = new ShaderStringBuilder();
                sb.AppendLine("struct SurfaceDescriptionInputs");
                using (sb.BlockSemicolonScope())
                {
                    var emittedNames = new HashSet<string>(StringComparer.Ordinal);
                    EnsureCoreSdiFields(sb, emittedNames, activeFields);
                    string fragVfx = splices.TryGetValue("FragInputsVFX", out var fv) ? (fv ?? string.Empty) : string.Empty;
                    if (!string.IsNullOrWhiteSpace(fragVfx))
                        AppendDeduplicatedStructLines(sb, fragVfx, emittedNames);
                    if (vfxFragProps != null)
                    {
                        for (int i = 0; i < vfxFragProps.Count; i++)
                        {
                            var p = vfxFragProps[i];
                            if (emittedNames.Add(p.ReferenceName))
                                sb.AppendLine($"{ShaderGraphEvaluator.HlslType(p.Kind)} {p.ReferenceName};");
                        }
                    }
                }
                splices["SurfaceDescriptionInputs"] = sb.ToString().TrimEnd();
            }

            // Build PackedVaryings, PackVaryings, UnpackVaryings matching varyingsFields
            BuildPackedVaryingsSplices(varyingsFields, splices);
        }

        private static void EnsureCoreVdiFields(ShaderStringBuilder sb, HashSet<string> emitted)
        {
            void Add(string type, string name)
            {
                if (emitted.Add(name))
                    sb.AppendLine($"{type} {name};");
            }
            Add("float3", "ObjectSpacePosition");
            Add("float3", "ObjectSpaceNormal");
            Add("float3", "ObjectSpaceTangent");
        }

        private static void EnsureCoreSdiFields(ShaderStringBuilder sb, HashSet<string> emitted, HashSet<string> activeFields)
        {
            void Add(string type, string name)
            {
                if (emitted.Add(name))
                    sb.AppendLine($"{type} {name};");
            }
            Add("float3", "WorldSpacePosition");
            Add("float3", "AbsoluteWorldSpacePosition");
            Add("float3", "ObjectSpacePosition");
            Add("float3", "WorldSpaceNormal");
            Add("float3", "ObjectSpaceNormal");
            Add("float3", "WorldSpaceTangent");
            Add("float3", "ObjectSpaceTangent");
            Add("float3", "WorldSpaceBiTangent");
            Add("float3", "WorldSpaceViewDirection");
            Add("float4", "uv0");
            Add("float4", "uv1");
            if (activeFields.Contains("SurfaceDescriptionInputs.uv2")) Add("float4", "uv2");
            if (activeFields.Contains("SurfaceDescriptionInputs.uv3")) Add("float4", "uv3");
            Add("float4", "VertexColor");
            Add("float4", "ScreenPosition");
            Add("float2", "NDCPosition");
            Add("float2", "PixelPosition");
            Add("float3", "TimeParameters");
            Add("float", "FaceSign");
        }

        private static void AppendDeduplicatedStructLines(ShaderStringBuilder sb, string rawBlock, HashSet<string> emitted)
        {
            if (string.IsNullOrWhiteSpace(rawBlock))
                return;
            using var reader = new StringReader(rawBlock);
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                string trimmed = line.Trim();
                if (string.IsNullOrEmpty(trimmed))
                    continue;
                if (trimmed.StartsWith("#", StringComparison.Ordinal) || trimmed.StartsWith("//", StringComparison.Ordinal))
                {
                    sb.AppendLine(trimmed);
                    continue;
                }
                int semi = trimmed.IndexOf(';');
                if (semi > 0)
                {
                    string decl = trimmed.Substring(0, semi).Trim();
                    int sp = decl.LastIndexOf(' ');
                    if (sp > 0)
                    {
                        string fieldName = decl.Substring(sp + 1).Trim();
                        if (!emitted.Add(fieldName))
                            continue;
                    }
                }
                sb.AppendLine(trimmed);
            }
        }

        private static string NormalizeHlslSemantic(string semantic)
        {
            if (string.IsNullOrWhiteSpace(semantic))
                return string.Empty;
            string s = semantic.Trim();
            if (s == "INSTANCEID_SEMANTIC") return "SV_InstanceID";
            if (s == "VERTEXID_SEMANTIC") return "SV_VertexID";
            return s;
        }

        private static string NormalizeStructPreprocessor(string preprocessor)
        {
            if (string.IsNullOrWhiteSpace(preprocessor))
                return string.Empty;
            string p = preprocessor.Trim();
            if (p == "UNITY_ANY_INSTANCING_ENABLED")
                return "defined(UNITY_ANY_INSTANCING_ENABLED) || defined(HAVE_VFX_MODIFICATION)";
            return p;
        }

        private static void EmitStructField(ShaderStringBuilder sb, FieldDescriptor f, bool includeSemantic)
        {
            string pre = NormalizeStructPreprocessor(f.preprocessor);
            bool hasPre = !string.IsNullOrEmpty(pre);
            if (hasPre) sb.AppendLine($"#if {pre}");
            string interp = string.IsNullOrWhiteSpace(f.interpolation) ? string.Empty : f.interpolation.Trim() + " ";
            string normSem = includeSemantic ? NormalizeHlslSemantic(f.semantic) : string.Empty;
            string sem = !string.IsNullOrEmpty(normSem) ? $" : {normSem}" : string.Empty;
            sb.AppendLine($"{interp}{f.type} {f.name}{sem};");
            if (hasPre) sb.AppendLine("#endif");
        }

        private static void BuildPackedVaryingsSplices(List<FieldDescriptor> varyingsFields, Dictionary<string, string> splices)
        {
            using var packedSb = new ShaderStringBuilder();
            using var packSb = new ShaderStringBuilder();
            using var unpackSb = new ShaderStringBuilder();

            packedSb.AppendLine("struct PackedVaryings");
            using (packedSb.BlockSemicolonScope())
            {
                int tc = 0;
                for (int i = 0; i < varyingsFields.Count; i++)
                {
                    var f = varyingsFields[i];
                    string pre = NormalizeStructPreprocessor(f.preprocessor);
                    bool hasPre = !string.IsNullOrEmpty(pre);
                    if (hasPre) packedSb.AppendLine($"#if {pre}");
                    string interp = string.IsNullOrWhiteSpace(f.interpolation) ? string.Empty : f.interpolation.Trim() + " ";
                    string normSem = NormalizeHlslSemantic(f.semantic);
                    string sem = !string.IsNullOrEmpty(normSem) ? normSem : $"TEXCOORD{tc++}";
                    packedSb.AppendLine($"{interp}{f.type} {f.name} : {sem};");
                    if (hasPre) packedSb.AppendLine("#endif");
                }
            }

            packSb.AppendLine("PackedVaryings PackVaryings(Varyings input)");
            using (packSb.BlockScope())
            {
                packSb.AppendLine("PackedVaryings output;");
                packSb.AppendLine("ZERO_INITIALIZE(PackedVaryings, output);");
                for (int i = 0; i < varyingsFields.Count; i++)
                {
                    var f = varyingsFields[i];
                    string pre = NormalizeStructPreprocessor(f.preprocessor);
                    bool hasPre = !string.IsNullOrEmpty(pre);
                    if (hasPre) packSb.AppendLine($"#if {pre}");
                    packSb.AppendLine($"output.{f.name} = input.{f.name};");
                    if (hasPre) packSb.AppendLine("#endif");
                }
                packSb.AppendLine("return output;");
            }

            unpackSb.AppendLine("Varyings UnpackVaryings(PackedVaryings input)");
            using (unpackSb.BlockScope())
            {
                unpackSb.AppendLine("Varyings output;");
                unpackSb.AppendLine("ZERO_INITIALIZE(Varyings, output);");
                for (int i = 0; i < varyingsFields.Count; i++)
                {
                    var f = varyingsFields[i];
                    string pre = NormalizeStructPreprocessor(f.preprocessor);
                    bool hasPre = !string.IsNullOrEmpty(pre);
                    if (hasPre) unpackSb.AppendLine($"#if {pre}");
                    unpackSb.AppendLine($"output.{f.name} = input.{f.name};");
                    if (hasPre) unpackSb.AppendLine("#endif");
                }
                unpackSb.AppendLine("return output;");
            }

            splices["PackedVaryings"] = packedSb.ToString().TrimEnd();
            splices["PackVaryings"] = packSb.ToString().TrimEnd();
            splices["UnpackVaryings"] = unpackSb.ToString().TrimEnd();
        }

        private static string BuildVertexInputsBody(HashSet<string> activeFields)
        {
            using var sb = new ShaderStringBuilder();
            sb.AppendLine("output.ObjectSpacePosition = input.positionOS;");
            sb.AppendLine("output.ObjectSpaceNormal = input.normalOS;");
            sb.AppendLine("output.ObjectSpaceTangent = input.tangentOS.xyz;");
            return sb.ToString().TrimEnd();
        }

        private static string BuildSurfaceInputsBody(HashSet<string> activeFields, Dictionary<string, string> splices)
        {
            using var sb = new ShaderStringBuilder();
            sb.AppendLine("output.WorldSpacePosition = input.positionWS;");
            sb.AppendLine("output.ObjectSpacePosition = TransformWorldToObject(input.positionWS);");
            sb.AppendLine("output.WorldSpaceNormal = SafeNormalize(input.normalWS);");
            sb.AppendLine("output.ObjectSpaceNormal = TransformWorldToObjectNormal(output.WorldSpaceNormal);");
            sb.AppendLine("output.WorldSpaceTangent = SafeNormalize(input.tangentWS.xyz);");
            sb.AppendLine("output.ObjectSpaceTangent = TransformWorldToObjectDir(output.WorldSpaceTangent);");
            sb.AppendLine("output.WorldSpaceBiTangent = SafeNormalize(cross(output.WorldSpaceNormal, output.WorldSpaceTangent) * (input.tangentWS.w != 0.0 ? input.tangentWS.w : 1.0));");
            sb.AppendLine("output.WorldSpaceViewDirection = GetWorldSpaceNormalizeViewDir(input.positionWS);");
            sb.AppendLine("output.uv0 = input.texCoord0;");
            sb.AppendLine("output.uv1 = input.texCoord1;");
            if (activeFields.Contains("SurfaceDescriptionInputs.uv2")) sb.AppendLine("output.uv2 = input.texCoord2;");
            if (activeFields.Contains("SurfaceDescriptionInputs.uv3")) sb.AppendLine("output.uv3 = input.texCoord3;");
            sb.AppendLine("output.VertexColor = input.color;");
            sb.AppendLine("output.ScreenPosition = ComputeScreenPos(TransformWorldToHClip(input.positionWS), _ProjectionParams.x);");
            sb.AppendLine("#if UNITY_UV_STARTS_AT_TOP");
            sb.AppendLine("output.PixelPosition = float2(input.positionCS.x, (_ProjectionParams.x < 0.0) ? (_ScaledScreenParams.y - input.positionCS.y) : input.positionCS.y);");
            sb.AppendLine("#else");
            sb.AppendLine("output.PixelPosition = float2(input.positionCS.x, (_ProjectionParams.x > 0.0) ? (_ScaledScreenParams.y - input.positionCS.y) : input.positionCS.y);");
            sb.AppendLine("#endif");
            sb.AppendLine("output.NDCPosition = output.PixelPosition / _ScaledScreenParams.xy;");
            sb.AppendLine("output.NDCPosition.y = 1.0 - output.NDCPosition.y;");
            sb.AppendLine("output.TimeParameters = _TimeParameters.xyz;");
            sb.AppendLine("output.FaceSign = 1.0;");
            sb.AppendLine("#if VFX_USE_GRAPH_VALUES");
            if (splices.TryGetValue("VFXLoadGraphValues", out var loadGv) && !string.IsNullOrWhiteSpace(loadGv))
                sb.AppendLines(loadGv);
            sb.AppendLine("#endif");
            if (splices.TryGetValue("VFXSetFragInputs", out var setFrag) && !string.IsNullOrWhiteSpace(setFrag))
                sb.AppendLines(setFrag);
            return sb.ToString().TrimEnd();
        }

        private static string ExpandTemplate(
            string templateText,
            PassDescriptor pass,
            HashSet<string> activeFields,
            Dictionary<string, string> splices,
            List<string> searchDirs,
            int depth)
        {
            if (string.IsNullOrEmpty(templateText) || depth > 12)
                return string.Empty;

            var output = new StringBuilder(templateText.Length * 2);
            using var reader = new StringReader(templateText);
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                string current = line;
                bool keepLine = true;

                // Evaluate one or more chained $Tag.Field: / $!Tag.Field: predicates on this line
                while (true)
                {
                    var predMatch = s_PredicatePrefixRegex.Match(current);
                    if (!predMatch.Success)
                        break;

                    string indent = predMatch.Groups[1].Value;
                    bool negated = predMatch.Groups[2].Value == "!";
                    string token = predMatch.Groups[3].Value;
                    string rest = predMatch.Groups[4].Value;

                    bool active = EvaluateTemplatePredicate(token, pass, activeFields, splices);
                    if (negated) active = !active;
                    if (!active)
                    {
                        keepLine = false;
                        break;
                    }
                    current = indent + rest;
                }

                if (!keepLine)
                    continue;

                // Substitute inline pass tokens
                if (current.IndexOf("$Pass.", StringComparison.Ordinal) >= 0)
                {
                    current = current.Replace("$Pass.Name", pass.displayName ?? string.Empty);
                    current = current.Replace("$Pass.LightMode", pass.lightMode ?? string.Empty);
                    current = current.Replace("$Pass.ReferenceName", pass.referenceName ?? string.Empty);
                }
                if (current.IndexOf("$precision", StringComparison.Ordinal) >= 0)
                    current = current.Replace("$precision", "float");

                // Handle $include("...")
                var incMatch = s_IncludeRegex.Match(current);
                if (incMatch.Success)
                {
                    string incName = incMatch.Groups[1].Value;
                    string incContent = LoadTemplateInclude(incName, searchDirs);
                    if (!string.IsNullOrEmpty(incContent))
                    {
                        string expandedInc = ExpandTemplate(incContent, pass, activeFields, splices, searchDirs, depth + 1);
                        output.AppendLine(expandedInc);
                    }
                    continue;
                }

                // Handle $splice(Token)
                if (current.IndexOf("$splice(", StringComparison.Ordinal) >= 0)
                {
                    current = s_SpliceRegex.Replace(current, m =>
                    {
                        string tok = m.Groups[1].Value;
                        return splices.TryGetValue(tok, out var val) ? (val ?? string.Empty) : string.Empty;
                    });
                }

                output.AppendLine(current);
            }
            return output.ToString();
        }

        private static bool EvaluateTemplatePredicate(
            string token,
            PassDescriptor pass,
            HashSet<string> activeFields,
            Dictionary<string, string> splices)
        {
            if (token == "Pass.Name") return !string.IsNullOrEmpty(pass.displayName);
            if (token == "Pass.LightMode") return !string.IsNullOrEmpty(pass.lightMode);
            if (token == "Pass.ReferenceName") return !string.IsNullOrEmpty(pass.referenceName);
            if (activeFields.Contains(token)) return true;
            if (splices.TryGetValue(token, out var sp) && !string.IsNullOrWhiteSpace(sp)) return true;
            return false;
        }

        private static string LoadTemplateInclude(string includeName, List<string> searchDirs)
        {
            if (string.IsNullOrEmpty(includeName))
                return null;
            string direct = ShaderGraphEvaluator.ResolveAssetDiskPath(includeName);
            if (!string.IsNullOrEmpty(direct))
                return File.ReadAllText(direct, Encoding.UTF8);

            if (searchDirs != null)
            {
                for (int i = 0; i < searchDirs.Count; i++)
                {
                    string dirDisk = ShaderGraphEvaluator.ResolveAssetDirectoryPath(searchDirs[i]);
                    if (string.IsNullOrEmpty(dirDisk))
                        continue;
                    string candidate = Path.Combine(dirDisk, includeName);
                    if (File.Exists(candidate))
                        return File.ReadAllText(candidate, Encoding.UTF8);
                }
            }
            return null;
        }

        private static string EmitCleanRoomVfxPass(
            PassDescriptor pass,
            HashSet<string> activeFields,
            Dictionary<string, string> splices,
            bool is2DPass)
        {
            string Get(string key) => splices.TryGetValue(key, out var v) ? (v ?? string.Empty) : string.Empty;

            using var sb = new ShaderStringBuilder();
            sb.AppendLine("Pass");
            using (sb.BlockScope())
            {
                if (!string.IsNullOrEmpty(pass.displayName))
                    sb.AppendLine($"Name \"{pass.displayName}\"");
                if (!string.IsNullOrEmpty(pass.lightMode))
                    sb.AppendLine($"Tags {{ \"LightMode\" = \"{pass.lightMode}\" }}");

                string rs = Get("RenderState");
                if (!string.IsNullOrWhiteSpace(rs))
                    sb.AppendLines(rs);
                else
                {
                    sb.AppendLine("Cull Off");
                    sb.AppendLine("ZWrite Off");
                    sb.AppendLine("Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha");
                }

                sb.AppendLine("HLSLPROGRAM");
                sb.AppendLines(Get("PassPragmas"));
                string kws = Get("PassKeywords");
                if (!string.IsNullOrWhiteSpace(kws)) sb.AppendLines(kws);
                sb.AppendLines(Get("PassDefines"));

                string vfxDefines = Get("VFXDefines");
                if (!string.IsNullOrWhiteSpace(vfxDefines)) sb.AppendLines(vfxDefines);
                string vfxSpace = Get("VFXDefineSpace");
                if (!string.IsNullOrWhiteSpace(vfxSpace)) sb.AppendLines(vfxSpace);

                string preInc = Get("PreGraphIncludes");
                if (!string.IsNullOrWhiteSpace(preInc))
                {
                    sb.AppendLines(preInc);
                }
                else
                {
                    if (is2DPass)
                    {
                        sb.AppendLine("#include \"Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl\"");
                        sb.AppendLine("#include \"Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/LightingUtility.hlsl\"");
                    }
                    else
                    {
                        sb.AppendLine("#include \"Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl\"");
                    }
                    sb.AppendLine("#include \"Packages/com.unity.shadergraph/ShaderGraphLibrary/Functions.hlsl\"");
                }

                string vfxPerBlock = Get("VFXPerBlockIncludes");
                if (!string.IsNullOrWhiteSpace(vfxPerBlock)) sb.AppendLines(vfxPerBlock);

                string vfxParamBuf = Get("VFXParameterBuffer");
                if (!string.IsNullOrWhiteSpace(vfxParamBuf)) sb.AppendLines(vfxParamBuf);

                string graphProps = Get("GraphProperties");
                if (!string.IsNullOrWhiteSpace(graphProps)) sb.AppendLines(graphProps);

                sb.AppendLines(Get("Attributes"));
                sb.AppendLines(Get("Varyings"));
                sb.AppendLines(Get("PackedVaryings"));
                sb.AppendLines(Get("VertexDescriptionInputs"));
                sb.AppendLines(Get("SurfaceDescriptionInputs"));

                sb.AppendLine("#define VFX_SRP_ATTRIBUTES Attributes");
                sb.AppendLine("#define VFX_SRP_VARYINGS Varyings");
                sb.AppendLine("#define VFX_SRP_SURFACE_INPUTS SurfaceDescriptionInputs");

                string postInc = Get("PostGraphIncludes");
                bool hasVfxVertexInclude =
                    preInc.IndexOf("VisualEffectVertex.hlsl", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    postInc.IndexOf("VisualEffectVertex.hlsl", StringComparison.OrdinalIgnoreCase) >= 0;
                if (!hasVfxVertexInclude)
                {
                    sb.AppendLine("#ifdef HAVE_VFX_MODIFICATION");
                    sb.AppendLine("#include \"Packages/com.unity.render-pipelines.universal/ShaderLibrary/VisualEffectVertex.hlsl\"");
                    sb.AppendLine("#endif");
                }

                string vfxBlockFn = Get("VFXGeneratedBlockFunction");
                if (!string.IsNullOrWhiteSpace(vfxBlockFn)) sb.AppendLines(vfxBlockFn);

                string graphFns = Get("GraphFunctions");
                if (!string.IsNullOrWhiteSpace(graphFns)) sb.AppendLines(graphFns);

                sb.AppendLines(Get("GraphVertex"));
                sb.AppendLines(Get("GraphPixel"));
                sb.AppendLines(Get("PackVaryings"));
                sb.AppendLines(Get("UnpackVaryings"));

                sb.AppendLine("VertexDescriptionInputs BuildVertexDescriptionInputs(Attributes input)");
                using (sb.BlockScope())
                {
                    sb.AppendLine("VertexDescriptionInputs output;");
                    sb.AppendLine("ZERO_INITIALIZE(VertexDescriptionInputs, output);");
                    sb.AppendLines(Get("VertexDescriptionInputsBody"));
                    sb.AppendLine("return output;");
                }

                sb.AppendLine("SurfaceDescriptionInputs BuildSurfaceDescriptionInputs(Varyings input)");
                using (sb.BlockScope())
                {
                    sb.AppendLine("SurfaceDescriptionInputs output;");
                    sb.AppendLine("ZERO_INITIALIZE(SurfaceDescriptionInputs, output);");
                    sb.AppendLines(Get("SurfaceDescriptionInputsBody"));
                    sb.AppendLine("return output;");
                }

                if (!string.IsNullOrWhiteSpace(postInc))
                {
                    sb.AppendLines(postInc);
                }
                else
                {
                    // Clean-room VFX procedural vertex & fragment entry points when no PostGraph pass include was supplied
                    sb.AppendLine("PackedVaryings VertVFX(Attributes input)");
                    using (sb.BlockScope())
                    {
                        sb.AppendLine("Varyings output;");
                        sb.AppendLine("ZERO_INITIALIZE(Varyings, output);");
                        foreach (string tok in new[]
                        {
                            "VFXInitInstancing", "VFXLoadContextData", "VFXLoadGraphValues",
                            "VFXLoadPositionAttribute", "VFXLoadCropFactorParameter",
                            "VFXLoadTexcoordParameter", "VFXLoadCurrentFrameIndexParameter",
                            "VFXLoadRayTracedScaling", "VFXProcessBlocks",
                            "VFXVertexPropertiesGeneration", "VFXInterpolantsGeneration",
                        })
                        {
                            string block = Get(tok);
                            if (!string.IsNullOrWhiteSpace(block))
                                sb.AppendLines(block);
                        }
                        sb.AppendLine("VertexDescriptionInputs vdi = BuildVertexDescriptionInputs(input);");
                        sb.AppendLine("VertexDescription vd = VertexDescriptionFunction(vdi);");
                        sb.AppendLine("output.positionWS = TransformObjectToWorld(vd.Position);");
                        sb.AppendLine("output.positionCS = TransformWorldToHClip(output.positionWS);");
                        sb.AppendLine("output.normalWS = TransformObjectToWorldNormal(vd.Normal);");
                        sb.AppendLine("output.tangentWS = float4(TransformObjectToWorldDir(vd.Tangent), 1.0);");
                        sb.AppendLine("output.texCoord0 = input.uv0;");
                        sb.AppendLine("output.texCoord1 = input.uv1;");
                        sb.AppendLine("output.color = input.color;");
                        sb.AppendLine("output.screenPosition = ComputeScreenPos(output.positionCS, _ProjectionParams.x);");
                        sb.AppendLine("return PackVaryings(output);");
                    }

                    sb.AppendLine("half4 frag(PackedVaryings packedInput) : SV_Target");
                    using (sb.BlockScope())
                    {
                        sb.AppendLine("Varyings unpacked = UnpackVaryings(packedInput);");
                        sb.AppendLine("SurfaceDescriptionInputs sdi = BuildSurfaceDescriptionInputs(unpacked);");
                        string pxAssign = Get("VFXPixelPropertiesAssign");
                        if (!string.IsNullOrWhiteSpace(pxAssign)) sb.AppendLines(pxAssign);
                        sb.AppendLine("SurfaceDescription sd = SurfaceDescriptionFunction(sdi);");
                        sb.AppendLine("return half4((half3)sd.BaseColor, (half)sd.Alpha);");
                    }
                }

                sb.AppendLine("ENDHLSL");
            }
            return sb.ToString().TrimEnd();
        }
    }
}
