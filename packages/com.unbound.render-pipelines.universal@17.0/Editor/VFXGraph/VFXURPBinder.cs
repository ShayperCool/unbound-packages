#if HAS_VFX_GRAPH
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Rendering.Universal.ShaderGraph;
using UnityEditor.ShaderGraph;
using UnityEditor.ShaderGraph.Internal;
using UnityEditor.VFX;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using ShaderID = Unity.Rendering.Universal.ShaderUtils.ShaderID;

namespace UnityEditor.VFX.URP
{
    internal class VFXURPBinder : VFXSRPBinder
    {
        public override string templatePath => "Packages/com.unity.render-pipelines.universal/Editor/VFXGraph/Shaders";
        public override string runtimePath => "Packages/com.unity.render-pipelines.universal/Runtime/VFXGraph/Shaders";
        public override string SRPAssetTypeStr => nameof(UniversalRenderPipelineAsset);
        public override Type SRPOutputDataType => typeof(VFXURPSubOutput);

        private static readonly FieldDescriptor kVfxInstanceID = new FieldDescriptor(
            StructFields.Attributes.name,
            "instanceID",
            "ATTRIBUTES_NEED_INSTANCEID",
            ShaderValueType.Uint,
            "INSTANCEID_SEMANTIC",
            string.Empty,
            StructFieldOptions.Static);

        private static readonly FieldDescriptor kVfxVertexID = new FieldDescriptor(
            StructFields.Attributes.name,
            "vertexID",
            "ATTRIBUTES_NEED_VERTEXID",
            ShaderValueType.Uint,
            "VERTEXID_SEMANTIC",
            "ATTRIBUTES_NEED_VERTEXID",
            StructFieldOptions.Static);

        private static readonly StructDescriptor kAttributesMeshVFX = new StructDescriptor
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
                kVfxInstanceID,
                StructFields.Attributes.weights,
                StructFields.Attributes.indices,
                kVfxVertexID,
            },
        };

        private static readonly FieldDescriptor[] kStandardSurfaceDescriptionInputFields = new[]
        {
            StructFields.SurfaceDescriptionInputs.ObjectSpaceNormal,
            StructFields.SurfaceDescriptionInputs.ViewSpaceNormal,
            StructFields.SurfaceDescriptionInputs.WorldSpaceNormal,
            StructFields.SurfaceDescriptionInputs.TangentSpaceNormal,
            StructFields.SurfaceDescriptionInputs.ObjectSpaceTangent,
            StructFields.SurfaceDescriptionInputs.ViewSpaceTangent,
            StructFields.SurfaceDescriptionInputs.WorldSpaceTangent,
            StructFields.SurfaceDescriptionInputs.TangentSpaceTangent,
            StructFields.SurfaceDescriptionInputs.ObjectSpaceBiTangent,
            StructFields.SurfaceDescriptionInputs.ViewSpaceBiTangent,
            StructFields.SurfaceDescriptionInputs.WorldSpaceBiTangent,
            StructFields.SurfaceDescriptionInputs.TangentSpaceBiTangent,
            StructFields.SurfaceDescriptionInputs.ObjectSpaceViewDirection,
            StructFields.SurfaceDescriptionInputs.ViewSpaceViewDirection,
            StructFields.SurfaceDescriptionInputs.WorldSpaceViewDirection,
            StructFields.SurfaceDescriptionInputs.TangentSpaceViewDirection,
            StructFields.SurfaceDescriptionInputs.ObjectSpacePosition,
            StructFields.SurfaceDescriptionInputs.ViewSpacePosition,
            StructFields.SurfaceDescriptionInputs.WorldSpacePosition,
            StructFields.SurfaceDescriptionInputs.AbsoluteWorldSpacePosition,
            StructFields.SurfaceDescriptionInputs.TangentSpacePosition,
            StructFields.SurfaceDescriptionInputs.ObjectSpacePositionPredisplacement,
            StructFields.SurfaceDescriptionInputs.ViewSpacePositionPredisplacement,
            StructFields.SurfaceDescriptionInputs.WorldSpacePositionPredisplacement,
            StructFields.SurfaceDescriptionInputs.AbsoluteWorldSpacePositionPredisplacement,
            StructFields.SurfaceDescriptionInputs.TangentSpacePositionPredisplacement,
            StructFields.SurfaceDescriptionInputs.ScreenPosition,
            StructFields.SurfaceDescriptionInputs.NDCPosition,
            StructFields.SurfaceDescriptionInputs.PixelPosition,
            StructFields.SurfaceDescriptionInputs.uv0,
            StructFields.SurfaceDescriptionInputs.uv1,
            StructFields.SurfaceDescriptionInputs.uv2,
            StructFields.SurfaceDescriptionInputs.uv3,
            StructFields.SurfaceDescriptionInputs.VertexColor,
            StructFields.SurfaceDescriptionInputs.FaceSign,
            StructFields.SurfaceDescriptionInputs.TimeParameters,
            StructFields.SurfaceDescriptionInputs.BoneWeights,
            StructFields.SurfaceDescriptionInputs.BoneIndices,
            StructFields.SurfaceDescriptionInputs.VertexID,
            StructFields.SurfaceDescriptionInputs.InstanceID,
            StructFields.SurfaceDescriptionInputs.elementToWorld,
            StructFields.SurfaceDescriptionInputs.worldToElement,
        };

        private static readonly FieldDescriptor[] kVaryingsElementSpaceFields = new[]
        {
            StructFields.Varyings.worldToElement0,
            StructFields.Varyings.worldToElement1,
            StructFields.Varyings.worldToElement2,
            StructFields.Varyings.elementToWorld0,
            StructFields.Varyings.elementToWorld1,
            StructFields.Varyings.elementToWorld2,
        };

        private static readonly DependencyCollection kElementSpaceDependencies = new DependencyCollection
        {
            new FieldDependency(StructFields.SurfaceDescriptionInputs.worldToElement, StructFields.Varyings.worldToElement0),
            new FieldDependency(StructFields.SurfaceDescriptionInputs.worldToElement, StructFields.Varyings.worldToElement1),
            new FieldDependency(StructFields.SurfaceDescriptionInputs.worldToElement, StructFields.Varyings.worldToElement2),
            new FieldDependency(StructFields.SurfaceDescriptionInputs.elementToWorld, StructFields.Varyings.elementToWorld0),
            new FieldDependency(StructFields.SurfaceDescriptionInputs.elementToWorld, StructFields.Varyings.elementToWorld1),
            new FieldDependency(StructFields.SurfaceDescriptionInputs.elementToWorld, StructFields.Varyings.elementToWorld2),
            new FieldDependency(StructFields.SurfaceDescriptionInputs.ObjectSpaceNormal, StructFields.SurfaceDescriptionInputs.elementToWorld),
            new FieldDependency(Fields.ObjectToWorld, StructFields.SurfaceDescriptionInputs.elementToWorld),
            new FieldDependency(StructFields.SurfaceDescriptionInputs.ObjectSpaceTangent, StructFields.SurfaceDescriptionInputs.worldToElement),
            new FieldDependency(StructFields.SurfaceDescriptionInputs.ObjectSpaceBiTangent, StructFields.SurfaceDescriptionInputs.worldToElement),
            new FieldDependency(StructFields.SurfaceDescriptionInputs.ObjectSpacePosition, StructFields.SurfaceDescriptionInputs.worldToElement),
            new FieldDependency(StructFields.SurfaceDescriptionInputs.ObjectSpaceViewDirection, StructFields.SurfaceDescriptionInputs.worldToElement),
            new FieldDependency(Fields.WorldToObject, StructFields.SurfaceDescriptionInputs.worldToElement),
            new FieldDependency(UniversalFields.NormalDropOffOS, StructFields.SurfaceDescriptionInputs.worldToElement),
        };

        private static readonly (PragmaDescriptor oldDesc, PragmaDescriptor newDesc)[] kPragmasReplacement = new[]
        {
            (Pragma.Vertex("vert"), Pragma.Vertex("VertVFX")),
            (Pragma.Target(ShaderModel.Target20), Pragma.Target(ShaderModel.Target45)),
            (Pragma.Target(ShaderModel.Target30), Pragma.Target(ShaderModel.Target45)),
            (Pragma.Target(ShaderModel.Target35), Pragma.Target(ShaderModel.Target45)),
            (Pragma.Target(ShaderModel.Target40), Pragma.Target(ShaderModel.Target45)),
        };

        public override bool IsShaderVFXCompatible(Shader shader)
        {
            if (shader == null)
                return false;
            return shader.TryGetMetadataOfType<UniversalMetadata>(out var metadata) && metadata != null && metadata.isVFXCompatible;
        }

        public override ShaderGraphBinder GetShaderGraphDescriptor(VFXContext context, VFXTaskCompiledData data)
        {
            var surfaceFields = new List<FieldDescriptor>(kStandardSurfaceDescriptionInputFields);
            if (data.SGInputs != null && data.SGInputs.fragInputs != null)
            {
                foreach (var fragInput in data.SGInputs.fragInputs)
                {
                    if (fragInput.Value != null)
                    {
                        var clrType = VFXExpression.TypeToType(fragInput.Value.valueType);
                        if (clrType != null && VFXSubTarget.kVFXShaderValueTypeMap.TryGetValue(clrType, out var sgValueType))
                        {
                            surfaceFields.Add(new FieldDescriptor(
                                StructFields.SurfaceDescriptionInputs.name,
                                fragInput.Key,
                                string.Empty,
                                sgValueType,
                                string.Empty,
                                string.Empty,
                                StructFieldOptions.Static));
                        }
                    }
                }
            }

            var surfaceDescInputs = new StructDescriptor
            {
                name = StructFields.SurfaceDescriptionInputs.name,
                packFields = false,
                populateWithCustomInterpolators = true,
                fields = surfaceFields.ToArray(),
            };

            return new ShaderGraphBinder
            {
                baseStructs = new StructCollection
                {
                    kAttributesMeshVFX,
                    Structs.VertexDescriptionInputs,
                    surfaceDescInputs,
                },
                varyingsAdditionalFields = kVaryingsElementSpaceFields,
                fieldDependencies = kElementSpaceDependencies,
                pragmasReplacement = kPragmasReplacement,
                useFragInputs = false,
            };
        }

        public override string GetShaderName(ShaderGraphVfxAsset shaderGraph)
        {
            if (shaderGraph == null)
                return string.Empty;

            string assetPath = AssetDatabase.GetAssetPath(shaderGraph);
            Shader shader = !string.IsNullOrEmpty(assetPath) ? AssetDatabase.LoadAssetAtPath<Shader>(assetPath) : null;
            if (shader != null && shader.TryGetMetadataOfType<UniversalMetadata>(out var metadata) && metadata != null)
            {
                switch (metadata.shaderID)
                {
                    case ShaderID.SG_Unlit: return "Unlit";
                    case ShaderID.SG_SpriteUnlit: return "Sprite Unlit";
                    case ShaderID.SG_Lit: return "Lit";
                    case ShaderID.SG_SpriteLit: return "Sprite Lit";
                    case ShaderID.SG_SpriteCustomLit: return "Sprite Custom Lit";
                    case ShaderID.SG_SixWaySmokeLit: return "Six-way Lit";
                }
            }

            return string.Empty;
        }

        private static bool TryLoadMetadata(ShaderGraphVfxAsset shaderGraph, out UniversalMetadata metadata, out Shader shader, out Material defaultMaterial)
        {
            metadata = null;
            shader = null;
            defaultMaterial = null;
            if (shaderGraph == null)
                return false;
            string assetPath = AssetDatabase.GetAssetPath(shaderGraph);
            if (string.IsNullOrEmpty(assetPath))
                return false;
            shader = AssetDatabase.LoadAssetAtPath<Shader>(assetPath);
            defaultMaterial = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            return shader != null && shader.TryGetMetadataOfType<UniversalMetadata>(out metadata) && metadata != null;
        }

        public override bool AllowMaterialOverride(ShaderGraphVfxAsset shaderGraph)
        {
            return TryLoadMetadata(shaderGraph, out var metadata, out _, out _) && metadata.allowMaterialOverride;
        }

        public override bool GetSupportsMotionVectorPerVertex(ShaderGraphVfxAsset shaderGraph, VFXMaterialSerializedSettings materialSettings)
        {
            return TryLoadMetadata(shaderGraph, out var metadata, out _, out _) && metadata.hasVertexModificationInMotionVector;
        }

        public override VFXAbstractRenderedOutput.BlendMode GetBlendModeFromMaterial(ShaderGraphVfxAsset shaderGraph, VFXMaterialSerializedSettings materialSettings)
        {
            if (!TryLoadMetadata(shaderGraph, out var metadata, out _, out var defaultMaterial))
                return VFXAbstractRenderedOutput.BlendMode.Opaque;

            var surfaceType = metadata.surfaceType;
            var alphaMode = metadata.alphaMode;

            if (metadata.allowMaterialOverride && materialSettings != null)
            {
                if (materialSettings.TryGetFloat("_Surface", defaultMaterial, out float surf))
                    surfaceType = (SurfaceType)Mathf.RoundToInt(surf);
                if (materialSettings.TryGetFloat("_Blend", defaultMaterial, out float blend))
                    alphaMode = (AlphaMode)Mathf.RoundToInt(blend);
            }

            if (surfaceType == SurfaceType.Opaque)
                return VFXAbstractRenderedOutput.BlendMode.Opaque;

            switch (alphaMode)
            {
                case AlphaMode.Additive:
                    return VFXAbstractRenderedOutput.BlendMode.Additive;
                case AlphaMode.Premultiply:
                    return VFXAbstractRenderedOutput.BlendMode.AlphaPremultiplied;
                default:
                    return VFXAbstractRenderedOutput.BlendMode.Alpha;
            }
        }

        public override bool TryGetCastShadowFromMaterial(ShaderGraphVfxAsset shaderGraph, VFXMaterialSerializedSettings materialSettings, out bool castShadow)
        {
            castShadow = false;
            if (!TryLoadMetadata(shaderGraph, out var metadata, out _, out var defaultMaterial))
                return false;

            castShadow = metadata.castShadows;
            if (metadata.allowMaterialOverride && materialSettings != null && materialSettings.TryGetFloat("_CastShadows", defaultMaterial, out float cs))
                castShadow = cs > 0.5f;
            return true;
        }

        public override bool TryGetQueueOffset(ShaderGraphVfxAsset shaderGraph, VFXMaterialSerializedSettings materialSettings, out int queueOffset)
        {
            queueOffset = 0;
            TryLoadMetadata(shaderGraph, out _, out _, out var defaultMaterial);
            if (materialSettings != null && materialSettings.TryGetFloat("_QueueOffset", defaultMaterial, out float q))
            {
                queueOffset = Mathf.RoundToInt(q);
                return true;
            }
            return false;
        }

        public override void SetupMaterial(Material material, bool hasMotionVector = false, bool hasShadowCasting = false, ShaderGraphVfxAsset shaderGraph = null)
        {
            if (material == null)
                return;

            material.SetShaderPassEnabled("MotionVectors", hasMotionVector);
            material.SetShaderPassEnabled("ShadowCaster", hasShadowCasting);

            if (!hasMotionVector)
                material.EnableKeyword("__VFX_DISABLE_MOTION_VECTOR");
            else
                material.DisableKeyword("__VFX_DISABLE_MOTION_VECTOR");

            if (!hasShadowCasting)
                material.EnableKeyword("__VFX_DISABLE_SHADOW_CASTER");
            else
                material.DisableKeyword("__VFX_DISABLE_SHADOW_CASTER");

            if (TryLoadMetadata(shaderGraph, out var metadata, out _, out _))
            {
                Unity.Rendering.Universal.ShaderUtils.UpdateMaterial(material, Unity.Rendering.Universal.ShaderUtils.MaterialUpdateType.ModifiedShader, metadata.shaderID);
            }
        }
    }

    internal class VFXLWRPBinder : VFXURPBinder
    {
        public override string SRPAssetTypeStr => "LightweightRenderPipelineAsset";
    }
}
#endif
