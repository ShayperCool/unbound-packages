using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.U2D.Animation;

namespace UnityEditor.U2D.Animation
{
    public static class SpriteLibrarySourceAssetFactory
    {
        public const string extension = ".spriteLib";

        public static string Create(
            string path,
            IEnumerable<ISpriteLibraryCategory> categories,
            string mainLibraryPath = null)
        {
            if (string.IsNullOrEmpty(path))
                throw new ArgumentException("Asset path cannot be null or empty.", nameof(path));

            string targetPath = path.EndsWith(extension, StringComparison.OrdinalIgnoreCase)
                ? path
                : path + extension;

            var sourceAsset = ScriptableObject.CreateInstance<SpriteLibrarySourceAsset>();
            var overrides = new List<SpriteLibCategoryOverride>();

            if (categories != null)
            {
                foreach (var cat in categories)
                {
                    if (cat == null)
                        continue;

                    var catOverride = new SpriteLibCategoryOverride
                    {
                        name = cat.name,
                        fromMain = false,
                        overrideEntries = new List<SpriteCategoryEntryOverride>(),
                        categoryList = new List<SpriteCategoryEntry>()
                    };

                    if (cat.labels != null)
                    {
                        foreach (var lbl in cat.labels)
                        {
                            if (lbl == null)
                                continue;

                            catOverride.overrideEntries.Add(new SpriteCategoryEntryOverride
                            {
                                name = lbl.name,
                                sprite = lbl.sprite,
                                spriteOverride = lbl.sprite,
                                fromMain = false
                            });
                            catOverride.categoryList.Add(new SpriteCategoryEntry
                            {
                                name = lbl.name,
                                sprite = lbl.sprite
                            });
                        }
                    }

                    catOverride.entryOverrideCount = catOverride.overrideEntries.Count;
                    overrides.Add(catOverride);
                }
            }

            sourceAsset.SetLibrary(overrides);
            if (!string.IsNullOrEmpty(mainLibraryPath))
                sourceAsset.SetPrimaryLibraryGUID(AssetDatabase.AssetPathToGUID(mainLibraryPath));

            string dir = Path.GetDirectoryName(targetPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            UnityEditorInternal.InternalEditorUtility.SaveToSerializedFileAndForget(
                new UnityEngine.Object[] { sourceAsset },
                targetPath,
                true);

            UnityEngine.Object.DestroyImmediate(sourceAsset);
            AssetDatabase.ImportAsset(targetPath);
            return targetPath;
        }

        public static string Create(
            string path,
            SpriteLibraryAsset spriteLibraryAsset,
            string mainLibraryPath = null)
        {
            if (spriteLibraryAsset == null)
                throw new ArgumentNullException(nameof(spriteLibraryAsset));

            var categories = new List<ISpriteLibraryCategory>();
            foreach (string catName in spriteLibraryAsset.GetCategoryNames())
            {
                var labels = new List<SpriteLibraryLabel>();
                foreach (string lblName in spriteLibraryAsset.GetCategoryLabelNames(catName))
                {
                    Sprite sp = spriteLibraryAsset.GetSprite(catName, lblName);
                    labels.Add(new SpriteLibraryLabel(lblName, sp));
                }
                categories.Add(new SpriteLibraryCategory(catName, labels));
            }

            return Create(path, categories, mainLibraryPath);
        }

        public static string SaveAsSourceAsset(
            this SpriteLibraryAsset spriteLibraryAsset,
            string path,
            string mainLibraryPath = null)
        {
            return Create(path, spriteLibraryAsset, mainLibraryPath);
        }
    }
}
