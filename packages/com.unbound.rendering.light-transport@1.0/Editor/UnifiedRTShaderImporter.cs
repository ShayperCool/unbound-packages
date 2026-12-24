using System.IO;
using System.Text;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEditor.Rendering.UnifiedRayTracing
{
    [ScriptedImporter(1, "urtshader")]
    internal class UnifiedRTShaderImporter : ScriptedImporter
    {
        private const string ComputeRaygenInclude =
            "Packages/com.unity.rendering.light-transport/Runtime/UnifiedRayTracing/Compute/ComputeRaygenShader.hlsl";
        private const string HardwareRaygenInclude =
            "Packages/com.unity.rendering.light-transport/Runtime/UnifiedRayTracing/Hardware/HardwareRaygenShader.hlsl";

        public override void OnImportAsset(AssetImportContext ctx)
        {
            string body = File.Exists(ctx.assetPath) ? File.ReadAllText(ctx.assetPath) : string.Empty;

            var computeBuilder = new StringBuilder(body.Length + 256);
            computeBuilder.AppendLine("#define UNIFIED_RT_BACKEND_COMPUTE 1");
            if (!body.Contains("pragma kernel MainRayGenShader"))
                computeBuilder.AppendLine("#pragma kernel MainRayGenShader");
            if (!body.Contains("pragma kernel ComputeIndirectDispatchDims"))
                computeBuilder.AppendLine("#pragma kernel ComputeIndirectDispatchDims");
            computeBuilder.AppendLine(body);
            computeBuilder.Append("#include_with_pragmas \"");
            computeBuilder.Append(ComputeRaygenInclude);
            computeBuilder.AppendLine("\"");

            ComputeShader computeShader = ShaderUtil.CreateComputeShaderAsset(ctx, computeBuilder.ToString());
            ctx.AddObjectToAsset("ComputeShader", computeShader);
            ctx.SetMainObject(computeShader);

            var hwBuilder = new StringBuilder(body.Length + 256);
            hwBuilder.AppendLine("#define UNIFIED_RT_BACKEND_HARDWARE 1");
            hwBuilder.AppendLine(body);
            hwBuilder.Append("#include_with_pragmas \"");
            hwBuilder.Append(HardwareRaygenInclude);
            hwBuilder.AppendLine("\"");

            RayTracingShader rayTracingShader = ShaderUtil.CreateRayTracingShaderAsset(ctx, hwBuilder.ToString());
            ctx.AddObjectToAsset("RayTracingShader", rayTracingShader);
        }
    }
}
