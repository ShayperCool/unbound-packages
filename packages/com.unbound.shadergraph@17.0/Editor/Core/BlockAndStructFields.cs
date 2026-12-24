using UnityEditor.ShaderGraph;
using UnityEditor.ShaderGraph.Internal;
using UnityEngine;

namespace UnityEditor.Rendering.BuiltIn
{
    public static class ShaderKeywordStrings
    {
        public static readonly string MainLightShadows = "_MAIN_LIGHT_SHADOWS";
        public static readonly string MainLightShadowCascades = "_MAIN_LIGHT_SHADOWS_CASCADE";
        public static readonly string MainLightShadowScreen = "_MAIN_LIGHT_SHADOWS_SCREEN";
        public static readonly string CastingPunctualLightShadow = "_CASTING_PUNCTUAL_LIGHT_SHADOW";
        public static readonly string AdditionalLightsVertex = "_ADDITIONAL_LIGHTS_VERTEX";
        public static readonly string AdditionalLightsPixel = "_ADDITIONAL_LIGHTS";
        public static readonly string AdditionalLightShadows = "_ADDITIONAL_LIGHT_SHADOWS";
        public static readonly string ReflectionProbeBoxProjection = "_REFLECTION_PROBE_BOX_PROJECTION";
        public static readonly string ReflectionProbeBlending = "_REFLECTION_PROBE_BLENDING";
        public static readonly string SoftShadows = "_SHADOWS_SOFT";
        public static readonly string MixedLightingSubtractive = "_MIXED_LIGHTING_SUBTRACTIVE";
        public static readonly string LightmapShadowMixing = "LIGHTMAP_SHADOW_MIXING";
        public static readonly string ShadowsShadowMask = "SHADOWS_SHADOWMASK";
        public static readonly string LIGHTMAP_ON = "LIGHTMAP_ON";
        public static readonly string DYNAMICLIGHTMAP_ON = "DYNAMICLIGHTMAP_ON";
        public static readonly string DIRLIGHTMAP_COMBINED = "DIRLIGHTMAP_COMBINED";
        public static readonly string _ALPHATEST_ON = "_ALPHATEST_ON";
        public static readonly string _GBUFFER_NORMALS_OCT = "_GBUFFER_NORMALS_OCT";
        public static readonly string ScreenSpaceOcclusion = "_SCREEN_SPACE_OCCLUSION";
        public static readonly string EDITOR_VISUALIZATION = "EDITOR_VISUALIZATION";
    }
}

namespace UnityEditor.Rendering.BuiltIn.ShaderGraph
{
    internal static class BuiltInFields
    {
        public const string kTag = "BuiltIn";
        public static FieldDescriptor AlphaClip = new FieldDescriptor(kTag, "AlphaClip", "_ALPHATEST_ON 1");
        public static FieldDescriptor VelocityPrecomputed = new FieldDescriptor(kTag, "VelocityPrecomputed", "_ADD_PRECOMPUTED_VELOCITY");
    }
}

namespace UnityEditor.ShaderGraph
{
    public static class BlockFields
    {
        public struct VertexDescription
        {
            public static string name = "VertexDescription";
            public static BlockFieldDescriptor Position = new BlockFieldDescriptor(name, "Position", "Position", "", new PositionControl(CoordinateSpace.Object), ShaderStage.Vertex);
            public static BlockFieldDescriptor Normal = new BlockFieldDescriptor(name, "Normal", "Normal", "", new NormalControl(CoordinateSpace.Object), ShaderStage.Vertex);
            public static BlockFieldDescriptor Tangent = new BlockFieldDescriptor(name, "Tangent", "Tangent", "", new TangentControl(CoordinateSpace.Object), ShaderStage.Vertex);
        }

        public struct SurfaceDescription
        {
            public static string name = "SurfaceDescription";
            public static BlockFieldDescriptor BaseColor = new BlockFieldDescriptor(name, "BaseColor", "Base Color", "", new ColorControl(Color.grey, false), ShaderStage.Fragment);
            public static BlockFieldDescriptor NormalOS = new BlockFieldDescriptor(name, "NormalOS", "Normal (Object Space)", "NORMAL_DROPOFF_OS 1", new NormalControl(CoordinateSpace.Object), ShaderStage.Fragment);
            public static BlockFieldDescriptor NormalTS = new BlockFieldDescriptor(name, "NormalTS", "Normal (Tangent Space)", "NORMAL_DROPOFF_TS 1", new NormalControl(CoordinateSpace.Tangent), ShaderStage.Fragment);
            public static BlockFieldDescriptor NormalWS = new BlockFieldDescriptor(name, "NormalWS", "Normal (World Space)", "NORMAL_DROPOFF_WS 1", new NormalControl(CoordinateSpace.World), ShaderStage.Fragment);
            public static BlockFieldDescriptor Emission = new BlockFieldDescriptor(name, "Emission", "Emission", "", new ColorControl(Color.black, true), ShaderStage.Fragment);
            public static BlockFieldDescriptor Metallic = new BlockFieldDescriptor(name, "Metallic", "Metallic", "", new FloatControl(0f), ShaderStage.Fragment);
            public static BlockFieldDescriptor Specular = new BlockFieldDescriptor(name, "Specular", "Specular Color", "", new ColorControl(Color.grey, false), ShaderStage.Fragment);
            public static BlockFieldDescriptor Smoothness = new BlockFieldDescriptor(name, "Smoothness", "Smoothness", "", new FloatControl(0.5f), ShaderStage.Fragment);
            public static BlockFieldDescriptor Occlusion = new BlockFieldDescriptor(name, "Occlusion", "Ambient Occlusion", "", new FloatControl(1f), ShaderStage.Fragment);
            public static BlockFieldDescriptor Alpha = new BlockFieldDescriptor(name, "Alpha", "Alpha", "", new FloatControl(1f), ShaderStage.Fragment);
            public static BlockFieldDescriptor AlphaClipThreshold = new BlockFieldDescriptor(name, "AlphaClipThreshold", "Alpha Clip Threshold", "", new FloatControl(0.5f), ShaderStage.Fragment);
            public static BlockFieldDescriptor CoatMask = new BlockFieldDescriptor(name, "CoatMask", "Coat Mask", "", new FloatControl(0f), ShaderStage.Fragment);
            public static BlockFieldDescriptor CoatSmoothness = new BlockFieldDescriptor(name, "CoatSmoothness", "Coat Smoothness", "", new FloatControl(0f), ShaderStage.Fragment);
            public static BlockFieldDescriptor MapRightTopBack = new BlockFieldDescriptor(name, "MapRightTopBack", "Map (Right, Top, Back)", "", new ColorRGBAControl(Color.white), ShaderStage.Fragment);
            public static BlockFieldDescriptor MapLeftBottomFront = new BlockFieldDescriptor(name, "MapLeftBottomFront", "Map (Left, Bottom, Front)", "", new ColorRGBAControl(Color.white), ShaderStage.Fragment);
            public static BlockFieldDescriptor AbsorptionStrength = new BlockFieldDescriptor(name, "AbsorptionStrength", "Absorption Strength", "", new FloatControl(0f), ShaderStage.Fragment);
        }

        public struct SurfaceDescriptionLegacy
        {
            public static string name = "SurfaceDescription";
            public static BlockFieldDescriptor SpriteColor = new BlockFieldDescriptor(name, "SpriteColor", "Color", "", new ColorRGBAControl(Color.white), ShaderStage.Fragment);
        }
    }

    public static class StructFields
    {
        public struct Attributes
        {
            public static string name = "Attributes";
            public static FieldDescriptor positionOS = new FieldDescriptor(name, "positionOS", "ATTRIBUTES_NEED_POSITION", ShaderValueType.Float3, "POSITION", "", StructFieldOptions.Static);
            public static FieldDescriptor normalOS = new FieldDescriptor(name, "normalOS", "ATTRIBUTES_NEED_NORMAL", ShaderValueType.Float3, "NORMAL", "", StructFieldOptions.Optional);
            public static FieldDescriptor tangentOS = new FieldDescriptor(name, "tangentOS", "ATTRIBUTES_NEED_TANGENT", ShaderValueType.Float4, "TANGENT", "", StructFieldOptions.Optional);
            public static FieldDescriptor uv0 = new FieldDescriptor(name, "uv0", "ATTRIBUTES_NEED_TEXCOORD0", ShaderValueType.Float4, "TEXCOORD0", "", StructFieldOptions.Optional);
            public static FieldDescriptor uv1 = new FieldDescriptor(name, "uv1", "ATTRIBUTES_NEED_TEXCOORD1", ShaderValueType.Float4, "TEXCOORD1", "", StructFieldOptions.Optional);
            public static FieldDescriptor uv2 = new FieldDescriptor(name, "uv2", "ATTRIBUTES_NEED_TEXCOORD2", ShaderValueType.Float4, "TEXCOORD2", "", StructFieldOptions.Optional);
            public static FieldDescriptor uv3 = new FieldDescriptor(name, "uv3", "ATTRIBUTES_NEED_TEXCOORD3", ShaderValueType.Float4, "TEXCOORD3", "", StructFieldOptions.Optional);
            public static FieldDescriptor color = new FieldDescriptor(name, "color", "ATTRIBUTES_NEED_COLOR", ShaderValueType.Float4, "COLOR", "", StructFieldOptions.Optional);
            public static FieldDescriptor weights = new FieldDescriptor(name, "weights", "ATTRIBUTES_NEED_BLENDWEIGHTS", ShaderValueType.Float4, "BLENDWEIGHTS", "FEATURES_GRAPH_VERTEX_SKINNING", StructFieldOptions.Optional);
            public static FieldDescriptor indices = new FieldDescriptor(name, "indices", "ATTRIBUTES_NEED_BLENDINDICES", ShaderValueType.Uint4, "BLENDINDICES", "FEATURES_GRAPH_VERTEX_SKINNING", StructFieldOptions.Optional);
            public static FieldDescriptor instanceID = new FieldDescriptor(name, "instanceID", "ATTRIBUTES_NEED_INSTANCEID", ShaderValueType.Uint, "SV_InstanceID", "UNITY_ANY_INSTANCING_ENABLED", StructFieldOptions.Optional);
            public static FieldDescriptor vertexID = new FieldDescriptor(name, "vertexID", "ATTRIBUTES_NEED_VERTEXID", ShaderValueType.Uint, "SV_VertexID", "FEATURES_GRAPH_VERTEX", StructFieldOptions.Optional);
        }

        public struct Varyings
        {
            public static string name = "Varyings";
            public static FieldDescriptor positionCS = new FieldDescriptor(name, "positionCS", "", ShaderValueType.Float4, "SV_POSITION", "", StructFieldOptions.Static);
            public static FieldDescriptor positionWS = new FieldDescriptor(name, "positionWS", "VARYINGS_NEED_POSITION_WS", ShaderValueType.Float3, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor positionPredisplacementWS = new FieldDescriptor(name, "positionPredisplacementWS", "VARYINGS_NEED_POSITIONPREDISPLACEMENT_WS", ShaderValueType.Float3, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor normalWS = new FieldDescriptor(name, "normalWS", "VARYINGS_NEED_NORMAL_WS", ShaderValueType.Float3, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor tangentWS = new FieldDescriptor(name, "tangentWS", "VARYINGS_NEED_TANGENT_WS", ShaderValueType.Float4, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor texCoord0 = new FieldDescriptor(name, "texCoord0", "VARYINGS_NEED_TEXCOORD0", ShaderValueType.Float4, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor texCoord1 = new FieldDescriptor(name, "texCoord1", "VARYINGS_NEED_TEXCOORD1", ShaderValueType.Float4, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor texCoord2 = new FieldDescriptor(name, "texCoord2", "VARYINGS_NEED_TEXCOORD2", ShaderValueType.Float4, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor texCoord3 = new FieldDescriptor(name, "texCoord3", "VARYINGS_NEED_TEXCOORD3", ShaderValueType.Float4, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor color = new FieldDescriptor(name, "color", "VARYINGS_NEED_COLOR", ShaderValueType.Float4, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor screenPosition = new FieldDescriptor(name, "screenPosition", "VARYINGS_NEED_SCREENPOSITION", ShaderValueType.Float4, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor instanceID = new FieldDescriptor(name, "instanceID", "VARYINGS_NEED_INSTANCEID", ShaderValueType.Uint, "SV_InstanceID", "UNITY_ANY_INSTANCING_ENABLED", StructFieldOptions.Optional);
            public static FieldDescriptor stereoTargetEyeIndexAsBlendIdx0 = new FieldDescriptor(name, "stereoTargetEyeIndexAsBlendIdx0", "", ShaderValueType.Uint, "BLENDINDICES0", "UNITY_STEREO_INSTANCING_ENABLED", StructFieldOptions.Optional);
            public static FieldDescriptor stereoTargetEyeIndexAsRTArrayIdx = new FieldDescriptor(name, "stereoTargetEyeIndexAsRTArrayIdx", "", ShaderValueType.Uint, "SV_RenderTargetArrayIndex", "UNITY_STEREO_MULTIVIEW_ENABLED", StructFieldOptions.Optional);
            public static FieldDescriptor cullFace = new FieldDescriptor(name, "cullFace", "VARYINGS_NEED_CULLFACE", ShaderValueType.Boolean, "FRONT_FACE_SEMANTIC", "", StructFieldOptions.Optional);
            public static FieldDescriptor vertexID = new FieldDescriptor(name, "vertexID", "VARYINGS_NEED_VERTEXID", ShaderValueType.Uint, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor elementToWorld0 = new FieldDescriptor(name, "elementToWorld0", "VARYINGS_NEED_ELEMENT_TO_WORLD", ShaderValueType.Float4, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor elementToWorld1 = new FieldDescriptor(name, "elementToWorld1", "VARYINGS_NEED_ELEMENT_TO_WORLD", ShaderValueType.Float4, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor elementToWorld2 = new FieldDescriptor(name, "elementToWorld2", "VARYINGS_NEED_ELEMENT_TO_WORLD", ShaderValueType.Float4, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor worldToElement0 = new FieldDescriptor(name, "worldToElement0", "VARYINGS_NEED_WORLD_TO_ELEMENT", ShaderValueType.Float4, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor worldToElement1 = new FieldDescriptor(name, "worldToElement1", "VARYINGS_NEED_WORLD_TO_ELEMENT", ShaderValueType.Float4, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor worldToElement2 = new FieldDescriptor(name, "worldToElement2", "VARYINGS_NEED_WORLD_TO_ELEMENT", ShaderValueType.Float4, "", "", StructFieldOptions.Optional);
        }

        public struct SurfaceDescriptionInputs
        {
            public static string name = "SurfaceDescriptionInputs";
            public static FieldDescriptor ObjectSpaceNormal = new FieldDescriptor(name, "ObjectSpaceNormal", "", ShaderValueType.Float3, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor ViewSpaceNormal = new FieldDescriptor(name, "ViewSpaceNormal", "", ShaderValueType.Float3, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor WorldSpaceNormal = new FieldDescriptor(name, "WorldSpaceNormal", "", ShaderValueType.Float3, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor TangentSpaceNormal = new FieldDescriptor(name, "TangentSpaceNormal", "", ShaderValueType.Float3, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor ObjectSpaceTangent = new FieldDescriptor(name, "ObjectSpaceTangent", "", ShaderValueType.Float3, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor ViewSpaceTangent = new FieldDescriptor(name, "ViewSpaceTangent", "", ShaderValueType.Float3, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor WorldSpaceTangent = new FieldDescriptor(name, "WorldSpaceTangent", "", ShaderValueType.Float3, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor TangentSpaceTangent = new FieldDescriptor(name, "TangentSpaceTangent", "", ShaderValueType.Float3, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor ObjectSpaceBiTangent = new FieldDescriptor(name, "ObjectSpaceBiTangent", "", ShaderValueType.Float3, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor ViewSpaceBiTangent = new FieldDescriptor(name, "ViewSpaceBiTangent", "", ShaderValueType.Float3, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor WorldSpaceBiTangent = new FieldDescriptor(name, "WorldSpaceBiTangent", "", ShaderValueType.Float3, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor TangentSpaceBiTangent = new FieldDescriptor(name, "TangentSpaceBiTangent", "", ShaderValueType.Float3, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor ObjectSpaceViewDirection = new FieldDescriptor(name, "ObjectSpaceViewDirection", "", ShaderValueType.Float3, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor ViewSpaceViewDirection = new FieldDescriptor(name, "ViewSpaceViewDirection", "", ShaderValueType.Float3, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor WorldSpaceViewDirection = new FieldDescriptor(name, "WorldSpaceViewDirection", "", ShaderValueType.Float3, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor TangentSpaceViewDirection = new FieldDescriptor(name, "TangentSpaceViewDirection", "", ShaderValueType.Float3, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor ObjectSpacePosition = new FieldDescriptor(name, "ObjectSpacePosition", "", ShaderValueType.Float3, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor ViewSpacePosition = new FieldDescriptor(name, "ViewSpacePosition", "", ShaderValueType.Float3, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor WorldSpacePosition = new FieldDescriptor(name, "WorldSpacePosition", "", ShaderValueType.Float3, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor AbsoluteWorldSpacePosition = new FieldDescriptor(name, "AbsoluteWorldSpacePosition", "", ShaderValueType.Float3, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor TangentSpacePosition = new FieldDescriptor(name, "TangentSpacePosition", "", ShaderValueType.Float3, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor ObjectSpacePositionPredisplacement = new FieldDescriptor(name, "ObjectSpacePositionPredisplacement", "", ShaderValueType.Float3, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor ViewSpacePositionPredisplacement = new FieldDescriptor(name, "ViewSpacePositionPredisplacement", "", ShaderValueType.Float3, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor WorldSpacePositionPredisplacement = new FieldDescriptor(name, "WorldSpacePositionPredisplacement", "", ShaderValueType.Float3, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor AbsoluteWorldSpacePositionPredisplacement = new FieldDescriptor(name, "AbsoluteWorldSpacePositionPredisplacement", "", ShaderValueType.Float3, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor TangentSpacePositionPredisplacement = new FieldDescriptor(name, "TangentSpacePositionPredisplacement", "", ShaderValueType.Float3, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor ScreenPosition = new FieldDescriptor(name, "ScreenPosition", "", ShaderValueType.Float4, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor NDCPosition = new FieldDescriptor(name, "NDCPosition", "", ShaderValueType.Float2, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor PixelPosition = new FieldDescriptor(name, "PixelPosition", "", ShaderValueType.Float2, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor uv0 = new FieldDescriptor(name, "uv0", "", ShaderValueType.Float4, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor uv1 = new FieldDescriptor(name, "uv1", "", ShaderValueType.Float4, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor uv2 = new FieldDescriptor(name, "uv2", "", ShaderValueType.Float4, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor uv3 = new FieldDescriptor(name, "uv3", "", ShaderValueType.Float4, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor VertexColor = new FieldDescriptor(name, "VertexColor", "", ShaderValueType.Float4, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor FaceSign = new FieldDescriptor(name, "FaceSign", "", ShaderValueType.Float, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor TimeParameters = new FieldDescriptor(name, "TimeParameters", "", ShaderValueType.Float3, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor BoneWeights = new FieldDescriptor(name, "BoneWeights", "", ShaderValueType.Float4, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor BoneIndices = new FieldDescriptor(name, "BoneIndices", "", ShaderValueType.Uint4, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor VertexID = new FieldDescriptor(name, "VertexID", "", ShaderValueType.Uint, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor InstanceID = new FieldDescriptor(name, "InstanceID", "", ShaderValueType.Uint, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor elementToWorld = new FieldDescriptor(name, "elementToWorld", "", ShaderValueType.Matrix4, "", "", StructFieldOptions.Optional);
            public static FieldDescriptor worldToElement = new FieldDescriptor(name, "worldToElement", "", ShaderValueType.Matrix4, "", "", StructFieldOptions.Optional);
        }
    }

    public static class Structs
    {
        public static StructDescriptor Attributes = new StructDescriptor
        {
            name = StructFields.Attributes.name,
            packFields = false,
            fields = new[]
            {
                StructFields.Attributes.positionOS,
                StructFields.Attributes.normalOS,
                StructFields.Attributes.tangentOS,
                StructFields.Attributes.uv0,
                StructFields.Attributes.uv1,
                StructFields.Attributes.uv2,
                StructFields.Attributes.uv3,
                StructFields.Attributes.color,
                StructFields.Attributes.instanceID,
                StructFields.Attributes.vertexID,
            }
        };

        public static StructDescriptor VertexDescriptionInputs = new StructDescriptor
        {
            name = "VertexDescriptionInputs",
            packFields = false,
            fields = new[]
            {
                StructFields.Attributes.positionOS,
                StructFields.Attributes.normalOS,
                StructFields.Attributes.tangentOS,
                StructFields.Attributes.uv0,
                StructFields.Attributes.color,
            }
        };

        public static StructDescriptor SurfaceDescriptionInputs = new StructDescriptor
        {
            name = "SurfaceDescriptionInputs",
            packFields = false,
            fields = new[]
            {
                StructFields.Varyings.positionWS,
                StructFields.Varyings.normalWS,
                StructFields.Varyings.tangentWS,
                StructFields.Varyings.texCoord0,
                StructFields.Varyings.color,
                StructFields.Varyings.screenPosition,
            }
        };
    }

    public static class Fields
    {
        public const string kFeatures = "features";
        public const string kSurfaceType = "SurfaceType";
        public const string kBlendMode = "BlendMode";
        public const string kTransforms = "Transforms";

        public static FieldDescriptor GraphVertex = new FieldDescriptor(kFeatures, "graphVertex", "FEATURES_GRAPH_VERTEX");
        public static FieldDescriptor GraphPixel = new FieldDescriptor(kFeatures, "graphPixel", "FEATURES_GRAPH_PIXEL");
        public static FieldDescriptor GraphVFX = new FieldDescriptor(kFeatures, "graphVFX", "FEATURES_GRAPH_VFX");
        public static FieldDescriptor GraphColorInterp = new FieldDescriptor(kFeatures, "graphColorInterp", "FEATURES_GRAPH_COLOR_INTERP");
        public static FieldDescriptor AlphaTest = new FieldDescriptor(kSurfaceType, "AlphaTest", "_ALPHATEST_ON 1");
        public static FieldDescriptor AlphaToMask = new FieldDescriptor(kSurfaceType, "AlphaToMask", "_ALPHATOMASK_ON 1");
        public static FieldDescriptor BlendAlpha = new FieldDescriptor(kBlendMode, "Alpha", "_SURFACE_TYPE_TRANSPARENT 1");
        public static FieldDescriptor DoubleSided = new FieldDescriptor(kFeatures, "DoubleSided", "_DOUBLESIDED_ON 1");
        public static FieldDescriptor LodCrossFade = new FieldDescriptor(kFeatures, "LodCrossFade", "LOD_FADE_CROSSFADE");
        public static FieldDescriptor IsPreview = new FieldDescriptor(kFeatures, "IsPreview", "SHADERGRAPH_PREVIEW 1");
        public static FieldDescriptor ObjectToWorld = new FieldDescriptor(kTransforms, "ObjectToWorld", "");
        public static FieldDescriptor WorldToObject = new FieldDescriptor(kTransforms, "WorldToObject", "");
    }

    public static class FieldDependencies
    {
        public static DependencyCollection VertexDescription = new DependencyCollection();
        public static DependencyCollection Varyings = new DependencyCollection();
        public static DependencyCollection SurfaceDescription = new DependencyCollection();
        public static DependencyCollection Default = new DependencyCollection();
    }

    public static class CanvasProperties
    {
        public static readonly Texture2DShaderProperty MainTex = new Texture2DShaderProperty
        {
            displayName = "MainTex",
            overrideReferenceName = "_MainTex",
        };
        public static readonly Vector1ShaderProperty AlphaTest = new Vector1ShaderProperty
        {
            displayName = "AlphaTest",
            overrideReferenceName = "_AlphaTest",
        };
        public static readonly Vector4ShaderProperty ClipRect = new Vector4ShaderProperty
        {
            displayName = "ClipRect",
            overrideReferenceName = "_ClipRect",
        };
        public static readonly Vector1ShaderProperty ColorMask = new Vector1ShaderProperty
        {
            displayName = "ColorMask",
            overrideReferenceName = "_ColorMask",
            value = 15f,
        };
        public static readonly Vector1ShaderProperty Stencil = new Vector1ShaderProperty
        {
            displayName = "Stencil",
            overrideReferenceName = "_Stencil",
        };
        public static readonly Vector1ShaderProperty StencilComp = new Vector1ShaderProperty
        {
            displayName = "StencilComp",
            overrideReferenceName = "_StencilComp",
            value = 8f,
        };
        public static readonly Vector1ShaderProperty StencilOp = new Vector1ShaderProperty
        {
            displayName = "StencilOp",
            overrideReferenceName = "_StencilOp",
        };
        public static readonly Vector1ShaderProperty StencilReadMask = new Vector1ShaderProperty
        {
            displayName = "StencilReadMask",
            overrideReferenceName = "_StencilReadMask",
            value = 255f,
        };
        public static readonly Vector1ShaderProperty StencilWriteMask = new Vector1ShaderProperty
        {
            displayName = "StencilWriteMask",
            overrideReferenceName = "_StencilWriteMask",
            value = 255f,
        };
        public static readonly Vector1ShaderProperty UIMaskSoftnessX = new Vector1ShaderProperty
        {
            displayName = "UIMaskSoftnessX",
            overrideReferenceName = "_UIMaskSoftnessX",
        };
        public static readonly Vector1ShaderProperty UIMaskSoftnessY = new Vector1ShaderProperty
        {
            displayName = "UIMaskSoftnessY",
            overrideReferenceName = "_UIMaskSoftnessY",
        };
    }
}
