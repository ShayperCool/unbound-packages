using System.IO;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace UnityEditor.TerrainTools
{
    [ScriptedImporter(1, "noisehlsltemplate")]
    internal class NoiseTemplateImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext ctx)
        {
            string text = File.Exists(ctx.assetPath) ? File.ReadAllText(ctx.assetPath) : string.Empty;
            var asset = new TextAsset(text);
            ctx.AddObjectToAsset("main", asset);
            ctx.SetMainObject(asset);
        }
    }
}
