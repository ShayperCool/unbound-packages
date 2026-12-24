#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace UnityEditor.U2D.Aseprite
{
    public partial class AsepriteImporter
    {
        SpriteImportMode ISpriteEditorDataProvider.spriteImportMode
        {
            get
            {
                if (m_TextureImporterSettings == null || m_TextureImporterSettings.textureType != TextureImporterType.Sprite)
                    return SpriteImportMode.None;
                return (SpriteImportMode)m_TextureImporterSettings.spriteMode;
            }
        }

        float ISpriteEditorDataProvider.pixelsPerUnit =>
            m_TextureImporterSettings != null ? m_TextureImporterSettings.spritePixelsPerUnit : 100f;

        UnityEngine.Object ISpriteEditorDataProvider.targetObject => this;

        void ISpriteEditorDataProvider.InitSpriteEditorDataProvider()
        {
            EnsureDefaultsInitialized();
        }

        SpriteRect[] ISpriteEditorDataProvider.GetSpriteRects()
        {
            var active = GetActiveSpriteDataList();
            if (active == null || active.Count == 0)
                return Array.Empty<SpriteRect>();

            var result = new SpriteRect[active.Count];
            for (int i = 0; i < active.Count; i++)
                result[i] = active[i];
            return result;
        }

        void ISpriteEditorDataProvider.SetSpriteRects(SpriteRect[] spriteRects)
        {
            var active = GetActiveSpriteDataList();
            if (active == null)
                return;

            var existingById = new Dictionary<GUID, SpriteMetaData>(active.Count);
            for (int i = 0; i < active.Count; i++)
            {
                var item = active[i];
                if (item != null && !item.spriteID.Empty())
                    existingById[item.spriteID] = item;
            }

            active.Clear();
            if (spriteRects != null)
            {
                for (int i = 0; i < spriteRects.Length; i++)
                {
                    var sr = spriteRects[i];
                    if (sr == null)
                        continue;

                    if (!sr.spriteID.Empty() && existingById.TryGetValue(sr.spriteID, out var prev))
                    {
                        prev.name = sr.name;
                        prev.pivot = sr.pivot;
                        prev.alignment = sr.alignment;
                        prev.border = sr.border;
                        prev.rect = sr.rect;
                        prev.customData = sr.customData;
                        active.Add(prev);
                    }
                    else
                    {
                        var meta = sr as SpriteMetaData ?? new SpriteMetaData(sr);
                        if (meta.spriteID.Empty())
                            meta.spriteID = GUID.Generate();
                        active.Add(meta);
                    }
                }
            }

            if ((SpriteImportMode)m_TextureImporterSettings.spriteMode == SpriteImportMode.Single && active.Count > 0)
            {
                var single = active[0];
                m_TextureImporterSettings.spriteAlignment = (int)single.alignment;
                m_TextureImporterSettings.spriteBorder = single.border;
                m_TextureImporterSettings.spritePivot = single.pivot;
            }

            EditorUtility.SetDirty(this);
        }

        void ISpriteEditorDataProvider.Apply()
        {
            EditorUtility.SetDirty(this);
            if (!string.IsNullOrEmpty(assetPath))
            {
                AssetDatabase.ForceReserializeAssets(
                    new[] { assetPath },
                    ForceReserializeAssetsOptions.ReserializeMetadata);
            }
        }

        bool ISpriteEditorDataProvider.HasDataProvider(Type type)
        {
            if (type == null)
                return false;

            if (type.IsAssignableFrom(typeof(AsepriteImporter)))
                return true;

            return type == typeof(ISpriteBoneDataProvider) ||
                   type == typeof(ISpriteMeshDataProvider) ||
                   type == typeof(ISpriteOutlineDataProvider) ||
                   type == typeof(ISpritePhysicsOutlineDataProvider) ||
                   type == typeof(ITextureDataProvider) ||
                   type == typeof(ISecondaryTextureDataProvider);
        }

        T ISpriteEditorDataProvider.GetDataProvider<T>()
        {
            Type t = typeof(T);
            if (t.IsAssignableFrom(typeof(AsepriteImporter)))
                return this as T;
            if (t == typeof(ISpriteBoneDataProvider))
                return new SpriteBoneDataProvider(this) as T;
            if (t == typeof(ISpriteMeshDataProvider))
                return new SpriteMeshDataProvider(this) as T;
            if (t == typeof(ISpriteOutlineDataProvider))
                return new SpriteOutlineDataProvider(this) as T;
            if (t == typeof(ISpritePhysicsOutlineDataProvider))
                return new SpritePhysicsOutlineDataProvider(this) as T;
            if (t == typeof(ITextureDataProvider))
                return new TextureDataProvider(this) as T;
            if (t == typeof(ISecondaryTextureDataProvider))
                return new SecondaryTextureDataProvider(this) as T;
            return null;
        }

        internal List<SpriteMetaData> GetActiveSpriteDataList()
        {
            EnsureDefaultsInitialized();
            var mode = (SpriteImportMode)m_TextureImporterSettings.spriteMode;
            if (mode == SpriteImportMode.Single)
                return m_SingleSpriteImportData;

            return m_AsepriteImporterSettings.fileImportMode == FileImportModes.SpriteSheet
                ? m_SpriteSheetImportData
                : m_AnimatedSpriteImportData;
        }

        internal SpriteMetaData FindSpriteMetaData(GUID spriteId)
        {
            if (spriteId.Empty())
                return null;
            var list = GetActiveSpriteDataList();
            if (list == null)
                return null;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null && list[i].spriteID == spriteId)
                    return list[i];
            }
            return null;
        }

        internal AsepriteImportData GetImportData()
        {
            if (m_ImportData != null)
                return m_ImportData;

            if (!string.IsNullOrEmpty(assetPath))
            {
                var assets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
                if (assets != null)
                {
                    for (int i = 0; i < assets.Length; i++)
                    {
                        if (assets[i] is AsepriteImportData data)
                        {
                            m_ImportData = data;
                            return data;
                        }
                    }
                }
            }
            return null;
        }

        internal Texture2D GetImportedTexture2D()
        {
            if (m_CurrentImportedTexture != null)
                return m_CurrentImportedTexture;

            if (!string.IsNullOrEmpty(assetPath))
            {
                var assets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
                if (assets != null)
                {
                    for (int i = 0; i < assets.Length; i++)
                    {
                        if (assets[i] is Texture2D tex)
                            return tex;
                    }
                }
            }
            return null;
        }
    }
}
#endif
