using System;
using UnityEditor.ShaderGraph;
using UnityEditor.ShaderGraph.Internal;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEditor.VFX
{
    internal class ShaderGraphBinder
    {
        public StructCollection baseStructs;
        public FieldDescriptor[] varyingsAdditionalFields;
        public DependencyCollection fieldDependencies;
        public (PragmaDescriptor oldDesc, PragmaDescriptor newDesc)[] pragmasReplacement;
        public bool useFragInputs;
    }

    internal abstract class VFXSRPBinder
    {
        public abstract string templatePath { get; }
        public abstract string runtimePath { get; }
        public abstract string SRPAssetTypeStr { get; }
        public abstract Type SRPOutputDataType { get; }

        public virtual bool IsShaderVFXCompatible(Shader shader) => false;

        public virtual string GetShaderName(ShaderGraphVfxAsset shaderGraph) => string.Empty;

        public virtual void SetupMaterial(Material material, bool hasMotionVector = false, bool hasShadowCasting = false, ShaderGraphVfxAsset shaderGraph = null)
        {
        }

        public virtual bool GetSupportsMotionVectorPerVertex(ShaderGraphVfxAsset shaderGraph, VFXMaterialSerializedSettings materialSettings) => false;

        public virtual bool AllowMaterialOverride(ShaderGraphVfxAsset shaderGraph) => false;

        public virtual bool TryGetQueueOffset(ShaderGraphVfxAsset shaderGraph, VFXMaterialSerializedSettings materialSettings, out int queueOffset)
        {
            queueOffset = 0;
            return false;
        }

        public virtual bool TryGetCastShadowFromMaterial(ShaderGraphVfxAsset shaderGraph, VFXMaterialSerializedSettings materialSettings, out bool castShadow)
        {
            castShadow = false;
            return false;
        }

        public virtual VFXAbstractRenderedOutput.BlendMode GetBlendModeFromMaterial(ShaderGraphVfxAsset shaderGraph, VFXMaterialSerializedSettings materialSettings)
        {
            return VFXAbstractRenderedOutput.BlendMode.Opaque;
        }

        public virtual ShaderGraphBinder GetShaderGraphDescriptor(VFXContext context, VFXTaskCompiledData data)
        {
            return new ShaderGraphBinder();
        }
    }

    internal sealed class VFXBuiltInRPBinder : VFXSRPBinder
    {
        public override string templatePath => "Packages/com.unity.visualeffectgraph/Shaders";
        public override string runtimePath => "Packages/com.unity.visualeffectgraph/Shaders";
        public override string SRPAssetTypeStr => string.Empty;
        public override Type SRPOutputDataType => typeof(VFXBuiltInSubOutput);
    }

    internal sealed class VFXBuiltInSubOutput : VFXSRPSubOutput
    {
    }
}
