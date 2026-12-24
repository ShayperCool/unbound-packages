#if SHADERGRAPH_INSTALLED
using System;
using UnityEditor.ShaderGraph;
using UnityEngine;
using ShaderID = Unity.Rendering.Universal.ShaderUtils.ShaderID;
#if HAS_VFX_GRAPH
using UnityEditor.VFX;
#endif

namespace UnityEditor.Rendering.Universal.ShaderGraph
{
    [Serializable]
    internal abstract partial class UniversalSubTarget : SubTarget<UniversalTarget>, IHasMetadata
#if HAS_VFX_GRAPH
        , IRequireVFXContext
#endif
    {
        protected const string kCoreInclude = "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl";
        protected const string kLightingInclude = "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl";
        protected const string kFunctionsInclude = "Packages/com.unity.shadergraph/ShaderGraphLibrary/Functions.hlsl";
        protected const string kSgFunctionsInclude = "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ShaderGraphFunctions.hlsl";
        protected const string kVaryingsInclude = "Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/Varyings.hlsl";

#if HAS_VFX_GRAPH
        [NonSerialized] protected VFXContext m_ContextVFX;
        [NonSerialized] protected VFXTaskCompiledData m_TaskDataVFX;

        public bool TargetsVFX() => m_ContextVFX != null;

        public void ConfigureContextData(VFXContext context, VFXTaskCompiledData data)
        {
            m_ContextVFX = context;
            m_TaskDataVFX = data;
        }
#else
        public bool TargetsVFX() => false;
#endif

        protected virtual ShaderID shaderID => ShaderID.Unknown;

        string IHasMetadata.identifier => GetType().Name;

        public virtual ScriptableObject GetMetadataObject(GraphDataReadOnly graph)
        {
            var meta = ScriptableObject.CreateInstance<UniversalMetadata>();
            meta.hideFlags = HideFlags.HideInHierarchy;
            meta.shaderID = shaderID;
            if (target != null)
            {
                meta.isVFXCompatible = target.SupportsVFX();
                meta.allowMaterialOverride = target.allowMaterialOverride;
                meta.surfaceType = target.surfaceType;
                meta.alphaMode = target.alphaMode;
                meta.castShadows = target.castShadows;
            }
            meta.hasVertexModificationInMotionVector = false;
            return meta;
        }

        public override bool IsActive() => true;

        public override void GetFields(ref TargetFieldContext context)
        {
            context.AddField(StructFields.Attributes.instanceID);
            context.AddField(StructFields.Varyings.instanceID);
#if HAS_VFX_GRAPH
            if (TargetsVFX())
                VFXSubTarget.GetFields(ref context, m_ContextVFX);
#endif
        }

        public override void GetPropertiesGUI(ref TargetPropertyGUIContext context, Action onChange, Action<string> registerUndo) { }

        protected SubShaderDescriptor PostProcessSubShader(SubShaderDescriptor subShaderDescriptor)
        {
#if HAS_VFX_GRAPH
            if (TargetsVFX())
                return VFXSubTarget.PostProcessSubShader(subShaderDescriptor, m_ContextVFX, m_TaskDataVFX);
#endif
            return subShaderDescriptor;
        }

        protected IncludeCollection BuildCommonPreGraphIncludes()
        {
            return new IncludeCollection
            {
                { kCoreInclude, IncludeLocation.Pregraph },
                { kLightingInclude, IncludeLocation.Pregraph },
                { kSgFunctionsInclude, IncludeLocation.Pregraph },
                { kFunctionsInclude, IncludeLocation.Pregraph },
                { kVaryingsInclude, IncludeLocation.Postgraph },
            };
        }

        protected static readonly StructDescriptor kUniversalVaryings = new StructDescriptor
        {
            name = StructFields.Varyings.name,
            packFields = true,
            populateWithCustomInterpolators = true,
            fields = new[]
            {
                StructFields.Varyings.positionCS,
                StructFields.Varyings.positionWS,
                StructFields.Varyings.normalWS,
                StructFields.Varyings.tangentWS,
                StructFields.Varyings.texCoord0,
                StructFields.Varyings.texCoord1,
                StructFields.Varyings.texCoord2,
                StructFields.Varyings.texCoord3,
                StructFields.Varyings.color,
                StructFields.Varyings.screenPosition,
                StructFields.Varyings.instanceID,
                StructFields.Varyings.cullFace,
            },
        };

        protected static readonly StructDescriptor kUniversalSurfaceDescriptionInputs = new StructDescriptor
        {
            name = Structs.SurfaceDescriptionInputs.name,
            packFields = Structs.SurfaceDescriptionInputs.packFields,
            populateWithCustomInterpolators = true,
            fields = Structs.SurfaceDescriptionInputs.fields,
        };

        protected static readonly CustomInterpSubGen.Collection kCommonCustomInterpolators = new CustomInterpSubGen.Collection
        {
            CustomInterpSubGen.Descriptor.MakeBlock(CustomInterpSubGen.Splice.k_spliceCopyToSDI, "output", "input"),
            CustomInterpSubGen.Descriptor.MakeFunc(CustomInterpSubGen.Splice.k_splicePreSurface, "CustomInterpolatorPassThroughFunc", "Varyings", "VertexDescription", "CUSTOMINTERPOLATOR_VARYPASSTHROUGH_FUNC"),
        };

        protected StructCollection BuildCommonStructs()
        {
            return new StructCollection
            {
                Structs.Attributes,
                kUniversalVaryings,
                Structs.VertexDescriptionInputs,
                kUniversalSurfaceDescriptionInputs,
            };
        }

        protected PragmaCollection BuildCommonPragmas(bool withFog = true)
        {
            var p = new PragmaCollection
            {
                Pragma.Target(ShaderModel.Target35),
                Pragma.Vertex("vert"),
                Pragma.Fragment("frag"),
                Pragma.MultiCompileInstancing,
            };
            if (withFog)
                p.Add(Pragma.MultiCompileFog);
            return p;
        }

        protected DefineCollection BuildAlphaClipDefines()
        {
            var defines = new DefineCollection();
            if (target != null && target.alphaClip)
            {
                defines.Add(new KeywordDescriptor
                {
                    displayName = "Alpha Clip",
                    referenceName = "_ALPHATEST_ON",
                    type = KeywordType.Boolean,
                    definition = KeywordDefinition.ShaderFeature,
                    scope = KeywordScope.Local,
                    stages = KeywordShaderStage.Fragment,
                }, 1);
            }
            if (target != null && target.disableTint)
            {
                defines.Add(new KeywordDescriptor
                {
                    displayName = "Disable Color Tint",
                    referenceName = "_DISABLE_COLOR_TINT",
                    type = KeywordType.Boolean,
                    definition = KeywordDefinition.Predefined,
                    scope = KeywordScope.Local,
                    stages = KeywordShaderStage.Fragment,
                }, 1);
            }
            return defines;
        }

        protected KeywordCollection BuildLightingKeywords()
        {
            var keywords = new KeywordCollection
            {
                new KeywordDescriptor
                {
                    displayName = "Main Light Shadows",
                    referenceName = "_MAIN_LIGHT_SHADOWS",
                    type = KeywordType.Boolean,
                    definition = KeywordDefinition.MultiCompile,
                    scope = KeywordScope.Global,
                    stages = KeywordShaderStage.Fragment,
                },
                new KeywordDescriptor
                {
                    displayName = "Main Light Shadow Cascades",
                    referenceName = "_MAIN_LIGHT_SHADOWS_CASCADE",
                    type = KeywordType.Boolean,
                    definition = KeywordDefinition.MultiCompile,
                    scope = KeywordScope.Global,
                    stages = KeywordShaderStage.Fragment,
                },
                new KeywordDescriptor
                {
                    displayName = "Additional Lights",
                    referenceName = "_ADDITIONAL_LIGHTS",
                    type = KeywordType.Boolean,
                    definition = KeywordDefinition.MultiCompile,
                    scope = KeywordScope.Global,
                    stages = KeywordShaderStage.Fragment,
                },
                new KeywordDescriptor
                {
                    displayName = "Additional Light Shadows",
                    referenceName = "_ADDITIONAL_LIGHT_SHADOWS",
                    type = KeywordType.Boolean,
                    definition = KeywordDefinition.MultiCompile,
                    scope = KeywordScope.Global,
                    stages = KeywordShaderStage.Fragment,
                },
                new KeywordDescriptor
                {
                    displayName = "Forward+",
                    referenceName = "_FORWARD_PLUS",
                    type = KeywordType.Boolean,
                    definition = KeywordDefinition.MultiCompile,
                    scope = KeywordScope.Global,
                    stages = KeywordShaderStage.Fragment,
                },
                new KeywordDescriptor
                {
                    displayName = "Probe Volumes",
                    referenceName = "PROBE_VOLUMES",
                    type = KeywordType.Enum,
                    definition = KeywordDefinition.MultiCompile,
                    scope = KeywordScope.Global,
                    stages = KeywordShaderStage.Fragment,
                    entries = new[]
                    {
                        new KeywordEntry { displayName = "Off", referenceName = "" },
                        new KeywordEntry { displayName = "L1", referenceName = "L1" },
                        new KeywordEntry { displayName = "L2", referenceName = "L2" },
                    },
                },
                new KeywordDescriptor
                {
                    displayName = "Use Legacy Lightmaps",
                    referenceName = "USE_LEGACY_LIGHTMAPS",
                    type = KeywordType.Boolean,
                    definition = KeywordDefinition.MultiCompile,
                    scope = KeywordScope.Global,
                    stages = KeywordShaderStage.Fragment,
                },
                new KeywordDescriptor
                {
                    displayName = "Soft Shadows",
                    referenceName = "_SHADOWS_SOFT",
                    type = KeywordType.Boolean,
                    definition = KeywordDefinition.MultiCompile,
                    scope = KeywordScope.Global,
                    stages = KeywordShaderStage.Fragment,
                },
                new KeywordDescriptor
                {
                    displayName = "SSAO",
                    referenceName = "_SCREEN_SPACE_OCCLUSION",
                    type = KeywordType.Boolean,
                    definition = KeywordDefinition.MultiCompile,
                    scope = KeywordScope.Global,
                    stages = KeywordShaderStage.Fragment,
                },
                new KeywordDescriptor
                {
                    displayName = "Reflection Probe Blending",
                    referenceName = "_REFLECTION_PROBE_BLENDING",
                    type = KeywordType.Boolean,
                    definition = KeywordDefinition.MultiCompile,
                    scope = KeywordScope.Global,
                    stages = KeywordShaderStage.Fragment,
                },
                new KeywordDescriptor
                {
                    displayName = "Lightmap",
                    referenceName = "LIGHTMAP_ON",
                    type = KeywordType.Boolean,
                    definition = KeywordDefinition.MultiCompile,
                    scope = KeywordScope.Global,
                    stages = KeywordShaderStage.Fragment,
                },
                new KeywordDescriptor
                {
                    displayName = "Directional Lightmap",
                    referenceName = "DIRLIGHTMAP_COMBINED",
                    type = KeywordType.Boolean,
                    definition = KeywordDefinition.MultiCompile,
                    scope = KeywordScope.Global,
                    stages = KeywordShaderStage.Fragment,
                },
            };
            if (!TargetsVFX())
            {
                keywords.Add(new KeywordDescriptor
                {
                    displayName = "DOTS Instancing",
                    referenceName = "DOTS_INSTANCING_ON",
                    type = KeywordType.Boolean,
                    definition = KeywordDefinition.MultiCompile,
                    scope = KeywordScope.Global,
                    stages = KeywordShaderStage.All,
                });
            }
            return keywords;
        }

        protected RenderStateCollection BuildDepthRenderStates(bool writeColor)
        {
            var states = new RenderStateCollection();
            if (target != null)
            {
                switch (target.renderFace)
                {
                    case RenderFace.Both: states.Add(RenderState.Cull(Cull.Off)); break;
                    case RenderFace.Back: states.Add(RenderState.Cull(Cull.Front)); break;
                    default: states.Add(RenderState.Cull(Cull.Back)); break;
                }
            }
            states.Add(RenderState.ZWrite(ZWrite.On));
            if (!writeColor)
                states.Add(RenderState.ColorMask("ColorMask 0"));
            return states;
        }

        protected PassDescriptor BuildShadowCasterPass()
        {
            var includes = BuildCommonPreGraphIncludes();
            includes.Add("Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/ShadowCasterPass.hlsl", IncludeLocation.Postgraph);
            var shadowKeywords = new KeywordCollection
            {
                new KeywordDescriptor
                {
                    displayName = "Casting Punctual Light Shadow",
                    referenceName = "_CASTING_PUNCTUAL_LIGHT_SHADOW",
                    type = KeywordType.Boolean,
                    definition = KeywordDefinition.MultiCompile,
                    scope = KeywordScope.Global,
                    stages = KeywordShaderStage.Vertex,
                },
            };
            return new PassDescriptor
            {
                displayName = "ShadowCaster",
                referenceName = "SHADERPASS_SHADOWCASTER",
                lightMode = "ShadowCaster",
                requiredFields = new FieldCollection
                {
                    StructFields.Attributes.normalOS,
                    StructFields.Varyings.positionWS,
                    StructFields.Varyings.normalWS,
                },
                useInPreview = false,
                passTemplatePath = TargetsVFX() ? UniversalTarget.kTemplatePath : UniversalTarget.kMeshTemplatePath,
                sharedTemplateDirectories = UniversalTarget.kSharedTemplateDirectories,
                structs = BuildCommonStructs(),
                fieldDependencies = FieldDependencies.Default,
                customInterpolators = kCommonCustomInterpolators,
                renderStates = BuildDepthRenderStates(false),
                pragmas = BuildCommonPragmas(false),
                defines = BuildAlphaClipDefines(),
                keywords = shadowKeywords,
                includes = includes,
                validVertexBlocks = new[] { BlockFields.VertexDescription.Position, BlockFields.VertexDescription.Normal, BlockFields.VertexDescription.Tangent },
                validPixelBlocks = new[] { BlockFields.SurfaceDescription.Alpha, BlockFields.SurfaceDescription.AlphaClipThreshold },
            };
        }

        protected PassDescriptor BuildDepthOnlyPass()
        {
            var includes = BuildCommonPreGraphIncludes();
            includes.Add("Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/DepthOnlyPass.hlsl", IncludeLocation.Postgraph);
            return new PassDescriptor
            {
                displayName = "DepthOnly",
                referenceName = "SHADERPASS_DEPTHONLY",
                lightMode = "DepthOnly",
                useInPreview = false,
                passTemplatePath = TargetsVFX() ? UniversalTarget.kTemplatePath : UniversalTarget.kMeshTemplatePath,
                sharedTemplateDirectories = UniversalTarget.kSharedTemplateDirectories,
                structs = BuildCommonStructs(),
                fieldDependencies = FieldDependencies.Default,
                customInterpolators = kCommonCustomInterpolators,
                renderStates = BuildDepthRenderStates(false),
                pragmas = BuildCommonPragmas(false),
                defines = BuildAlphaClipDefines(),
                includes = includes,
                validVertexBlocks = new[] { BlockFields.VertexDescription.Position, BlockFields.VertexDescription.Normal, BlockFields.VertexDescription.Tangent },
                validPixelBlocks = new[] { BlockFields.SurfaceDescription.Alpha, BlockFields.SurfaceDescription.AlphaClipThreshold },
            };
        }
        protected PassDescriptor BuildDepthNormalsPass(bool forwardOnly = false)
        {
            var includes = BuildCommonPreGraphIncludes();
            includes.Add("Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/DepthNormalsOnlyPass.hlsl", IncludeLocation.Postgraph);
            return new PassDescriptor
            {
                displayName = "DepthNormals",
                referenceName = "SHADERPASS_DEPTHNORMALSONLY",
                lightMode = forwardOnly ? "DepthNormalsOnly" : "DepthNormals",
                keywords = new KeywordCollection
                {
                    new KeywordDescriptor
                    {
                        displayName = "GBuffer Normals Oct",
                        referenceName = "_GBUFFER_NORMALS_OCT",
                        type = KeywordType.Boolean,
                        definition = KeywordDefinition.MultiCompile,
                        scope = KeywordScope.Global,
                        stages = KeywordShaderStage.Fragment,
                    }
                },
                requiredFields = new FieldCollection
                {
                    StructFields.Attributes.normalOS,
                    StructFields.Varyings.normalWS,
                },
                useInPreview = false,
                passTemplatePath = TargetsVFX() ? UniversalTarget.kTemplatePath : UniversalTarget.kMeshTemplatePath,
                sharedTemplateDirectories = UniversalTarget.kSharedTemplateDirectories,
                structs = BuildCommonStructs(),
                fieldDependencies = FieldDependencies.Default,
                customInterpolators = kCommonCustomInterpolators,
                renderStates = BuildDepthRenderStates(true),
                pragmas = BuildCommonPragmas(false),
                defines = BuildAlphaClipDefines(),
                includes = includes,
                validVertexBlocks = new[] { BlockFields.VertexDescription.Position, BlockFields.VertexDescription.Normal, BlockFields.VertexDescription.Tangent },
                validPixelBlocks = new[] { BlockFields.SurfaceDescription.NormalTS, BlockFields.SurfaceDescription.NormalWS, BlockFields.SurfaceDescription.NormalOS, BlockFields.SurfaceDescription.Alpha, BlockFields.SurfaceDescription.AlphaClipThreshold },
            };
        }
    }
}
#endif
