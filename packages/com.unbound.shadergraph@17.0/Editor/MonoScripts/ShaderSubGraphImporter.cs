using System.IO;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace UnityEditor.ShaderGraph
{
    [ScriptedImporter(1, new[] { "shadersubgraph" }, 0)]
    internal class ShaderSubGraphImporter : ScriptedImporter
    {
        public const string Extension = "shadersubgraph";

        [HideInInspector, SerializeField]
        private string documentationPath;

        public override void OnImportAsset(AssetImportContext ctx)
        {
            var asset = ScriptableObject.CreateInstance<SubGraphAsset>();
            asset.name = Path.GetFileNameWithoutExtension(ctx.assetPath);
            asset.path = ctx.assetPath;
            asset.documentationPath = documentationPath;
            asset.isValid = File.Exists(ctx.assetPath);
            ctx.AddObjectToAsset("MainAsset", asset);
            ctx.SetMainObject(asset);

            var meta = ScriptableObject.CreateInstance<ShaderSubGraphMetadata>();
            ctx.AddObjectToAsset("Metadata", meta);
        }
    }
}
