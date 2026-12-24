#if SHADERGRAPH_INSTALLED
using System;
using UnityEditor.ShaderGraph;
using ShaderID = Unity.Rendering.Universal.ShaderUtils.ShaderID;

namespace UnityEditor.Rendering.Universal.ShaderGraph
{
    [Serializable]
    internal sealed partial class UniversalSpriteLitSubTarget : UniversalSubTarget
    {
        protected override ShaderID shaderID => ShaderID.SG_SpriteLit;

        public UniversalSpriteLitSubTarget()
        {
            displayName = "Sprite Lit";
        }

        readonly SpriteGraphBlocks spriteBlocks = new SpriteGraphBlocks(hasMask: true, hasNormal: true);

        public override void GetActiveBlocks(ref TargetActiveBlockContext context)
        {
            context.AddBlock(BlockFields.VertexDescription.Position);
            context.AddBlock(BlockFields.VertexDescription.Normal);
            context.AddBlock(BlockFields.VertexDescription.Tangent);
            spriteBlocks.Activate(ref context, target != null && target.alphaClip);
        }

        public override void GetFields(ref TargetFieldContext context)
        {
            base.GetFields(ref context);
            context.AddField(Fields.GraphVertex);
            context.AddField(Fields.GraphPixel);
            context.AddField(StructFields.Attributes.positionOS);
            context.AddField(StructFields.Attributes.uv0);
            context.AddField(StructFields.Attributes.color);
            context.AddField(StructFields.Varyings.positionCS);
            context.AddField(StructFields.Varyings.positionWS);
            context.AddField(StructFields.Varyings.texCoord0);
            context.AddField(StructFields.Varyings.color);
        }

        public override void Setup(ref TargetSetupContext context)
        {
#if HAS_VFX_GRAPH
            if (TargetsVFX())
                context.AddCustomEditorForRenderPipeline("UnityEditor.VFX.VFXGenericShaderGraphMaterialGUI", typeof(UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset));
            else
#endif
                context.AddCustomEditorForRenderPipeline("UnityEditor.ShaderGraphSpriteGUI", typeof(UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset));

            var litIncludes = BuildCommonPreGraphIncludes();
            litIncludes.Add("Packages/com.unity.render-pipelines.universal/Editor/2D/ShaderGraph/Includes/SpriteLitPass.hlsl", IncludeLocation.Postgraph);

            var normalIncludes = BuildCommonPreGraphIncludes();
            normalIncludes.Add("Packages/com.unity.render-pipelines.universal/Editor/2D/ShaderGraph/Includes/SpriteNormalPass.hlsl", IncludeLocation.Postgraph);

            var fwdIncludes = BuildCommonPreGraphIncludes();
            fwdIncludes.Add("Packages/com.unity.render-pipelines.universal/Editor/2D/ShaderGraph/Includes/SpriteForwardPass.hlsl", IncludeLocation.Postgraph);

            var keywords = new KeywordCollection
            {
                new KeywordDescriptor { displayName = "Shape Light 0", referenceName = "USE_SHAPE_LIGHT_TYPE_0", type = KeywordType.Boolean, definition = KeywordDefinition.MultiCompile, scope = KeywordScope.Global, stages = KeywordShaderStage.Fragment },
                new KeywordDescriptor { displayName = "Shape Light 1", referenceName = "USE_SHAPE_LIGHT_TYPE_1", type = KeywordType.Boolean, definition = KeywordDefinition.MultiCompile, scope = KeywordScope.Global, stages = KeywordShaderStage.Fragment },
                new KeywordDescriptor { displayName = "Shape Light 2", referenceName = "USE_SHAPE_LIGHT_TYPE_2", type = KeywordType.Boolean, definition = KeywordDefinition.MultiCompile, scope = KeywordScope.Global, stages = KeywordShaderStage.Fragment },
                new KeywordDescriptor { displayName = "Shape Light 3", referenceName = "USE_SHAPE_LIGHT_TYPE_3", type = KeywordType.Boolean, definition = KeywordDefinition.MultiCompile, scope = KeywordScope.Global, stages = KeywordShaderStage.Fragment },
            };

            var states = new RenderStateCollection
            {
                RenderState.Cull(Cull.Off),
                RenderState.ZWrite(ZWrite.Off),
                RenderState.Blend(Blend.SrcAlpha, Blend.OneMinusSrcAlpha),
            };

            var subShader = new SubShaderDescriptor
            {
                pipelineTag = UniversalTarget.kPipelineTag,
                renderType = "Transparent",
                renderQueue = "Transparent",
                generatesPreview = true,
                passes = new PassCollection
                {
                    new PassDescriptor
                    {
                        displayName = "Sprite Lit",
                        referenceName = "SHADERPASS_2D",
                        lightMode = "Universal2D",
                        useInPreview = true,
                        passTemplatePath = UniversalTarget.kTemplatePath,
                        sharedTemplateDirectories = UniversalTarget.kSharedTemplateDirectories,
                        structs = BuildCommonStructs(),
                        fieldDependencies = FieldDependencies.Default,
                        customInterpolators = kCommonCustomInterpolators,
                        renderStates = states,
                        pragmas = BuildCommonPragmas(false),
                        defines = BuildAlphaClipDefines(),
                        keywords = keywords,
                        includes = litIncludes,
                        validVertexBlocks = new[] { BlockFields.VertexDescription.Position, BlockFields.VertexDescription.Normal, BlockFields.VertexDescription.Tangent },
                        validPixelBlocks = spriteBlocks.pixelBlocks,
                    },
                    new PassDescriptor
                    {
                        displayName = "Sprite Normal",
                        referenceName = "SHADERPASS_2D_NORMAL",
                        lightMode = "NormalsRendering",
                        useInPreview = false,
                        passTemplatePath = UniversalTarget.kTemplatePath,
                        sharedTemplateDirectories = UniversalTarget.kSharedTemplateDirectories,
                        structs = BuildCommonStructs(),
                        fieldDependencies = FieldDependencies.Default,
                        customInterpolators = kCommonCustomInterpolators,
                        renderStates = states,
                        pragmas = BuildCommonPragmas(false),
                        defines = BuildAlphaClipDefines(),
                        includes = normalIncludes,
                        validVertexBlocks = new[] { BlockFields.VertexDescription.Position, BlockFields.VertexDescription.Normal, BlockFields.VertexDescription.Tangent },
                        validPixelBlocks = spriteBlocks.pixelBlocks,
                    },
                    new PassDescriptor
                    {
                        displayName = "Sprite Forward",
                        referenceName = "SHADERPASS_2D_FORWARD",
                        lightMode = "UniversalForward",
                        useInPreview = false,
                        passTemplatePath = UniversalTarget.kTemplatePath,
                        sharedTemplateDirectories = UniversalTarget.kSharedTemplateDirectories,
                        structs = BuildCommonStructs(),
                        fieldDependencies = FieldDependencies.Default,
                        customInterpolators = kCommonCustomInterpolators,
                        renderStates = states,
                        pragmas = BuildCommonPragmas(false),
                        defines = BuildAlphaClipDefines(),
                        includes = fwdIncludes,
                        validVertexBlocks = new[] { BlockFields.VertexDescription.Position, BlockFields.VertexDescription.Normal, BlockFields.VertexDescription.Tangent },
                        validPixelBlocks = spriteBlocks.pixelBlocks,
                    },
                },
            };

            context.AddSubShader(PostProcessSubShader(subShader));
        }
    }
}
#endif
