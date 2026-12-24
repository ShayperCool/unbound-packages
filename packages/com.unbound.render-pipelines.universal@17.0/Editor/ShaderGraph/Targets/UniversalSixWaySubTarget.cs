#if SHADERGRAPH_INSTALLED
using System;
using UnityEditor.ShaderGraph;
using ShaderID = Unity.Rendering.Universal.ShaderUtils.ShaderID;

namespace UnityEditor.Rendering.Universal.ShaderGraph
{
    [Serializable]
    internal sealed partial class UniversalSixWaySubTarget : UniversalSubTarget
    {
        protected override ShaderID shaderID => ShaderID.SG_SixWaySmokeLit;

        public UniversalSixWaySubTarget()
        {
            displayName = "Six-Way";
        }

        public override void GetActiveBlocks(ref TargetActiveBlockContext context)
        {
            context.AddBlock(BlockFields.VertexDescription.Position);
            context.AddBlock(BlockFields.SurfaceDescription.BaseColor);
            context.AddBlock(BlockFields.SurfaceDescription.Alpha);
            context.AddBlock(BlockFields.SurfaceDescription.Emission);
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

        public override void Setup(ref TargetSetupContext context)
        {
#if HAS_VFX_GRAPH
            if (TargetsVFX())
                context.AddCustomEditorForRenderPipeline("UnityEditor.VFX.VFXGenericShaderGraphMaterialGUI", typeof(UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset));
#endif
            var includes = BuildCommonPreGraphIncludes();
            includes.Add("Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/UnlitPass.hlsl", IncludeLocation.Postgraph);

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
                        displayName = "SixWayForward",
                        referenceName = "SHADERPASS_SIXWAY",
                        lightMode = "UniversalForward",
                        useInPreview = true,
                        passTemplatePath = TargetsVFX() ? UniversalTarget.kTemplatePath : UniversalTarget.kMeshTemplatePath,
                        sharedTemplateDirectories = UniversalTarget.kSharedTemplateDirectories,
                        structs = BuildCommonStructs(),
                        fieldDependencies = FieldDependencies.Default,
                        customInterpolators = kCommonCustomInterpolators,
                        renderStates = target != null ? target.BuildRenderStates() : new RenderStateCollection(),
                        pragmas = BuildCommonPragmas(true),
                        includes = includes,
                        validVertexBlocks = new[] { BlockFields.VertexDescription.Position },
                        validPixelBlocks = new[] { BlockFields.SurfaceDescription.BaseColor, BlockFields.SurfaceDescription.Alpha, BlockFields.SurfaceDescription.Emission },
                    },
                },
            };
            context.AddSubShader(PostProcessSubShader(subShader));
        }
    }
}
#endif
