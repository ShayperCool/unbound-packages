#if SHADERGRAPH_INSTALLED
using System;
using UnityEditor.ShaderGraph;
using ShaderID = Unity.Rendering.Universal.ShaderUtils.ShaderID;

namespace UnityEditor.Rendering.Universal.ShaderGraph
{
    [Serializable]
    internal sealed partial class UniversalUnlitSubTarget : UniversalSubTarget
    {
        protected override ShaderID shaderID => ShaderID.SG_Unlit;

        public UniversalUnlitSubTarget()
        {
            displayName = "Unlit";
        }

        public override void GetActiveBlocks(ref TargetActiveBlockContext context)
        {
            context.AddBlock(BlockFields.VertexDescription.Position);
            context.AddBlock(BlockFields.VertexDescription.Normal);
            context.AddBlock(BlockFields.VertexDescription.Tangent);
            context.AddBlock(BlockFields.SurfaceDescription.BaseColor);
            context.AddBlock(BlockFields.SurfaceDescription.Alpha);
            context.AddBlock(BlockFields.SurfaceDescription.AlphaClipThreshold, target != null && target.alphaClip);
        }

        public override void GetFields(ref TargetFieldContext context)
        {
            base.GetFields(ref context);
            context.AddField(Fields.GraphVertex);
            context.AddField(Fields.GraphPixel);
            context.AddField(StructFields.Attributes.positionOS);
            context.AddField(StructFields.Varyings.positionCS);
            context.AddField(StructFields.Varyings.positionWS);
        }

        private static KeywordCollection BuildUnlitForwardKeywords()
        {
            // Strict URP 17 Unlit Forward keyword set:
            // Permitted: LIGHTMAP_ON, DIRLIGHTMAP_COMBINED, DYNAMICLIGHTMAP_ON, LIGHTMAP_SHADOW_MIXING,
            // _DBUFFER_MRT1..3, DEBUG_DISPLAY, _SCREEN_SPACE_OCCLUSION.
            // Explicitly excludes _ADDITIONAL_LIGHTS*, _MAIN_LIGHT_SHADOWS*, _SHADOWS_SOFT*.
            return new KeywordCollection
            {
                new KeywordDescriptor { displayName = "Lightmap", referenceName = "LIGHTMAP_ON", type = KeywordType.Boolean, definition = KeywordDefinition.MultiCompile, scope = KeywordScope.Global, stages = KeywordShaderStage.Fragment },
                new KeywordDescriptor { displayName = "Directional Lightmap", referenceName = "DIRLIGHTMAP_COMBINED", type = KeywordType.Boolean, definition = KeywordDefinition.MultiCompile, scope = KeywordScope.Global, stages = KeywordShaderStage.Fragment },
                new KeywordDescriptor { displayName = "Dynamic Lightmap", referenceName = "DYNAMICLIGHTMAP_ON", type = KeywordType.Boolean, definition = KeywordDefinition.MultiCompile, scope = KeywordScope.Global, stages = KeywordShaderStage.Fragment },
                new KeywordDescriptor { displayName = "Lightmap Shadow Mixing", referenceName = "LIGHTMAP_SHADOW_MIXING", type = KeywordType.Boolean, definition = KeywordDefinition.MultiCompile, scope = KeywordScope.Global, stages = KeywordShaderStage.Fragment },
                new KeywordDescriptor
                {
                    displayName = "DBuffer",
                    referenceName = "_DBUFFER",
                    type = KeywordType.Enum,
                    definition = KeywordDefinition.MultiCompile,
                    scope = KeywordScope.Global,
                    stages = KeywordShaderStage.Fragment,
                    entries = new[]
                    {
                        new KeywordEntry { displayName = "Off", referenceName = "" },
                        new KeywordEntry { displayName = "MRT1", referenceName = "MRT1" },
                        new KeywordEntry { displayName = "MRT2", referenceName = "MRT2" },
                        new KeywordEntry { displayName = "MRT3", referenceName = "MRT3" },
                    },
                },
                new KeywordDescriptor { displayName = "Debug Display", referenceName = "DEBUG_DISPLAY", type = KeywordType.Boolean, definition = KeywordDefinition.MultiCompile, scope = KeywordScope.Global, stages = KeywordShaderStage.Fragment },
                new KeywordDescriptor { displayName = "SSAO", referenceName = "_SCREEN_SPACE_OCCLUSION", type = KeywordType.Boolean, definition = KeywordDefinition.MultiCompile, scope = KeywordScope.Global, stages = KeywordShaderStage.Fragment },
            };
        }

        public override void Setup(ref TargetSetupContext context)
        {
#if HAS_VFX_GRAPH
            if (TargetsVFX())
                context.AddCustomEditorForRenderPipeline("UnityEditor.VFX.VFXGenericShaderGraphMaterialGUI", typeof(UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset));
#endif
            var includes = BuildCommonPreGraphIncludes();
            includes.Add("Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/UnlitPass.hlsl", IncludeLocation.Postgraph);

            bool isTransparent = target != null && target.surfaceType == SurfaceType.Transparent;
            var forwardDefines = BuildAlphaClipDefines();
            if (isTransparent)
            {
                forwardDefines.Add(new KeywordDescriptor
                {
                    displayName = "Transparent Surface",
                    referenceName = "_SURFACE_TYPE_TRANSPARENT",
                    type = KeywordType.Boolean,
                    definition = KeywordDefinition.Predefined,
                    scope = KeywordScope.Local,
                    stages = KeywordShaderStage.Fragment,
                }, 1);
            }

            var passes = new PassCollection
            {
                new PassDescriptor
                {
                    displayName = "Universal Forward",
                    referenceName = "SHADERPASS_UNLIT",
                    lightMode = "UniversalForwardOnly",
                    useInPreview = true,
                    passTemplatePath = TargetsVFX() ? UniversalTarget.kTemplatePath : UniversalTarget.kMeshTemplatePath,
                    sharedTemplateDirectories = UniversalTarget.kSharedTemplateDirectories,
                    structs = BuildCommonStructs(),
                    fieldDependencies = FieldDependencies.Default,
                    customInterpolators = kCommonCustomInterpolators,
                    renderStates = target != null ? target.BuildRenderStates() : new RenderStateCollection(),
                    pragmas = BuildCommonPragmas(true),
                    defines = forwardDefines,
                    keywords = BuildUnlitForwardKeywords(),
                    includes = includes,
                    validVertexBlocks = new[] { BlockFields.VertexDescription.Position, BlockFields.VertexDescription.Normal, BlockFields.VertexDescription.Tangent },
                    validPixelBlocks = new[] { BlockFields.SurfaceDescription.BaseColor, BlockFields.SurfaceDescription.Alpha, BlockFields.SurfaceDescription.AlphaClipThreshold },
                },
                BuildDepthOnlyPass(),
                BuildDepthNormalsPass(forwardOnly: true),
            };

            if (target == null || target.castShadows)
                passes.Add(BuildShadowCasterPass());

            var subShader = new SubShaderDescriptor
            {
                pipelineTag = UniversalTarget.kPipelineTag,
                renderType = isTransparent ? "Transparent" : "Opaque",
                renderQueue = isTransparent ? "Transparent" : "Geometry",
                generatesPreview = true,
                passes = passes,
            };
            context.AddSubShader(PostProcessSubShader(subShader));
        }
    }
}
#endif
