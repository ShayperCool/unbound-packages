#if SHADERGRAPH_INSTALLED
using System;
using UnityEditor.ShaderGraph;
using UnityEngine;

namespace UnityEditor.Rendering.Universal.ShaderGraph
{
    [Serializable]
    internal sealed partial class UniversalDecalSubTarget : UniversalSubTarget
    {
        public UniversalDecalSubTarget()
        {
            displayName = "Decal";
        }

        public override void GetActiveBlocks(ref TargetActiveBlockContext context)
        {
            context.AddBlock(BlockFields.VertexDescription.Position);
            context.AddBlock(BlockFields.SurfaceDescription.BaseColor);
            context.AddBlock(BlockFields.SurfaceDescription.Alpha);
            context.AddBlock(BlockFields.SurfaceDescription.NormalTS);
            context.AddBlock(BlockFields.SurfaceDescription.Metallic);
            context.AddBlock(BlockFields.SurfaceDescription.Smoothness);
            context.AddBlock(BlockFields.SurfaceDescription.Emission);
            context.AddBlock(BlockFields.SurfaceDescription.Occlusion);
        }

        public override void GetFields(ref TargetFieldContext context)
        {
            context.AddField(Fields.GraphVertex);
            context.AddField(Fields.GraphPixel);
            context.AddField(StructFields.Attributes.positionOS);
            context.AddField(StructFields.Varyings.positionCS);
            context.AddField(StructFields.Varyings.positionWS);
        }

        public override void Setup(ref TargetSetupContext context)
        {
            var includes = BuildCommonPreGraphIncludes();
            includes.Add("Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/UnlitPass.hlsl", IncludeLocation.Postgraph);

            context.AddSubShader(new SubShaderDescriptor
            {
                pipelineTag = UniversalTarget.kPipelineTag,
                renderType = "Overlay",
                renderQueue = "Transparent",
                generatesPreview = true,
                passes = new PassCollection
                {
                    new PassDescriptor
                    {
                        displayName = "DecalProjectorForwardEmissive",
                        referenceName = "SHADERPASS_DECAL",
                        lightMode = "UniversalForward",
                        useInPreview = true,
                        passTemplatePath = UniversalTarget.kMeshTemplatePath,
                        sharedTemplateDirectories = GenerationUtils.GetDefaultSharedTemplateDirectories(),
                        structs = BuildCommonStructs(),
                        fieldDependencies = FieldDependencies.Default,
                        customInterpolators = kCommonCustomInterpolators,
                        renderStates = new RenderStateCollection { RenderState.Cull(Cull.Back), RenderState.ZWrite(ZWrite.Off), RenderState.Blend(Blend.SrcAlpha, Blend.OneMinusSrcAlpha) },
                        pragmas = BuildCommonPragmas(false),
                        includes = includes,
                        validVertexBlocks = new[] { BlockFields.VertexDescription.Position },
                        validPixelBlocks = new[] { BlockFields.SurfaceDescription.BaseColor, BlockFields.SurfaceDescription.Alpha, BlockFields.SurfaceDescription.Emission },
                    },
                },
            });
        }
    }
}
#endif
