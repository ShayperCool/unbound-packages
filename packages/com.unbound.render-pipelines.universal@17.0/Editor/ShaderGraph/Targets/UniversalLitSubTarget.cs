#if SHADERGRAPH_INSTALLED
using System;
using UnityEditor.ShaderGraph;
using UnityEngine;
using ShaderID = Unity.Rendering.Universal.ShaderUtils.ShaderID;

namespace UnityEditor.Rendering.Universal.ShaderGraph
{
    [Serializable]
    internal sealed partial class UniversalLitSubTarget : UniversalSubTarget
    {
        [SerializeField] private WorkflowMode m_WorkflowMode = WorkflowMode.Metallic;
        [SerializeField] private NormalDropOffSpace m_NormalDropOffSpace = NormalDropOffSpace.Tangent;
        [SerializeField] private bool m_ClearCoat = false;

        protected override ShaderID shaderID => ShaderID.SG_Lit;

        public UniversalLitSubTarget()
        {
            displayName = "Lit";
        }

        public override void GetActiveBlocks(ref TargetActiveBlockContext context)
        {
            context.AddBlock(BlockFields.VertexDescription.Position);
            context.AddBlock(BlockFields.VertexDescription.Normal);
            context.AddBlock(BlockFields.VertexDescription.Tangent);

            context.AddBlock(BlockFields.SurfaceDescription.BaseColor);
            context.AddBlock(BlockFields.SurfaceDescription.NormalTS, m_NormalDropOffSpace == NormalDropOffSpace.Tangent);
            context.AddBlock(BlockFields.SurfaceDescription.NormalWS, m_NormalDropOffSpace == NormalDropOffSpace.World);
            context.AddBlock(BlockFields.SurfaceDescription.NormalOS, m_NormalDropOffSpace == NormalDropOffSpace.Object);
            context.AddBlock(BlockFields.SurfaceDescription.Metallic, m_WorkflowMode == WorkflowMode.Metallic);
            context.AddBlock(BlockFields.SurfaceDescription.Specular, m_WorkflowMode == WorkflowMode.Specular);
            context.AddBlock(BlockFields.SurfaceDescription.Smoothness);
            context.AddBlock(BlockFields.SurfaceDescription.Emission);
            context.AddBlock(BlockFields.SurfaceDescription.Occlusion);
            context.AddBlock(BlockFields.SurfaceDescription.Alpha);
            context.AddBlock(BlockFields.SurfaceDescription.AlphaClipThreshold, target != null && target.alphaClip);
        }

        public override void GetFields(ref TargetFieldContext context)
        {
            base.GetFields(ref context);
            context.AddField(Fields.GraphVertex);
            context.AddField(Fields.GraphPixel);
            context.AddField(StructFields.Attributes.positionOS);
            context.AddField(StructFields.Attributes.normalOS);
            context.AddField(StructFields.Attributes.tangentOS);
            context.AddField(StructFields.Attributes.uv1);
            context.AddField(StructFields.Varyings.positionCS);
            context.AddField(StructFields.Varyings.positionWS);
            context.AddField(StructFields.Varyings.normalWS);
            context.AddField(StructFields.Varyings.tangentWS);
            context.AddField(StructFields.Varyings.texCoord1);
            context.AddField(UniversalFields.NormalDropOffOS, m_NormalDropOffSpace == NormalDropOffSpace.Object);
            context.AddField(UniversalFields.NormalDropOffTS, m_NormalDropOffSpace == NormalDropOffSpace.Tangent);
            context.AddField(UniversalFields.NormalDropOffWS, m_NormalDropOffSpace == NormalDropOffSpace.World);
        }

        public override void Setup(ref TargetSetupContext context)
        {
#if HAS_VFX_GRAPH
            if (TargetsVFX())
                context.AddCustomEditorForRenderPipeline("UnityEditor.VFX.VFXGenericShaderGraphMaterialGUI", typeof(UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset));
#endif
            var fwdIncludes = BuildCommonPreGraphIncludes();
            fwdIncludes.Add("Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/PBRForwardPass.hlsl", IncludeLocation.Postgraph);

            var gbufIncludes = BuildCommonPreGraphIncludes();
            gbufIncludes.Add("Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/PBRGBufferPass.hlsl", IncludeLocation.Postgraph);

            var defines = BuildAlphaClipDefines();
            if (m_WorkflowMode == WorkflowMode.Specular)
            {
                defines.Add(new KeywordDescriptor
                {
                    displayName = "Specular Setup",
                    referenceName = "_SPECULAR_SETUP",
                    type = KeywordType.Boolean,
                    definition = KeywordDefinition.ShaderFeature,
                    scope = KeywordScope.Local,
                    stages = KeywordShaderStage.Fragment,
                }, 1);
            }
            if (m_NormalDropOffSpace == NormalDropOffSpace.Tangent)
            {
                defines.Add(new KeywordDescriptor
                {
                    displayName = "Normal Map",
                    referenceName = "_NORMALMAP",
                    type = KeywordType.Boolean,
                    definition = KeywordDefinition.Predefined,
                    scope = KeywordScope.Local,
                    stages = KeywordShaderStage.Fragment,
                }, 1);
            }
            else if (m_NormalDropOffSpace == NormalDropOffSpace.World)
            {
                defines.Add(new KeywordDescriptor
                {
                    displayName = "Normal Dropoff WS",
                    referenceName = "_NORMAL_DROPOFF_WS",
                    type = KeywordType.Boolean,
                    definition = KeywordDefinition.Predefined,
                    scope = KeywordScope.Local,
                    stages = KeywordShaderStage.Fragment,
                }, 1);
            }
            else if (m_NormalDropOffSpace == NormalDropOffSpace.Object)
            {
                defines.Add(new KeywordDescriptor
                {
                    displayName = "Normal Dropoff OS",
                    referenceName = "_NORMAL_DROPOFF_OS",
                    type = KeywordType.Boolean,
                    definition = KeywordDefinition.Predefined,
                    scope = KeywordScope.Local,
                    stages = KeywordShaderStage.Fragment,
                }, 1);
            }

            var validPixel = new[]
            {
                BlockFields.SurfaceDescription.BaseColor,
                BlockFields.SurfaceDescription.NormalTS,
                BlockFields.SurfaceDescription.NormalWS,
                BlockFields.SurfaceDescription.NormalOS,
                BlockFields.SurfaceDescription.Metallic,
                BlockFields.SurfaceDescription.Specular,
                BlockFields.SurfaceDescription.Smoothness,
                BlockFields.SurfaceDescription.Emission,
                BlockFields.SurfaceDescription.Occlusion,
                BlockFields.SurfaceDescription.Alpha,
                BlockFields.SurfaceDescription.AlphaClipThreshold,
            };
            var validVert = new[]
            {
                BlockFields.VertexDescription.Position,
                BlockFields.VertexDescription.Normal,
                BlockFields.VertexDescription.Tangent,
            };

            string passTemplate = TargetsVFX() ? UniversalTarget.kTemplatePath : UniversalTarget.kMeshTemplatePath;
            var passes = new PassCollection
            {
                new PassDescriptor
                {
                    displayName = "Universal Forward",
                    referenceName = "SHADERPASS_FORWARD",
                    lightMode = "UniversalForward",
                    useInPreview = true,
                    passTemplatePath = passTemplate,
                    sharedTemplateDirectories = UniversalTarget.kSharedTemplateDirectories,
                    structs = BuildCommonStructs(),
                    fieldDependencies = FieldDependencies.Default,
                    customInterpolators = kCommonCustomInterpolators,
                    renderStates = target != null ? target.BuildRenderStates() : new RenderStateCollection(),
                    pragmas = BuildCommonPragmas(true),
                    defines = defines,
                    keywords = BuildLightingKeywords(),
                    includes = fwdIncludes,
                    validVertexBlocks = validVert,
                    validPixelBlocks = validPixel,
                },
            };

            if (target == null || target.surfaceType == SurfaceType.Opaque)
            {
                var gbufKeywords = BuildLightingKeywords();
                gbufKeywords.Add(new KeywordDescriptor
                {
                    displayName = "GBuffer Normals Oct",
                    referenceName = "_GBUFFER_NORMALS_OCT",
                    type = KeywordType.Boolean,
                    definition = KeywordDefinition.MultiCompile,
                    scope = KeywordScope.Global,
                    stages = KeywordShaderStage.Fragment,
                });
                passes.Add(new PassDescriptor
                {
                    displayName = "GBuffer",
                    referenceName = "SHADERPASS_GBUFFER",
                    lightMode = "UniversalGBuffer",
                    useInPreview = false,
                    passTemplatePath = passTemplate,
                    sharedTemplateDirectories = UniversalTarget.kSharedTemplateDirectories,
                    structs = BuildCommonStructs(),
                    fieldDependencies = FieldDependencies.Default,
                    customInterpolators = kCommonCustomInterpolators,
                    renderStates = target != null ? target.BuildRenderStates() : new RenderStateCollection(),
                    pragmas = BuildCommonPragmas(false),
                    defines = defines,
                    keywords = gbufKeywords,
                    includes = gbufIncludes,
                    validVertexBlocks = validVert,
                    validPixelBlocks = validPixel,
                });
            }

            if (target == null || target.castShadows)
                passes.Add(BuildShadowCasterPass());
            passes.Add(BuildDepthOnlyPass());
            if (target == null || target.surfaceType == SurfaceType.Opaque)
                passes.Add(BuildDepthNormalsPass());

            bool isTransparent = target != null && target.surfaceType == SurfaceType.Transparent;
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
