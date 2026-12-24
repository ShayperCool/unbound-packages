using System.IO;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace UnityEditor.TerrainTools
{
#if USE_UNIVERSAL_RENDERPIPELINE && USE_HIGH_DEFINITION_RENDERPIPELINE
    [ScriptedImporter(0, new[] { "urpterraintoolshader", "hdrpterraintoolshader" })]
#elif USE_UNIVERSAL_RENDERPIPELINE
    [ScriptedImporter(1, "urpterraintoolshader")]
#elif USE_HIGH_DEFINITION_RENDERPIPELINE
    [ScriptedImporter(2, "hdrpterraintoolshader")]
#endif
    internal class TerrainToolsShaderImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext ctx)
        {
            string source = File.ReadAllText(ctx.assetPath);
            Shader shader = ShaderUtil.CreateShaderAsset(ctx, source, false);
            if (shader != null)
            {
                ctx.AddObjectToAsset("MainAsset", shader);
                ctx.SetMainObject(shader);
            }
        }
    }
}
