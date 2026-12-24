using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor.AssetImporters;
using UnityEditor.ShaderGraph.CodeGen;
using UnityEditor.ShaderGraph.Internal;
using UnityEditor.ShaderGraph.Serialization;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEditor.ShaderGraph
{
    [ScriptedImporter(6, new[] { "shadergraph" }, 0)]
    internal class ShaderGraphImporter : ScriptedImporter
    {
        public const string Extension = "shadergraph";
        private static Type s_UniversalMetadataType;

        internal static string GetShaderText(
            string path,
            out List<PropertyCollector.TextureInfo> configuredTextures,
            AssetCollection assetCollection,
            GraphData graph,
            GenerationMode mode = GenerationMode.ForReals,
            Target[] targets = null)
        {
            configuredTextures = new List<PropertyCollector.TextureInfo>();
            string graphName = string.IsNullOrEmpty(path) ? "ShaderGraph" : Path.GetFileNameWithoutExtension(path);
            try
            {
                string diskPath = ShaderGraphEvaluator.ResolveAssetDiskPath(path);
                if (!string.IsNullOrEmpty(diskPath))
                {
                    string raw = File.ReadAllText(diskPath, Encoding.UTF8);
                    Action<string> onDep = depPath =>
                    {
                        if (assetCollection != null && !string.IsNullOrEmpty(depPath))
                        {
                            string g = AssetDatabase.AssetPathToGUID(depPath);
                            if (!string.IsNullOrEmpty(g) && GUID.TryParse(g, out GUID parsedGuid))
                                assetCollection.AddAssetDependency(parsedGuid, AssetCollection.Flags.SourceDependency);
                        }
                    };

                    if (mode == GenerationMode.VFX && targets != null && targets.Length > 0)
                    {
                        var parsed = ParsedGraph.Parse(raw);
                        if (parsed.IsValid)
                        {
                            string vfxGenerated = ShaderGraphVfxGenerator.Generate(
                                graphName, parsed, graph, targets, assetCollection, onDep, out configuredTextures);
                            if (!string.IsNullOrEmpty(vfxGenerated))
                                return vfxGenerated;
                        }
                    }

                    string generated = GenerateShaderSourceFromText(graphName, raw, onDep, out _, out var parsedGraph);
                    if (!string.IsNullOrEmpty(generated))
                    {
                        ShaderGraphVfxGenerator.PopulateConfiguredTextures(parsedGraph, null, configuredTextures);
                        return generated;
                    }
                }
            }
            catch
            {
            }
            return BuildFallbackErrorShaderSource($"Shader Graphs/{graphName}");
        }

        internal static string GenerateShaderSourceFromText(string graphName, string rawText, Action<string> onSourceDependency = null)
        {
            return GenerateShaderSourceFromText(graphName, rawText, onSourceDependency, out _);
        }

        internal static string GenerateShaderSourceFromText(
            string graphName,
            string rawText,
            Action<string> onSourceDependency,
            out List<(string propName, string guid, bool nonModifiable)> textureDefaults)
        {
            return GenerateShaderSourceFromText(graphName, rawText, onSourceDependency, out textureDefaults, out _);
        }

        internal static string GenerateShaderSourceFromText(
            string graphName,
            string rawText,
            Action<string> onSourceDependency,
            out List<(string propName, string guid, bool nonModifiable)> textureDefaults,
            out ParsedGraph parsed)
        {
            textureDefaults = new List<(string propName, string guid, bool nonModifiable)>();
            parsed = ParsedGraph.Parse(rawText);
            if (!parsed.IsValid)
                return null;
            return ShaderGraphCodeGenerator.Generate(graphName, parsed, onSourceDependency, out textureDefaults);
        }

        public override void OnImportAsset(AssetImportContext ctx)
        {
            string assetPath = ctx.assetPath;
            string graphName = Path.GetFileNameWithoutExtension(assetPath);
            string shaderSource = null;
            bool valid = false;
            var registeredDeps = new HashSet<string>(StringComparer.Ordinal);
            List<(string propName, string guid, bool nonModifiable)> textureDefaults = null;
            ParsedGraph parsed = null;

            try
            {
                string diskPath = ShaderGraphEvaluator.ResolveAssetDiskPath(assetPath);
                string raw = !string.IsNullOrEmpty(diskPath) ? File.ReadAllText(diskPath, Encoding.UTF8) : string.Empty;
                shaderSource = GenerateShaderSourceFromText(graphName, raw, depPath =>
                {
                    if (!string.IsNullOrEmpty(depPath) && registeredDeps.Add(depPath))
                        ctx.DependsOnSourceAsset(depPath);
                }, out textureDefaults, out parsed);
                if (!string.IsNullOrEmpty(shaderSource))
                {
                    valid = true;
                }
                else
                {
                    ctx.LogImportError($"Invalid ShaderGraph JSON in '{assetPath}'; falling back to Hidden/Shader Graph/FallbackError.");
                }
            }
            catch (Exception ex)
            {
                ctx.LogImportError($"Failed to import ShaderGraph '{assetPath}': {ex.Message}");
            }

            if (!valid || string.IsNullOrEmpty(shaderSource))
            {
                shaderSource = BuildFallbackErrorShaderSource($"Shader Graphs/{graphName}");
            }

            Shader shader = ShaderUtil.CreateShaderAsset(ctx, shaderSource, compileInitialShaderVariants: false);
            if (shader != null)
            {
                ApplyShaderTextureDefaults(ctx, shader, textureDefaults);
                ctx.AddObjectToAsset("MainAsset", shader);
                ctx.SetMainObject(shader);

                // Unity's ShaderGraphImporter also attaches a default Material sub-asset under
                // identifier "Material" (deterministic FileID -876546973899608171) so FBX externalObjects,
                // prefabs, and scenes referencing the embedded ShaderGraph material resolve cleanly.
                var defaultMaterial = new Material(shader) { name = shader.name };
                ctx.AddObjectToAsset("Material", defaultMaterial);
            }

            var metadata = ScriptableObject.CreateInstance<ShaderGraphMetadata>();
            metadata.outputNodeTypeName = "UnityEditor.ShaderGraph.MasterNode";
            ctx.AddObjectToAsset("Metadata", metadata);

            if (valid && parsed != null && parsed.IsValid)
            {
                try
                {
                    EmitTargetSubAssets(ctx, graphName, parsed);
                }
                catch (Exception ex)
                {
                    ctx.LogImportWarning($"Failed to emit target sub-assets for '{assetPath}': {ex.Message}");
                }
            }
        }

        private static void EmitTargetSubAssets(AssetImportContext ctx, string graphName, ParsedGraph parsed)
        {
            ParsedTarget vfxTarget = null;
            ParsedTarget universalTarget = null;
            if (parsed.Targets != null)
            {
                for (int i = 0; i < parsed.Targets.Count; i++)
                {
                    var t = parsed.Targets[i];
                    if (t == null) continue;
                    if (t.PipelineKind == TargetPipelineKind.Universal && universalTarget == null)
                        universalTarget = t;
                    if (t.SupportsVFX())
                    {
                        if (vfxTarget == null || (vfxTarget.PipelineKind == TargetPipelineKind.VFX && t.PipelineKind != TargetPipelineKind.VFX))
                            vfxTarget = t;
                    }
                }
            }

            if (vfxTarget != null)
            {
                var vfxAsset = ScriptableObject.CreateInstance<ShaderGraphVfxAsset>();
                vfxAsset.name = graphName;
                var texInfos = BuildVfxTextureInfos(ctx, parsed);
                vfxAsset.InitializeFromParsedGraph(parsed, vfxTarget, texInfos);
                // Deterministic sub-asset identifier "VFXShaderGraph" hashes to FileID 4333940904281232215
                // (referenced directly by ParticleShadingShaderGraph in .vfx YAML).
                ctx.AddObjectToAsset("VFXShaderGraph", vfxAsset);
            }

            if (universalTarget != null)
            {
                var urpMeta = TryCreateUniversalMetadata(parsed, universalTarget);
                if (urpMeta != null)
                {
                    urpMeta.hideFlags = HideFlags.HideInHierarchy;
                    ctx.AddObjectToAsset("UniversalTarget:Metadata", urpMeta);
                }
            }
        }

        private static List<TextureInfo> BuildVfxTextureInfos(AssetImportContext ctx, ParsedGraph parsed)
        {
            var infos = new List<TextureInfo>();
            if (parsed == null || parsed.Properties == null)
                return infos;

            for (int i = 0; i < parsed.Properties.Count; i++)
            {
                var p = parsed.Properties[i];
                if (p == null) continue;
                // Exposed texture properties are already surfaced via ShaderGraphVfxAsset.properties;
                // m_TextureInfos holds only non-exposed/internal textures so VFX compilation never registers a texture uniform twice.
                if (p.GeneratePropertyBlock && !p.Hidden) continue;
                TextureDimension dim;
                if (p.Kind == ValueKind.Texture2D) dim = TextureDimension.Tex2D;
                else if (p.Kind == ValueKind.Texture2DArray) dim = TextureDimension.Tex2DArray;
                else if (p.Kind == ValueKind.Texture3D) dim = TextureDimension.Tex3D;
                else if (p.Kind == ValueKind.Cubemap) dim = TextureDimension.Cube;
                else continue;

                Texture tex = null;
                if (!string.IsNullOrEmpty(p.DefaultTexGuid))
                {
                    string texPath = AssetDatabase.GUIDToAssetPath(p.DefaultTexGuid);
                    if (!string.IsNullOrEmpty(texPath))
                    {
                        ctx?.DependsOnArtifact(texPath);
                        tex = AssetDatabase.LoadAssetAtPath<Texture>(texPath);
                    }
                }

                infos.Add(new TextureInfo
                {
                    name = p.ReferenceName ?? string.Empty,
                    texture = tex,
                    dimension = dim,
                });
            }
            return infos;
        }

        private static Type ResolveUniversalMetadataType()
        {
            if (s_UniversalMetadataType != null)
                return s_UniversalMetadataType;

            const string fullName = "UnityEditor.Rendering.Universal.ShaderGraph.UniversalMetadata";
            Type direct = Type.GetType(fullName + ", Unity.RenderPipelines.Universal.Editor", throwOnError: false);
            if (direct != null && typeof(ScriptableObject).IsAssignableFrom(direct))
            {
                s_UniversalMetadataType = direct;
                return s_UniversalMetadataType;
            }

            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                Type t = assemblies[i].GetType(fullName, throwOnError: false);
                if (t != null && typeof(ScriptableObject).IsAssignableFrom(t))
                {
                    s_UniversalMetadataType = t;
                    break;
                }
            }
            return s_UniversalMetadataType;
        }

        private static bool HasConnectedVertexPosition(ParsedGraph parsed)
        {
            if (parsed == null || parsed.VertexBlocks == null || parsed.IncomingEdges == null)
                return false;

            for (int i = 0; i < parsed.VertexBlocks.Count; i++)
            {
                var block = parsed.VertexBlocks[i];
                if (block == null || !string.Equals(block.SerializedDescriptor, "VertexDescription.Position", StringComparison.Ordinal))
                    continue;
                if (block.Slots != null && block.Slots.Count > 0)
                {
                    if (parsed.IncomingEdges.ContainsKey((block.ObjectId, block.Slots[0].Id)))
                        return true;
                }
            }
            return false;
        }

        private static ScriptableObject TryCreateUniversalMetadata(ParsedGraph parsed, ParsedTarget target)
        {
            Type metaType = ResolveUniversalMetadataType();
            if (metaType == null)
                return null;

            ScriptableObject meta = ScriptableObject.CreateInstance(metaType);
            if (meta == null)
                return null;

            string shaderIdName;
            int shaderIdFallback;
            switch (target.SubTargetKind)
            {
                case SubTargetKind.Unlit: shaderIdName = "SG_Unlit"; shaderIdFallback = 1000; break;
                case SubTargetKind.Lit: shaderIdName = "SG_Lit"; shaderIdFallback = 1001; break;
                case SubTargetKind.Decal: shaderIdName = "SG_Decal"; shaderIdFallback = 1002; break;
                case SubTargetKind.SpriteUnlit: shaderIdName = "SG_SpriteUnlit"; shaderIdFallback = 1003; break;
                case SubTargetKind.SpriteLit: shaderIdName = "SG_SpriteLit"; shaderIdFallback = 1004; break;
                case SubTargetKind.SpriteCustomLit: shaderIdName = "SG_SpriteCustomLit"; shaderIdFallback = 1005; break;
                case SubTargetKind.SixWay: shaderIdName = "SG_SixWaySmokeLit"; shaderIdFallback = 1006; break;
                case SubTargetKind.Fullscreen: shaderIdName = "SG_Fullscreen"; shaderIdFallback = 1007; break;
                default: shaderIdName = "Unknown"; shaderIdFallback = -1; break;
            }

            SetEnumPropertyOrField(metaType, meta, "shaderID", "m_ShaderID", shaderIdName, shaderIdFallback);
            SetPropertyOrField(metaType, meta, "isVFXCompatible", "m_IsVFXCompatible", target.SupportsVFX());
            SetPropertyOrField(metaType, meta, "allowMaterialOverride", "m_AllowMaterialOverride", target.AllowMaterialOverride);
            SetEnumPropertyOrField(metaType, meta, "surfaceType", "m_SurfaceType", null, target.SurfaceType);
            SetEnumPropertyOrField(metaType, meta, "alphaMode", "m_AlphaMode", null, target.BlendMode);
            SetPropertyOrField(metaType, meta, "castShadows", "m_CastShadows", target.CastShadows);
            SetPropertyOrField(metaType, meta, "hasVertexModificationInMotionVector", "m_HasVertexModificationInMotionVector", HasConnectedVertexPosition(parsed));

            return meta;
        }

        private static void SetPropertyOrField(Type type, object instance, string propName, string fieldName, object value)
        {
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            PropertyInfo prop = type.GetProperty(propName, flags);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(instance, value);
                return;
            }
            FieldInfo field = type.GetField(fieldName, flags);
            if (field != null)
            {
                field.SetValue(instance, value);
            }
        }

        private static void SetEnumPropertyOrField(Type type, object instance, string propName, string fieldName, string enumName, int intFallback)
        {
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            PropertyInfo prop = type.GetProperty(propName, flags);
            Type targetType = prop != null && prop.CanWrite ? prop.PropertyType : type.GetField(fieldName, flags)?.FieldType;
            if (targetType == null)
                return;

            object boxed = intFallback;
            if (targetType.IsEnum)
            {
                if (!string.IsNullOrEmpty(enumName))
                {
                    try { boxed = Enum.Parse(targetType, enumName, ignoreCase: false); }
                    catch { boxed = Enum.ToObject(targetType, intFallback); }
                }
                else
                {
                    boxed = Enum.ToObject(targetType, intFallback);
                }
            }
            SetPropertyOrField(type, instance, propName, fieldName, boxed);
        }

        private static void ApplyShaderTextureDefaults(
            AssetImportContext ctx,
            Shader shader,
            List<(string propName, string guid, bool nonModifiable)> textureDefaults)
        {
            if (shader == null || textureDefaults == null || textureDefaults.Count == 0)
                return;

            var defNames = new List<string>();
            var defTextures = new List<Texture>();
            var nonModNames = new List<string>();
            var nonModTextures = new List<Texture>();

            for (int i = 0; i < textureDefaults.Count; i++)
            {
                var entry = textureDefaults[i];
                if (string.IsNullOrEmpty(entry.propName) || string.IsNullOrEmpty(entry.guid))
                    continue;
                string texPath = AssetDatabase.GUIDToAssetPath(entry.guid);
                if (string.IsNullOrEmpty(texPath))
                    continue;
                ctx?.DependsOnArtifact(texPath);
                Texture tex = AssetDatabase.LoadAssetAtPath<Texture>(texPath);
                if (tex == null)
                    continue;
                if (entry.nonModifiable)
                {
                    nonModNames.Add(entry.propName);
                    nonModTextures.Add(tex);
                }
                else
                {
                    defNames.Add(entry.propName);
                    defTextures.Add(tex);
                }
            }

            if (defNames.Count > 0)
                EditorMaterialUtility.SetShaderDefaults(shader, defNames.ToArray(), defTextures.ToArray());
            if (nonModNames.Count > 0)
                EditorMaterialUtility.SetShaderNonModifiableDefaults(shader, nonModNames.ToArray(), nonModTextures.ToArray());
        }

        internal static List<string> SplitMultiJsonObjects(string raw)
        {
            var result = new List<string>();
            if (string.IsNullOrWhiteSpace(raw))
                return result;

            int depth = 0;
            int start = -1;
            bool inString = false;
            bool escape = false;

            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                if (inString)
                {
                    if (escape)
                        escape = false;
                    else if (c == '\\')
                        escape = true;
                    else if (c == '"')
                        inString = false;
                    continue;
                }

                if (c == '"')
                {
                    inString = true;
                }
                else if (c == '{')
                {
                    if (depth == 0)
                        start = i;
                    depth++;
                }
                else if (c == '}')
                {
                    depth--;
                    if (depth == 0 && start >= 0)
                    {
                        result.Add(raw.Substring(start, i - start + 1));
                        start = -1;
                    }
                    else if (depth < 0)
                    {
                        return new List<string>();
                    }
                }
            }

            return depth == 0 ? result : new List<string>();
        }

        private static string BuildFallbackErrorShaderSource(string shaderName)
        {
            return $@"Shader ""{shaderName}""
{{
    SubShader
    {{
        Pass
        {{
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4x4 unity_ObjectToWorld;
            float4x4 unity_MatrixVP;
            struct appdata {{ float4 vertex : POSITION; }};
            struct v2f {{ float4 pos : SV_POSITION; }};
            v2f vert(appdata v) {{ v2f o; o.pos = mul(unity_MatrixVP, mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0))); return o; }}
            float4 frag(v2f i) : SV_Target {{ return float4(1.0, 0.0, 1.0, 1.0); }}
            ENDHLSL
        }}
    }}
}}";
        }
    }
}
