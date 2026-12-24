using System;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.U2D.Animation;

namespace UnityEditor.U2D.Animation
{
    [ScriptedImporter(22100000, "spriteLib", AllowCaching = true)]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.2d.animation@10.2/manual/SL-Asset.html")]
    public class SpriteLibrarySourceAssetImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext ctx)
        {
            var result = ScriptableObject.CreateInstance<SpriteLibraryAsset>();
            result.name = System.IO.Path.GetFileNameWithoutExtension(ctx.assetPath);

            UnityEngine.Object[] loaded = UnityEditorInternal.InternalEditorUtility.LoadSerializedFileAndForget(ctx.assetPath);
            try
            {
                SpriteLibrarySourceAsset source = null;
                if (loaded != null)
                {
                    for (int i = 0; i < loaded.Length; i++)
                    {
                        if (loaded[i] is SpriteLibrarySourceAsset s)
                        {
                            source = s;
                            break;
                        }
                    }
                }

                if (source != null)
                {
                    // 1. Inherit primary library entries if primaryLibraryGUID is specified (guarding self-dependency)
                    if (!string.IsNullOrEmpty(source.primaryLibraryGUID))
                    {
                        string mainPath = AssetDatabase.GUIDToAssetPath(source.primaryLibraryGUID);
                        if (!string.IsNullOrEmpty(mainPath) &&
                            !string.Equals(mainPath, ctx.assetPath, StringComparison.OrdinalIgnoreCase))
                        {
                            ctx.DependsOnSourceAsset(mainPath);
                            var mainLib = AssetDatabase.LoadAssetAtPath<SpriteLibraryAsset>(mainPath);
                            if (mainLib != null)
                            {
                                foreach (string cat in mainLib.GetCategoryNames())
                                {
                                    foreach (string lbl in mainLib.GetCategoryLabelNames(cat))
                                        result.AddCategoryLabel(mainLib.GetSprite(cat, lbl), cat, lbl);
                                }
                            }
                        }
                    }

                    // 2. Apply overrides from source library without clobbering inherited main entries with null
                    if (source.library != null)
                    {
                        for (int c = 0; c < source.library.Count; c++)
                        {
                            var cat = source.library[c];
                            if (cat == null || string.IsNullOrEmpty(cat.name))
                                continue;

                            if (cat.overrideEntries != null && cat.overrideEntries.Count > 0)
                            {
                                for (int l = 0; l < cat.overrideEntries.Count; l++)
                                {
                                    var entry = cat.overrideEntries[l];
                                    if (entry == null || string.IsNullOrEmpty(entry.name))
                                        continue;

                                    if (entry.fromMain && entry.spriteOverride == null && entry.sprite == null)
                                        continue;

                                    Sprite sp = entry.spriteOverride != null ? entry.spriteOverride : entry.sprite;
                                    result.AddCategoryLabel(sp, cat.name, entry.name);
                                }
                            }
                            else if (cat.categoryList != null)
                            {
                                for (int l = 0; l < cat.categoryList.Count; l++)
                                {
                                    var entry = cat.categoryList[l];
                                    if (entry != null && !string.IsNullOrEmpty(entry.name))
                                        result.AddCategoryLabel(entry.sprite, cat.name, entry.name);
                                }
                            }
                        }
                    }

                    result.version = source.version;
                }
            }
            finally
            {
                if (loaded != null)
                {
                    for (int i = 0; i < loaded.Length; i++)
                    {
                        if (loaded[i] != null)
                            UnityEngine.Object.DestroyImmediate(loaded[i]);
                    }
                }
            }

            ctx.AddObjectToAsset("SpriteLib", result);
            ctx.SetMainObject(result);
        }
    }
}
