#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor.U2D.Common;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.U2D;
#if ENABLE_2D_ANIMATION
using UnityEditor.U2D.Animation;
using UnityEngine.U2D.Animation;
#endif

namespace UnityEditor.U2D.PSD
{
    public partial class PSDImporter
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
            EnsureSpriteImportDataContainers();
        }

        SpriteRect[] ISpriteEditorDataProvider.GetSpriteRects()
        {
            var active = GetActiveSpriteDataList();
            if (active == null || active.Count == 0)
                return Array.Empty<SpriteRect>();

            var result = new SpriteRect[active.Count];
            for (int i = 0; i < active.Count; i++)
            {
                var item = active[i];
                if (item != null && item.alignment != SpriteAlignment.Custom)
                    item.pivot = GetSpritePivotForAlignment(item.alignment, item.pivot);
                result[i] = item;
            }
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
            if (spriteRects == null)
                return;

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

            if (type == typeof(ISpriteEditorDataProvider) ||
                type == typeof(ISpriteBoneDataProvider) ||
                type == typeof(ISpriteMeshDataProvider) ||
                type == typeof(ISpriteOutlineDataProvider) ||
                type == typeof(ISpritePhysicsOutlineDataProvider) ||
                type == typeof(ITextureDataProvider) ||
                type == typeof(ISecondaryTextureDataProvider))
            {
                return true;
            }

#if ENABLE_2D_ANIMATION
            if (type == typeof(ICharacterDataProvider))
                return inCharacterMode;
            if (type == typeof(IMainSkeletonDataProvider))
                return inCharacterMode && ResolveMainSkeletonAsset() != null;
#endif
            return false;
        }

        T ISpriteEditorDataProvider.GetDataProvider<T>()
        {
            Type t = typeof(T);
            if (t == typeof(ISpriteEditorDataProvider))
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
#if ENABLE_2D_ANIMATION
            if (t == typeof(ICharacterDataProvider) && inCharacterMode)
                return new CharacterDataProvider(this) as T;
            if (t == typeof(IMainSkeletonDataProvider) && inCharacterMode && ResolveMainSkeletonAsset() != null)
                return new MainSkeletonDataProvider(this) as T;
#endif
            return null;
        }

        internal bool inCharacterMode =>
            m_TextureImporterSettings != null &&
            m_TextureImporterSettings.textureType == TextureImporterType.Sprite &&
            (SpriteImportMode)m_TextureImporterSettings.spriteMode == SpriteImportMode.Multiple &&
            m_MosaicLayers &&
            m_CharacterMode;

        internal List<SpriteMetaData> GetActiveSpriteDataList()
        {
            EnsureSpriteImportDataContainers();
            if (m_TextureImporterSettings == null)
                return m_SingleSpriteImportData;

            var mode = (SpriteImportMode)m_TextureImporterSettings.spriteMode;
            if (mode == SpriteImportMode.Multiple)
                return m_MosaicLayers ? m_LayeredSpriteImportData : m_MultiSpriteImportData;

            return m_SingleSpriteImportData;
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

        internal PSDImportData GetImportData()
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
                        if (assets[i] is PSDImportData data)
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

#if ENABLE_2D_ANIMATION
        internal SkeletonAsset ResolveMainSkeletonAsset()
        {
            if (string.IsNullOrEmpty(m_SkeletonAssetReferenceID))
                return null;

            string path = AssetDatabase.GUIDToAssetPath(m_SkeletonAssetReferenceID);
            if (string.IsNullOrEmpty(path) || string.Equals(path, assetPath, StringComparison.OrdinalIgnoreCase))
                return null;

            var assets = AssetDatabase.LoadAllAssetsAtPath(path);
            if (assets != null)
            {
                for (int i = 0; i < assets.Length; i++)
                {
                    if (assets[i] is SkeletonAsset skel)
                        return skel;
                }
            }
            return null;
        }

        internal CharacterData BuildSyncedCharacterData()
        {
            bool useShared = ResolveMainSkeletonAsset() != null;
            CharacterData current = useShared ? m_SharedRigCharacterData : m_CharacterData;

            var importData = GetImportData();
            Vector2Int docSize = importData != null && importData.documentSize.x > 0 && importData.documentSize.y > 0
                ? importData.documentSize
                : current.dimension;

            // Preserve existing part bones by spriteId
            var prevBonesBySprite = new Dictionary<string, int[]>(StringComparer.OrdinalIgnoreCase);
            if (current.parts != null)
            {
                for (int i = 0; i < current.parts.Length; i++)
                {
                    if (!string.IsNullOrEmpty(current.parts[i].spriteId) && current.parts[i].bones != null)
                        prevBonesBySprite[current.parts[i].spriteId] = current.parts[i].bones;
                }
            }

            var metaById = new Dictionary<string, SpriteMetaData>(StringComparer.OrdinalIgnoreCase);
            if (m_LayeredSpriteImportData != null)
            {
                for (int i = 0; i < m_LayeredSpriteImportData.Count; i++)
                {
                    var sm = m_LayeredSpriteImportData[i];
                    if (sm != null && !sm.spriteID.Empty())
                        metaById[sm.spriteID.ToString()] = sm;
                }
            }

            var groups = new List<CharacterGroup>();
            var parts = new List<CharacterPart>();
            var psdLayerIdxToGroupIdx = new Dictionary<int, int>();

            if (m_PsdLayers != null && m_PsdLayers.Count > 0)
            {
                for (int i = 0; i < m_PsdLayers.Count; i++)
                {
                    var layer = m_PsdLayers[i];
                    if (layer == null)
                        continue;

                    if (layer.isGroup && !layer.flatten)
                    {
                        int parentGrp = (layer.parentIndex >= 0 && psdLayerIdxToGroupIdx.TryGetValue(layer.parentIndex, out int pg)) ? pg : -1;
                        int gIdx = groups.Count;
                        psdLayerIdxToGroupIdx[i] = gIdx;
                        groups.Add(new CharacterGroup
                        {
                            name = layer.name ?? string.Empty,
                            parentGroup = parentGrp,
                            order = i
                        });
                    }
                    else if (layer.isImported && !layer.spriteID.Empty())
                    {
                        string sid = layer.spriteID.ToString();
                        int parentGrp = (layer.parentIndex >= 0 && psdLayerIdxToGroupIdx.TryGetValue(layer.parentIndex, out int pg)) ? pg : -1;

                        RectInt spritePos = default;
                        if (metaById.TryGetValue(sid, out var sm))
                        {
                            spritePos = new RectInt(
                                Mathf.RoundToInt(sm.spritePosition.x),
                                Mathf.RoundToInt(sm.spritePosition.y),
                                Mathf.RoundToInt(sm.rect.width),
                                Mathf.RoundToInt(sm.rect.height));
                        }
                        else if (current.parts != null)
                        {
                            for (int p = 0; p < current.parts.Length; p++)
                            {
                                if (string.Equals(current.parts[p].spriteId, sid, StringComparison.OrdinalIgnoreCase))
                                {
                                    spritePos = current.parts[p].spritePosition;
                                    break;
                                }
                            }
                        }

                        prevBonesBySprite.TryGetValue(sid, out int[] partBones);
                        parts.Add(new CharacterPart
                        {
                            spritePosition = spritePos,
                            spriteId = sid,
                            bones = partBones ?? Array.Empty<int>(),
                            parentGroup = parentGrp,
                            order = i
                        });
                    }
                }
            }
            else if (m_LayeredSpriteImportData != null && m_LayeredSpriteImportData.Count > 0)
            {
                for (int i = 0; i < m_LayeredSpriteImportData.Count; i++)
                {
                    var sm = m_LayeredSpriteImportData[i];
                    if (sm == null || sm.spriteID.Empty())
                        continue;
                    string sid = sm.spriteID.ToString();
                    prevBonesBySprite.TryGetValue(sid, out int[] partBones);
                    parts.Add(new CharacterPart
                    {
                        spritePosition = new RectInt(
                            Mathf.RoundToInt(sm.spritePosition.x),
                            Mathf.RoundToInt(sm.spritePosition.y),
                            Mathf.RoundToInt(sm.rect.width),
                            Mathf.RoundToInt(sm.rect.height)),
                        spriteId = sid,
                        bones = partBones ?? Array.Empty<int>(),
                        parentGroup = -1,
                        order = i
                    });
                }
            }

            current.dimension = docSize;
            current.pivot = m_DocumentPivot;
            current.characterGroups = groups.ToArray();
            current.parts = parts.ToArray();
            if (current.bones == null)
                current.bones = Array.Empty<SpriteBone>();
            return current;
        }

        internal void SetSyncedCharacterData(CharacterData data)
        {
            bool useShared = ResolveMainSkeletonAsset() != null;
            if (useShared)
                m_SharedRigCharacterData = data;
            else
                m_CharacterData = data;
            EditorUtility.SetDirty(this);
        }
#endif
    }

    internal abstract class PSDDataProviderBase
    {
        protected readonly PSDImporter m_Importer;

        protected PSDDataProviderBase(PSDImporter importer)
        {
            m_Importer = importer;
        }
    }

    internal sealed class SpriteBoneDataProvider : PSDDataProviderBase, ISpriteBoneDataProvider
    {
        public SpriteBoneDataProvider(PSDImporter importer) : base(importer) { }

        public List<SpriteBone> GetBones(GUID guid)
        {
            var meta = m_Importer.FindSpriteMetaData(guid);
            return meta?.spriteBone ?? new List<SpriteBone>();
        }

        public void SetBones(GUID guid, List<SpriteBone> bones)
        {
            var meta = m_Importer.FindSpriteMetaData(guid);
            if (meta != null)
            {
                meta.spriteBone = bones != null ? new List<SpriteBone>(bones) : new List<SpriteBone>();
                EditorUtility.SetDirty(m_Importer);
            }
        }
    }

    internal sealed class SpriteMeshDataProvider : PSDDataProviderBase, ISpriteMeshDataProvider
    {
        public SpriteMeshDataProvider(PSDImporter importer) : base(importer) { }

        public Vertex2DMetaData[] GetVertices(GUID guid)
        {
            var meta = m_Importer.FindSpriteMetaData(guid);
            return meta?.vertices != null ? meta.vertices.ToArray() : Array.Empty<Vertex2DMetaData>();
        }

        public void SetVertices(GUID guid, Vertex2DMetaData[] vertices)
        {
            var meta = m_Importer.FindSpriteMetaData(guid);
            if (meta != null)
            {
                meta.vertices = vertices != null ? new List<Vertex2DMetaData>(vertices) : new List<Vertex2DMetaData>();
                EditorUtility.SetDirty(m_Importer);
            }
        }

        public int[] GetIndices(GUID guid)
        {
            var meta = m_Importer.FindSpriteMetaData(guid);
            return meta?.indices ?? Array.Empty<int>();
        }

        public void SetIndices(GUID guid, int[] indices)
        {
            var meta = m_Importer.FindSpriteMetaData(guid);
            if (meta != null)
            {
                meta.indices = indices ?? Array.Empty<int>();
                EditorUtility.SetDirty(m_Importer);
            }
        }

        public Vector2Int[] GetEdges(GUID guid)
        {
            var meta = m_Importer.FindSpriteMetaData(guid);
            return meta?.edges ?? Array.Empty<Vector2Int>();
        }

        public void SetEdges(GUID guid, Vector2Int[] edges)
        {
            var meta = m_Importer.FindSpriteMetaData(guid);
            if (meta != null)
            {
                meta.edges = edges ?? Array.Empty<Vector2Int>();
                EditorUtility.SetDirty(m_Importer);
            }
        }
    }

    internal sealed class SpriteOutlineDataProvider : PSDDataProviderBase, ISpriteOutlineDataProvider
    {
        public SpriteOutlineDataProvider(PSDImporter importer) : base(importer) { }

        public List<Vector2[]> GetOutlines(GUID guid)
        {
            var meta = m_Importer.FindSpriteMetaData(guid);
            if (meta?.spriteOutline == null)
                return new List<Vector2[]>();

            var result = new List<Vector2[]>(meta.spriteOutline.Count);
            for (int i = 0; i < meta.spriteOutline.Count; i++)
            {
                if (meta.spriteOutline[i]?.outline != null)
                    result.Add(meta.spriteOutline[i].outline);
            }
            return result;
        }

        public void SetOutlines(GUID guid, List<Vector2[]> data)
        {
            var meta = m_Importer.FindSpriteMetaData(guid);
            if (meta != null)
            {
                if (data == null)
                {
                    meta.spriteOutline = new List<SpriteOutline>();
                }
                else
                {
                    meta.spriteOutline = new List<SpriteOutline>(data.Count);
                    for (int i = 0; i < data.Count; i++)
                        meta.spriteOutline.Add(new SpriteOutline { outline = data[i] });
                }
                EditorUtility.SetDirty(m_Importer);
            }
        }

        public float GetTessellationDetail(GUID guid)
        {
            var meta = m_Importer.FindSpriteMetaData(guid);
            return meta != null ? meta.tessellationDetail : 0f;
        }

        public void SetTessellationDetail(GUID guid, float value)
        {
            var meta = m_Importer.FindSpriteMetaData(guid);
            if (meta != null)
            {
                meta.tessellationDetail = value;
                EditorUtility.SetDirty(m_Importer);
            }
        }
    }

    internal sealed class SpritePhysicsOutlineDataProvider : PSDDataProviderBase, ISpritePhysicsOutlineDataProvider
    {
        public SpritePhysicsOutlineDataProvider(PSDImporter importer) : base(importer) { }

        public List<Vector2[]> GetOutlines(GUID guid)
        {
            var meta = m_Importer.FindSpriteMetaData(guid);
            if (meta?.spritePhysicsOutline == null)
                return new List<Vector2[]>();

            var result = new List<Vector2[]>(meta.spritePhysicsOutline.Count);
            for (int i = 0; i < meta.spritePhysicsOutline.Count; i++)
            {
                if (meta.spritePhysicsOutline[i]?.outline != null)
                    result.Add(meta.spritePhysicsOutline[i].outline);
            }
            return result;
        }

        public void SetOutlines(GUID guid, List<Vector2[]> data)
        {
            var meta = m_Importer.FindSpriteMetaData(guid);
            if (meta != null)
            {
                if (data == null)
                {
                    meta.spritePhysicsOutline = new List<SpriteOutline>();
                }
                else
                {
                    meta.spritePhysicsOutline = new List<SpriteOutline>(data.Count);
                    for (int i = 0; i < data.Count; i++)
                        meta.spritePhysicsOutline.Add(new SpriteOutline { outline = data[i] });
                }
                EditorUtility.SetDirty(m_Importer);
            }
        }

        public float GetTessellationDetail(GUID guid)
        {
            var meta = m_Importer.FindSpriteMetaData(guid);
            return meta != null ? meta.tessellationDetail : 0f;
        }

        public void SetTessellationDetail(GUID guid, float value)
        {
            var meta = m_Importer.FindSpriteMetaData(guid);
            if (meta != null)
            {
                meta.tessellationDetail = value;
                EditorUtility.SetDirty(m_Importer);
            }
        }
    }

    internal sealed class TextureDataProvider : PSDDataProviderBase, ITextureDataProvider
    {
        public TextureDataProvider(PSDImporter importer) : base(importer) { }

        public Texture2D texture => m_Importer.GetImportedTexture2D();

        public Texture2D previewTexture => texture;

        public void GetTextureActualWidthAndHeight(out int width, out int height)
        {
            var data = m_Importer.GetImportData();
            if (data != null && data.textureActualWidth > 0 && data.textureActualHeight > 0)
            {
                width = data.textureActualWidth;
                height = data.textureActualHeight;
                return;
            }

            var tex = texture;
            if (tex != null)
            {
                width = tex.width;
                height = tex.height;
                return;
            }

            width = 0;
            height = 0;
        }

        public Texture2D GetReadableTexture2D()
        {
            var tex = texture;
            if (tex == null)
                return null;
            if (tex.isReadable)
                return tex;
            return InternalEditorBridge.CreateTemporaryDuplicate(tex, tex.width, tex.height);
        }
    }

    internal sealed class SecondaryTextureDataProvider : PSDDataProviderBase, ISecondaryTextureDataProvider
    {
        public SecondaryTextureDataProvider(PSDImporter importer) : base(importer) { }

        public SecondarySpriteTexture[] textures
        {
            get => m_Importer.secondarySpriteTextures;
            set => m_Importer.secondarySpriteTextures = value;
        }
    }

#if ENABLE_2D_ANIMATION
    internal sealed class CharacterDataProvider : PSDDataProviderBase, ICharacterDataProvider
    {
        public CharacterDataProvider(PSDImporter importer) : base(importer) { }

        public CharacterData GetCharacterData()
        {
            return m_Importer.BuildSyncedCharacterData();
        }

        public void SetCharacterData(CharacterData characterData)
        {
            m_Importer.SetSyncedCharacterData(characterData);
        }
    }

    internal sealed class MainSkeletonDataProvider : PSDDataProviderBase, IMainSkeletonDataProvider
    {
        public MainSkeletonDataProvider(PSDImporter importer) : base(importer) { }

        public MainSkeletonData GetMainSkeletonData()
        {
            var skel = m_Importer.ResolveMainSkeletonAsset();
            return new MainSkeletonData
            {
                bones = skel != null ? (skel.GetSpriteBones() ?? Array.Empty<SpriteBone>()) : Array.Empty<SpriteBone>()
            };
        }
    }
#endif
}
#endif
