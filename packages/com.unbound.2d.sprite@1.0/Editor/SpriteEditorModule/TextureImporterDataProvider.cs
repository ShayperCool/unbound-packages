#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace UnityEditor.U2D.Sprites
{
    internal class TextureImporterDataProviderFactory :
        ISpriteDataProviderFactory<Texture2D>,
        ISpriteDataProviderFactory<Sprite>,
        ISpriteDataProviderFactory<TextureImporter>,
        ISpriteDataProviderFactory<GameObject>
    {
        public ISpriteEditorDataProvider CreateDataProvider(Texture2D obj)
        {
            if (obj == null)
                return null;
            string assetPath = AssetDatabase.GetAssetPath(obj);
            if (string.IsNullOrEmpty(assetPath))
                return null;
            var ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            return ti != null ? new TextureImporterDataProvider(ti) : null;
        }

        public ISpriteEditorDataProvider CreateDataProvider(Sprite obj)
        {
            if (obj == null)
                return null;
            string assetPath = AssetDatabase.GetAssetPath(obj);
            if (string.IsNullOrEmpty(assetPath))
                return null;
            var ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            return ti != null ? new TextureImporterDataProvider(ti) : null;
        }

        public ISpriteEditorDataProvider CreateDataProvider(TextureImporter obj)
        {
            return obj != null ? new TextureImporterDataProvider(obj) : null;
        }

        public ISpriteEditorDataProvider CreateDataProvider(GameObject obj)
        {
            if (obj == null)
                return null;
            var sr = obj.GetComponent<SpriteRenderer>();
            if (sr == null || sr.sprite == null)
                return null;
            return CreateDataProvider(sr.sprite);
        }
    }

    internal class TextureImporterDataProvider : ISpriteEditorDataProvider, ISpriteNameFileIdDataProvider
    {
        private readonly TextureImporter m_TextureImporter;
        private readonly TextureImporterType m_TextureType;
        private readonly SpriteImportMode m_SpriteImportMode;

        private SerializedObject m_CachedSerializedObject;
        private SpriteDataExt m_SingleSpriteData;
        private List<SpriteDataExt> m_SpritesMultiple;
        private Dictionary<GUID, int> m_MultipleIndexByGuid;
        private List<SpriteNameFileIdPair> m_NameFileIdPairs;
        private SecondarySpriteTexture[] m_SecondaryTextures;
        private Dictionary<string, string> m_CustomData;

        private bool m_SingleRectDirty;
        private bool m_MultipleRectsDirty;
        private bool m_NameFileIdLoaded;
        private bool m_NameFileIdPairsExplicitlySet;
        private bool m_SecondaryTexturesLoaded;
        private bool m_SecondaryTexturesDirty;
        private bool m_CustomDataLoaded;
        private bool m_CustomDataDirty;

        // Cached sub-provider adapters (allocated lazily at most once per provider instance)
        private SpriteBoneDataTransfer m_BoneDataProvider;
        private SpriteMeshDataTransfer m_MeshDataProvider;
        private SpriteOutlineDataTransfer m_OutlineDataProvider;
        private SpritePhysicsOutlineDataTransfer m_PhysicsOutlineDataProvider;
        private SpriteTextureDataTransfer m_TextureDataProvider;
        private SpriteSecondaryTextureDataTransfer m_SecondaryTextureDataProvider;
        private SpriteCustomDataTransfer m_CustomDataProvider;

        public TextureImporterDataProvider(TextureImporter importer)
        {
            m_TextureImporter = importer;
            if (importer != null)
            {
                m_TextureType = importer.textureType;
                m_SpriteImportMode = m_TextureType == TextureImporterType.Sprite
                    ? importer.spriteImportMode
                    : SpriteImportMode.None;
            }
            else
            {
                m_TextureType = TextureImporterType.Default;
                m_SpriteImportMode = SpriteImportMode.None;
            }
        }

        internal TextureImporter textureImporter => m_TextureImporter;
        internal SerializedObject cachedSerializedObject => m_CachedSerializedObject;

        public SpriteImportMode spriteImportMode => m_SpriteImportMode;

        public float pixelsPerUnit => m_TextureImporter != null ? m_TextureImporter.spritePixelsPerUnit : 100f;

        public UnityEngine.Object targetObject => m_TextureImporter;

        public override bool Equals(object other)
        {
            if (ReferenceEquals(other, null))
                return m_TextureImporter == null;
            if (ReferenceEquals(this, other))
                return true;
            if (other is TextureImporterDataProvider otherProvider)
                return m_TextureImporter == otherProvider.m_TextureImporter;
            return false;
        }

        public override int GetHashCode()
        {
            return m_TextureImporter != null ? m_TextureImporter.GetHashCode() : 0;
        }

        public static bool operator ==(TextureImporterDataProvider a, TextureImporterDataProvider b)
        {
            if (ReferenceEquals(a, b))
                return true;
            if (ReferenceEquals(a, null))
                return b.m_TextureImporter == null;
            if (ReferenceEquals(b, null))
                return a.m_TextureImporter == null;
            return a.m_TextureImporter == b.m_TextureImporter;
        }

        public static bool operator !=(TextureImporterDataProvider a, TextureImporterDataProvider b)
        {
            return !(a == b);
        }

        public bool HasDataProvider(Type type)
        {
            return type == typeof(ISpriteEditorDataProvider)
                || type == typeof(ISpriteNameFileIdDataProvider)
                || type == typeof(ISpriteBoneDataProvider)
                || type == typeof(ISpriteMeshDataProvider)
                || type == typeof(ISpriteOutlineDataProvider)
                || type == typeof(ISpritePhysicsOutlineDataProvider)
                || type == typeof(ITextureDataProvider)
                || type == typeof(ISecondaryTextureDataProvider)
                || type == typeof(ISpriteCustomDataProvider);
        }

        public T GetDataProvider<T>() where T : class
        {
            Type t = typeof(T);
            if (t == typeof(ISpriteEditorDataProvider) || t == typeof(ISpriteNameFileIdDataProvider))
                return this as T;
            if (t == typeof(ISpriteBoneDataProvider))
                return (m_BoneDataProvider ?? (m_BoneDataProvider = new SpriteBoneDataTransfer(this))) as T;
            if (t == typeof(ISpriteMeshDataProvider))
                return (m_MeshDataProvider ?? (m_MeshDataProvider = new SpriteMeshDataTransfer(this))) as T;
            if (t == typeof(ISpriteOutlineDataProvider))
                return (m_OutlineDataProvider ?? (m_OutlineDataProvider = new SpriteOutlineDataTransfer(this))) as T;
            if (t == typeof(ISpritePhysicsOutlineDataProvider))
                return (m_PhysicsOutlineDataProvider ?? (m_PhysicsOutlineDataProvider = new SpritePhysicsOutlineDataTransfer(this))) as T;
            if (t == typeof(ITextureDataProvider))
                return (m_TextureDataProvider ?? (m_TextureDataProvider = new SpriteTextureDataTransfer(this))) as T;
            if (t == typeof(ISecondaryTextureDataProvider))
                return (m_SecondaryTextureDataProvider ?? (m_SecondaryTextureDataProvider = new SpriteSecondaryTextureDataTransfer(this))) as T;
            if (t == typeof(ISpriteCustomDataProvider))
                return (m_CustomDataProvider ?? (m_CustomDataProvider = new SpriteCustomDataTransfer(this))) as T;
            return null;
        }

        public void InitSpriteEditorDataProvider()
        {
            if (m_TextureImporter == null)
                return;

            m_CachedSerializedObject = new SerializedObject(m_TextureImporter);
            m_TextureDataProvider?.Reset();
            m_SingleRectDirty = false;
            m_MultipleRectsDirty = false;
            m_NameFileIdLoaded = false;
            m_NameFileIdPairsExplicitlySet = false;
            m_SecondaryTexturesLoaded = false;
            m_SecondaryTexturesDirty = false;
            m_CustomDataLoaded = false;
            m_CustomDataDirty = false;
            m_NameFileIdPairs = null;
            m_SecondaryTextures = null;
            m_CustomData = null;

            SerializedObject so = m_CachedSerializedObject;
            SerializedProperty spriteSheetProp = so.FindProperty("m_SpriteSheet");

            // Load sprite rects for active import mode (sub-tables load lazily on demand)
            if (m_SpriteImportMode == SpriteImportMode.Multiple)
            {
                m_SingleSpriteData = null;
                LoadMultipleSpritesData(spriteSheetProp);
            }
            else
            {
                m_SpritesMultiple = null;
                m_MultipleIndexByGuid = null;
                m_SingleSpriteData = LoadSingleSpriteData(so, spriteSheetProp);
            }
        }

        private SpriteDataExt LoadSingleSpriteData(SerializedObject so, SerializedProperty spriteSheetProp)
        {
            var data = new SpriteDataExt();
            data.originalSerializedIndex = 0;

            SerializedProperty alignProp = so.FindProperty("m_Alignment");
            SerializedProperty borderProp = so.FindProperty("m_SpriteBorder");
            SerializedProperty pivotProp = so.FindProperty("m_SpritePivot");
            SerializedProperty tessProp = so.FindProperty("m_SpriteTessellationDetail");

            SpriteAlignment alignment = alignProp != null ? (SpriteAlignment)alignProp.intValue : SpriteAlignment.Center;
            Vector2 storedPivot = pivotProp != null ? pivotProp.vector2Value : new Vector2(0.5f, 0.5f);

            data.alignment = alignment;
            data.border = borderProp != null ? borderProp.vector4Value : Vector4.zero;
            data.pivot = SpriteDataExt.GetPivotValue(alignment, storedPivot);
            data.tessellationDetail = tessProp != null ? tessProp.floatValue : -1f;

            int width = 0;
            int height = 0;
            m_TextureImporter.GetWidthAndHeight(ref width, ref height);
            data.rect = new Rect(0f, 0f, width, height);
            data.name = !string.IsNullOrEmpty(m_TextureImporter.assetPath)
                ? Path.GetFileNameWithoutExtension(m_TextureImporter.assetPath)
                : string.Empty;

            if (spriteSheetProp != null)
            {
                SerializedProperty idProp = spriteSheetProp.FindPropertyRelative("m_SpriteID");
                data.SetSpriteIDFromString(idProp?.stringValue);

                SerializedProperty internalIdProp = spriteSheetProp.FindPropertyRelative("m_InternalID");
                if (internalIdProp != null)
                    data.internalID = internalIdProp.longValue;

                SerializedProperty customDataProp = spriteSheetProp.FindPropertyRelative("m_CustomData");
                if (customDataProp != null)
                    data.customData = customDataProp.stringValue;
            }
            else
            {
                _ = data.spriteID;
            }

            return data;
        }

        private void LoadMultipleSpritesData(SerializedProperty spriteSheetProp)
        {
            SerializedProperty spritesProp = spriteSheetProp?.FindPropertyRelative("m_Sprites");
            int count = spritesProp != null ? spritesProp.arraySize : 0;

            m_SpritesMultiple = new List<SpriteDataExt>(count);
            m_MultipleIndexByGuid = new Dictionary<GUID, int>(count);

            for (int i = 0; i < count; i++)
            {
                SerializedProperty sp = spritesProp.GetArrayElementAtIndex(i);
                var entry = new SpriteDataExt();
                entry.originalSerializedIndex = i;

                SerializedProperty nameProp = sp.FindPropertyRelative("m_Name");
                SerializedProperty rectProp = sp.FindPropertyRelative("m_Rect");
                SerializedProperty alignProp = sp.FindPropertyRelative("m_Alignment");
                SerializedProperty pivotProp = sp.FindPropertyRelative("m_Pivot");
                SerializedProperty borderProp = sp.FindPropertyRelative("m_Border");
                SerializedProperty customDataProp = sp.FindPropertyRelative("m_CustomData");
                SerializedProperty tessProp = sp.FindPropertyRelative("m_TessellationDetail");
                SerializedProperty idProp = sp.FindPropertyRelative("m_SpriteID");
                SerializedProperty internalIdProp = sp.FindPropertyRelative("m_InternalID");

                entry.name = nameProp != null ? nameProp.stringValue : string.Empty;
                entry.originalName = entry.name;
                entry.rect = rectProp != null ? rectProp.rectValue : default(Rect);
                SpriteAlignment align = alignProp != null ? (SpriteAlignment)alignProp.intValue : SpriteAlignment.Center;
                entry.alignment = align;
                Vector2 rawPivot = pivotProp != null ? pivotProp.vector2Value : new Vector2(0.5f, 0.5f);
                entry.pivot = SpriteDataExt.GetPivotValue(align, rawPivot);
                entry.border = borderProp != null ? borderProp.vector4Value : Vector4.zero;
                entry.customData = customDataProp != null ? customDataProp.stringValue : string.Empty;
                entry.tessellationDetail = tessProp != null ? tessProp.floatValue : -1f;
                entry.internalID = internalIdProp != null ? internalIdProp.longValue : 0L;

                entry.SetSpriteIDFromString(idProp?.stringValue);

                m_MultipleIndexByGuid[entry.spriteID] = i;
                m_SpritesMultiple.Add(entry);
            }
        }

        private void EnsureNameFileIdTableLoaded()
        {
            if (m_NameFileIdLoaded)
                return;
            m_NameFileIdLoaded = true;
            SerializedProperty spriteSheetProp = m_CachedSerializedObject?.FindProperty("m_SpriteSheet");
            LoadNameFileIdTable(spriteSheetProp);
        }

        private void EnsureSecondaryTexturesLoaded()
        {
            if (m_SecondaryTexturesLoaded)
                return;
            m_SecondaryTexturesLoaded = true;
            SerializedProperty spriteSheetProp = m_CachedSerializedObject?.FindProperty("m_SpriteSheet");
            LoadSecondaryTextures(spriteSheetProp);
        }

        private void EnsureCustomDataLoaded()
        {
            if (m_CustomDataLoaded)
                return;
            m_CustomDataLoaded = true;
            SerializedProperty spriteSheetProp = m_CachedSerializedObject?.FindProperty("m_SpriteSheet");
            LoadCustomMetadata(spriteSheetProp);
        }

        private void LoadNameFileIdTable(SerializedProperty spriteSheetProp)
        {
            SerializedProperty tableProp = spriteSheetProp?.FindPropertyRelative("m_NameFileIdTable");
            int count = tableProp != null ? tableProp.arraySize : 0;
            m_NameFileIdPairs = new List<SpriteNameFileIdPair>(count);

            if (count == 0)
                return;

            Dictionary<long, GUID> internalIdToGuid = null;
            if (m_SpritesMultiple != null && m_SpritesMultiple.Count > 0)
            {
                internalIdToGuid = new Dictionary<long, GUID>(m_SpritesMultiple.Count);
                for (int i = 0; i < m_SpritesMultiple.Count; i++)
                {
                    SpriteDataExt s = m_SpritesMultiple[i];
                    if (s.internalID != 0L && !internalIdToGuid.ContainsKey(s.internalID))
                        internalIdToGuid[s.internalID] = s.spriteID;
                }
            }

            for (int i = 0; i < count; i++)
            {
                SerializedProperty entry = tableProp.GetArrayElementAtIndex(i);
                SerializedProperty firstProp = entry.FindPropertyRelative("first");
                SerializedProperty secondProp = entry.FindPropertyRelative("second");

                string pairName = firstProp != null ? firstProp.stringValue : string.Empty;
                long internalId = secondProp != null ? secondProp.longValue : 0L;

                GUID guid;
                if (internalIdToGuid != null && internalIdToGuid.TryGetValue(internalId, out GUID matchedGuid))
                    guid = matchedGuid;
                else
                    guid = GUID.CreateGUIDFromSInt64(internalId);

                var pair = new SpriteNameFileIdPair(pairName, guid);
                pair.InternalFileId = internalId;
                m_NameFileIdPairs.Add(pair);
            }
        }

        private void LoadSecondaryTextures(SerializedProperty spriteSheetProp)
        {
            SerializedProperty secProp = spriteSheetProp?.FindPropertyRelative("m_SecondaryTextures");
            int count = secProp != null ? secProp.arraySize : 0;
            if (count == 0)
            {
                m_SecondaryTextures = Array.Empty<SecondarySpriteTexture>();
                return;
            }

            m_SecondaryTextures = new SecondarySpriteTexture[count];
            for (int i = 0; i < count; i++)
            {
                SerializedProperty elem = secProp.GetArrayElementAtIndex(i);
                SerializedProperty nameProp = elem.FindPropertyRelative("name");
                SerializedProperty texProp = elem.FindPropertyRelative("texture");
                m_SecondaryTextures[i] = new SecondarySpriteTexture
                {
                    name = nameProp != null ? nameProp.stringValue : string.Empty,
                    texture = texProp != null ? texProp.objectReferenceValue as Texture2D : null
                };
            }
        }

        private void LoadCustomMetadata(SerializedProperty spriteSheetProp)
        {
            m_CustomData = new Dictionary<string, string>(StringComparer.Ordinal);
            SerializedProperty metaProp = spriteSheetProp?.FindPropertyRelative("m_SpriteCustomMetadata");
            SerializedProperty entriesProp = metaProp?.FindPropertyRelative("m_Entries");
            int count = entriesProp != null ? entriesProp.arraySize : 0;
            for (int i = 0; i < count; i++)
            {
                SerializedProperty elem = entriesProp.GetArrayElementAtIndex(i);
                SerializedProperty keyProp = elem.FindPropertyRelative("m_Key");
                SerializedProperty valProp = elem.FindPropertyRelative("m_Value");
                if (keyProp != null && keyProp.stringValue != null)
                    m_CustomData[keyProp.stringValue] = valProp != null ? valProp.stringValue : string.Empty;
            }
        }

        public SpriteRect[] GetSpriteRects()
        {
            if (m_SpriteImportMode == SpriteImportMode.Multiple)
            {
                if (m_SpritesMultiple == null || m_SpritesMultiple.Count == 0)
                    return Array.Empty<SpriteRect>();

                var result = new SpriteRect[m_SpritesMultiple.Count];
                for (int i = 0; i < m_SpritesMultiple.Count; i++)
                    result[i] = m_SpritesMultiple[i].CloneAsSpriteRect();
                return result;
            }

            if (m_SingleSpriteData == null)
                return Array.Empty<SpriteRect>();

            return new[] { m_SingleSpriteData.CloneAsSpriteRect() };
        }

        public void SetSpriteRects(SpriteRect[] spriteRects)
        {
            if (m_SpriteImportMode == SpriteImportMode.None)
                return;

            if (spriteRects == null)
                spriteRects = Array.Empty<SpriteRect>();

            if (m_SpriteImportMode == SpriteImportMode.Single || m_SpriteImportMode == SpriteImportMode.Polygon)
            {
                if (spriteRects.Length == 1 && m_SingleSpriteData != null && spriteRects[0] != null)
                {
                    m_SingleSpriteData.CopyFromSpriteRect(spriteRects[0]);
                    m_SingleRectDirty = true;
                }
                return;
            }

            // Multiple mode: validate unique spriteIDs first
            var incomingByGuid = new Dictionary<GUID, SpriteRect>(spriteRects.Length);
            for (int i = 0; i < spriteRects.Length; i++)
            {
                SpriteRect sr = spriteRects[i];
                if (sr == null)
                    continue;
                GUID id = sr.spriteID;
                if (incomingByGuid.ContainsKey(id))
                    throw new ArgumentException($"Duplicate SpriteRect spriteID detected: {id}");
                incomingByGuid.Add(id, sr);
            }

            if (m_SpritesMultiple == null)
                m_SpritesMultiple = new List<SpriteDataExt>();
            if (m_MultipleIndexByGuid == null)
                m_MultipleIndexByGuid = new Dictionary<GUID, int>();

            // Keep existing sprites that remain in incomingByGuid, preserving internalID and untouched sub-data
            var updatedList = new List<SpriteDataExt>(incomingByGuid.Count);
            var existingMatched = new HashSet<GUID>();
            var claimedInternalIds = new HashSet<long>();

            for (int i = 0; i < m_SpritesMultiple.Count; i++)
            {
                SpriteDataExt existing = m_SpritesMultiple[i];
                if (incomingByGuid.TryGetValue(existing.spriteID, out SpriteRect updatedRect))
                {
                    existing.CopyFromSpriteRect(updatedRect);
                    updatedList.Add(existing);
                    existingMatched.Add(existing.spriteID);
                    if (existing.internalID != 0L)
                        claimedInternalIds.Add(existing.internalID);
                }
            }

            // Collect newly added SpriteRects
            var newRects = new List<SpriteDataExt>();
            for (int i = 0; i < spriteRects.Length; i++)
            {
                SpriteRect sr = spriteRects[i];
                if (sr == null || existingMatched.Contains(sr.spriteID))
                    continue;
                var entry = new SpriteDataExt(sr);
                entry.originalSerializedIndex = -1;
                newRects.Add(entry);
            }

            if (newRects.Count > 0)
            {
                EnsureNameFileIdTableLoaded();
                // Build O(1) lookup tables from m_NameFileIdPairs for two-pass internalID recovery
                Dictionary<GUID, long> tableByGuid = null;
                Dictionary<string, long> tableByName = null;
                if (m_NameFileIdPairs != null && m_NameFileIdPairs.Count > 0)
                {
                    tableByGuid = new Dictionary<GUID, long>(m_NameFileIdPairs.Count);
                    tableByName = new Dictionary<string, long>(m_NameFileIdPairs.Count, StringComparer.Ordinal);
                    for (int i = 0; i < m_NameFileIdPairs.Count; i++)
                    {
                        SpriteNameFileIdPair pair = m_NameFileIdPairs[i];
                        if (pair == null)
                            continue;
                        long fid = pair.InternalFileId != 0L ? pair.InternalFileId : (long)pair.GetFileGUID().GetHashCode();
                        GUID pguid = pair.GetFileGUID();
                        if (!pguid.Empty() && !tableByGuid.ContainsKey(pguid))
                            tableByGuid[pguid] = fid;
                        if (!string.IsNullOrEmpty(pair.name) && !tableByName.ContainsKey(pair.name))
                            tableByName[pair.name] = fid;
                    }
                }

                // Pass 1: match by GUID
                for (int i = 0; i < newRects.Count; i++)
                {
                    SpriteDataExt entry = newRects[i];
                    if (tableByGuid != null
                        && tableByGuid.TryGetValue(entry.spriteID, out long fid)
                        && !claimedInternalIds.Contains(fid))
                    {
                        entry.internalID = fid;
                        claimedInternalIds.Add(fid);
                    }
                }

                // Pass 2: match by name (skipping claimed internalIDs), fallback to spriteID.GetHashCode()
                for (int i = 0; i < newRects.Count; i++)
                {
                    SpriteDataExt entry = newRects[i];
                    if (entry.internalID != 0L)
                        continue;

                    if (tableByName != null
                        && !string.IsNullOrEmpty(entry.name)
                        && tableByName.TryGetValue(entry.name, out long fid)
                        && !claimedInternalIds.Contains(fid))
                    {
                        entry.internalID = fid;
                        claimedInternalIds.Add(fid);
                    }
                    else
                    {
                        entry.internalID = entry.spriteID.GetHashCode();
                        claimedInternalIds.Add(entry.internalID);
                    }
                }

                for (int i = 0; i < newRects.Count; i++)
                    updatedList.Add(newRects[i]);
            }

            m_SpritesMultiple = updatedList;
            RebuildMultipleGuidIndex();
            m_MultipleRectsDirty = true;
        }

        private void RebuildMultipleGuidIndex()
        {
            if (m_MultipleIndexByGuid == null)
                m_MultipleIndexByGuid = new Dictionary<GUID, int>(m_SpritesMultiple.Count);
            else
                m_MultipleIndexByGuid.Clear();

            for (int i = 0; i < m_SpritesMultiple.Count; i++)
                m_MultipleIndexByGuid[m_SpritesMultiple[i].spriteID] = i;
        }

        public IEnumerable<SpriteNameFileIdPair> GetNameFileIdPairs()
        {
            EnsureNameFileIdTableLoaded();
            if (m_NameFileIdPairs == null || m_NameFileIdPairs.Count == 0)
                return Array.Empty<SpriteNameFileIdPair>();

            var result = new SpriteNameFileIdPair[m_NameFileIdPairs.Count];
            for (int i = 0; i < m_NameFileIdPairs.Count; i++)
                result[i] = m_NameFileIdPairs[i]?.Clone();
            return result;
        }

        public void SetNameFileIdPairs(IEnumerable<SpriteNameFileIdPair> nameFileIdPairs)
        {
            EnsureNameFileIdTableLoaded();
            var existingIdByGuid = new Dictionary<GUID, long>();
            if (m_NameFileIdPairs != null)
            {
                for (int i = 0; i < m_NameFileIdPairs.Count; i++)
                {
                    SpriteNameFileIdPair p = m_NameFileIdPairs[i];
                    if (p != null && !p.GetFileGUID().Empty() && p.InternalFileId != 0L && !existingIdByGuid.ContainsKey(p.GetFileGUID()))
                        existingIdByGuid[p.GetFileGUID()] = p.InternalFileId;
                }
            }
            if (m_SpritesMultiple != null)
            {
                for (int i = 0; i < m_SpritesMultiple.Count; i++)
                {
                    SpriteDataExt s = m_SpritesMultiple[i];
                    if (s.internalID != 0L && !existingIdByGuid.ContainsKey(s.spriteID))
                        existingIdByGuid[s.spriteID] = s.internalID;
                }
            }

            var updated = new List<SpriteNameFileIdPair>();
            if (nameFileIdPairs != null)
            {
                foreach (SpriteNameFileIdPair incoming in nameFileIdPairs)
                {
                    if (incoming == null)
                        continue;
                    GUID g = incoming.GetFileGUID();
                    var copy = new SpriteNameFileIdPair(incoming.name, g);
                    GUID resolvedGuid = copy.GetFileGUID();
                    if (existingIdByGuid.TryGetValue(resolvedGuid, out long existingId))
                        copy.InternalFileId = existingId;
                    else if (incoming.InternalFileId != 0L)
                        copy.InternalFileId = incoming.InternalFileId;
                    else
                        copy.InternalFileId = resolvedGuid.GetHashCode();
                    updated.Add(copy);
                }
            }

            m_NameFileIdPairs = updated;
            m_NameFileIdPairsExplicitlySet = true;
        }

        public void Apply()
        {
            if (m_TextureImporter == null || m_CachedSerializedObject == null)
                return;

            SerializedObject so = m_CachedSerializedObject;
            SerializedProperty spriteSheetProp = so.FindProperty("m_SpriteSheet");

            if (m_SpriteImportMode == SpriteImportMode.Multiple)
            {
                ApplyMultipleSprites(spriteSheetProp);
            }
            else if (m_SpriteImportMode == SpriteImportMode.Single || m_SpriteImportMode == SpriteImportMode.Polygon)
            {
                ApplySingleSprite(so, spriteSheetProp);
            }

            if (m_NameFileIdPairsExplicitlySet)
            {
                WriteNameFileIdTable(spriteSheetProp);
                m_NameFileIdPairsExplicitlySet = false;
            }
            else if (m_MultipleRectsDirty && m_SpriteImportMode == SpriteImportMode.Multiple)
            {
                SyncNameFileIdTableWithMultipleSprites();
                WriteNameFileIdTable(spriteSheetProp);
            }

            if (m_SecondaryTexturesDirty)
            {
                WriteSecondaryTextures(spriteSheetProp);
                m_SecondaryTexturesDirty = false;
            }

            if (m_CustomDataDirty)
            {
                WriteCustomMetadata(spriteSheetProp);
                m_CustomDataDirty = false;
            }

            m_SingleRectDirty = false;
            m_MultipleRectsDirty = false;

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private void ApplySingleSprite(SerializedObject so, SerializedProperty spriteSheetProp)
        {
            if (m_SingleSpriteData == null)
                return;

            SpriteDataExt s = m_SingleSpriteData;
            if (m_SingleRectDirty)
            {
                SerializedProperty alignProp = so.FindProperty("m_Alignment");
                if (alignProp != null) alignProp.intValue = (int)s.alignment;

                SerializedProperty borderProp = so.FindProperty("m_SpriteBorder");
                if (borderProp != null) borderProp.vector4Value = s.border;

                SerializedProperty pivotProp = so.FindProperty("m_SpritePivot");
                if (pivotProp != null) pivotProp.vector2Value = s.pivot;

                if (spriteSheetProp != null)
                {
                    SerializedProperty idProp = spriteSheetProp.FindPropertyRelative("m_SpriteID");
                    if (idProp != null) idProp.stringValue = s.GetSpriteIDString();

                    SerializedProperty internalIdProp = spriteSheetProp.FindPropertyRelative("m_InternalID");
                    if (internalIdProp != null && s.internalID != 0L) internalIdProp.longValue = s.internalID;

                    SerializedProperty customDataProp = spriteSheetProp.FindPropertyRelative("m_CustomData");
                    if (customDataProp != null) customDataProp.stringValue = s.customData ?? string.Empty;
                }
            }

            SerializedProperty tessProp = so.FindProperty("m_SpriteTessellationDetail");
            if (tessProp != null)
                tessProp.floatValue = s.tessellationDetail;

            if (spriteSheetProp != null)
                ApplySubDataToProperty(spriteSheetProp, s, clearMissingSubData: false);
        }

        private void ApplyMultipleSprites(SerializedProperty spriteSheetProp)
        {
            if (spriteSheetProp == null || m_SpritesMultiple == null)
                return;

            SerializedProperty spritesProp = spriteSheetProp.FindPropertyRelative("m_Sprites");
            if (spritesProp == null)
                return;

            int oldSize = spritesProp.arraySize;
            int newSize = m_SpritesMultiple.Count;
            bool structuralChange = (oldSize != newSize);
            if (!structuralChange)
            {
                for (int i = 0; i < newSize; i++)
                {
                    if (m_SpritesMultiple[i].originalSerializedIndex != i)
                    {
                        structuralChange = true;
                        break;
                    }
                }
            }

            // Before resizing or overwriting slots in a structural change, preserve untouched sub-data
            // for any surviving sprite that moved to a different array index.
            if (structuralChange)
            {
                for (int i = 0; i < newSize; i++)
                {
                    SpriteDataExt s = m_SpritesMultiple[i];
                    if (s.originalSerializedIndex >= 0 && s.originalSerializedIndex < oldSize && s.originalSerializedIndex != i)
                    {
                        SerializedProperty origElem = spritesProp.GetArrayElementAtIndex(s.originalSerializedIndex);
                        if (s.spriteBone == null)
                            s.spriteBone = SpriteBoneDataTransfer.LoadBonesFromProperty(origElem);
                        if (s.spriteOutline == null)
                            s.spriteOutline = SpriteOutlineDataTransfer.LoadOutlinesFromProperty(origElem, "m_Outline");
                        if (s.spritePhysicsOutline == null)
                            s.spritePhysicsOutline = SpriteOutlineDataTransfer.LoadOutlinesFromProperty(origElem, "m_PhysicsShape");
                        if (s.vertices == null)
                            s.vertices = SpriteMeshDataTransfer.LoadVerticesFromProperty(origElem);
                        if (s.indices == null)
                            s.indices = SpriteMeshDataTransfer.LoadIndicesFromProperty(origElem);
                        if (s.edges == null)
                            s.edges = SpriteMeshDataTransfer.LoadEdgesFromProperty(origElem);
                    }
                }

                if (spritesProp.arraySize != newSize)
                    spritesProp.arraySize = newSize;
            }

            for (int i = 0; i < newSize; i++)
            {
                SpriteDataExt s = m_SpritesMultiple[i];
                SerializedProperty elem = spritesProp.GetArrayElementAtIndex(i);
                bool isNewOrMoved = (s.originalSerializedIndex != i);

                if (m_MultipleRectsDirty || isNewOrMoved)
                {
                    // SerializedProperty.arraySize grows a non-empty array by deep-cloning element [oldSize - 1],
                    // so newly appended elements are only guaranteed zero-initialized when oldSize == 0.
                    bool freshZeroInitSlot = s.originalSerializedIndex < 0 && oldSize == 0;

                    SerializedProperty nameProp = elem.FindPropertyRelative("m_Name");
                    if (nameProp != null) nameProp.stringValue = s.name ?? string.Empty;

                    SerializedProperty rectProp = elem.FindPropertyRelative("m_Rect");
                    if (rectProp != null) rectProp.rectValue = s.rect;

                    SerializedProperty alignProp = elem.FindPropertyRelative("m_Alignment");
                    if (alignProp != null) alignProp.intValue = (int)s.alignment;

                    SerializedProperty pivotProp = elem.FindPropertyRelative("m_Pivot");
                    if (pivotProp != null) pivotProp.vector2Value = s.pivot;

                    if (!freshZeroInitSlot || s.border != Vector4.zero)
                    {
                        SerializedProperty borderProp = elem.FindPropertyRelative("m_Border");
                        if (borderProp != null) borderProp.vector4Value = s.border;
                    }

                    if (!freshZeroInitSlot || !string.IsNullOrEmpty(s.customData))
                    {
                        SerializedProperty customDataProp = elem.FindPropertyRelative("m_CustomData");
                        if (customDataProp != null) customDataProp.stringValue = s.customData ?? string.Empty;
                    }

                    SerializedProperty idProp = elem.FindPropertyRelative("m_SpriteID");
                    if (idProp != null) idProp.stringValue = s.GetSpriteIDString();

                    SerializedProperty internalIdProp = elem.FindPropertyRelative("m_InternalID");
                    if (internalIdProp != null) internalIdProp.longValue = s.internalID;
                }

                SerializedProperty tessProp = elem.FindPropertyRelative("m_TessellationDetail");
                if (tessProp != null)
                    tessProp.floatValue = s.tessellationDetail;

                // Clear stale sub-data on any brand-new sprite whenever the prior array was non-empty
                // (covers both reused slots i < oldSize and cloned-from-last slots i >= oldSize).
                bool clearStaleSubData = s.originalSerializedIndex < 0 && oldSize > 0;
                ApplySubDataToProperty(elem, s, clearStaleSubData);

                s.originalSerializedIndex = i;
            }
        }

        private static void ApplySubDataToProperty(SerializedProperty containerProp, SpriteDataExt s, bool clearMissingSubData)
        {
            if (s.spriteBone != null)
                SpriteBoneDataTransfer.ApplyBonesToProperty(containerProp, s.spriteBone);
            else if (clearMissingSubData)
                SpriteBoneDataTransfer.ClearBonesOnProperty(containerProp);

            if (s.spriteOutline != null)
                SpriteOutlineDataTransfer.ApplyOutlinesToProperty(containerProp, "m_Outline", s.spriteOutline);
            else if (clearMissingSubData)
                SpriteOutlineDataTransfer.ClearOutlinesOnProperty(containerProp, "m_Outline");

            if (s.spritePhysicsOutline != null)
                SpriteOutlineDataTransfer.ApplyOutlinesToProperty(containerProp, "m_PhysicsShape", s.spritePhysicsOutline);
            else if (clearMissingSubData)
                SpriteOutlineDataTransfer.ClearOutlinesOnProperty(containerProp, "m_PhysicsShape");

            if (s.vertices != null)
                SpriteMeshDataTransfer.ApplyVerticesToProperty(containerProp, s.vertices);
            else if (clearMissingSubData)
                SpriteMeshDataTransfer.ClearVerticesOnProperty(containerProp);

            if (s.indices != null)
                SpriteMeshDataTransfer.ApplyIndicesToProperty(containerProp, s.indices);
            else if (clearMissingSubData)
                SpriteMeshDataTransfer.ClearIndicesOnProperty(containerProp);

            if (s.edges != null)
                SpriteMeshDataTransfer.ApplyEdgesToProperty(containerProp, s.edges);
            else if (clearMissingSubData)
                SpriteMeshDataTransfer.ClearEdgesOnProperty(containerProp);
        }

        private void SyncNameFileIdTableWithMultipleSprites()
        {
            EnsureNameFileIdTableLoaded();
            if (m_NameFileIdPairs == null)
                m_NameFileIdPairs = new List<SpriteNameFileIdPair>();

            int origCount = m_NameFileIdPairs.Count;
            var indexByGuid = new Dictionary<GUID, int>(origCount);
            var indexByInternalId = new Dictionary<long, int>(origCount);
            for (int i = 0; i < origCount; i++)
            {
                SpriteNameFileIdPair pair = m_NameFileIdPairs[i];
                if (pair == null)
                    continue;
                GUID g = pair.GetFileGUID();
                if (!g.Empty() && !indexByGuid.ContainsKey(g))
                    indexByGuid[g] = i;
                if (pair.InternalFileId != 0L && !indexByInternalId.ContainsKey(pair.InternalFileId))
                    indexByInternalId[pair.InternalFileId] = i;
            }

            int activeCount = m_SpritesMultiple.Count;
            var claimed = origCount > 0 ? new bool[origCount] : Array.Empty<bool>();
            var matchedActive = activeCount > 0 ? new bool[activeCount] : Array.Empty<bool>();
            var activeNames = new HashSet<string>(activeCount, StringComparer.Ordinal);

            // Pass 1: match active sprites strictly by GUID then internalID against unclaimed existing slots.
            for (int i = 0; i < activeCount; i++)
            {
                SpriteDataExt s = m_SpritesMultiple[i];
                string spriteName = s.name ?? string.Empty;
                if (!string.IsNullOrEmpty(spriteName))
                    activeNames.Add(spriteName);

                int targetIdx = -1;
                if (indexByGuid.TryGetValue(s.spriteID, out int guidIdx) && !claimed[guidIdx])
                    targetIdx = guidIdx;
                else if (s.internalID != 0L && indexByInternalId.TryGetValue(s.internalID, out int idIdx) && !claimed[idIdx])
                    targetIdx = idIdx;

                if (targetIdx >= 0)
                {
                    claimed[targetIdx] = true;
                    matchedActive[i] = true;
                    SpriteNameFileIdPair existing = m_NameFileIdPairs[targetIdx];
                    existing.name = spriteName;
                    existing.SetFileGUID(s.spriteID);
                    existing.InternalFileId = s.internalID;
                }
            }

            // Pass 2: match remaining active sprites by name only against still-unclaimed historical slots, else append.
            Dictionary<string, int> unclaimedByName = null;
            for (int i = 0; i < activeCount; i++)
            {
                if (matchedActive[i])
                    continue;

                if (unclaimedByName == null)
                {
                    unclaimedByName = new Dictionary<string, int>(origCount, StringComparer.Ordinal);
                    for (int k = 0; k < origCount; k++)
                    {
                        if (claimed[k])
                            continue;
                        SpriteNameFileIdPair hist = m_NameFileIdPairs[k];
                        if (hist != null && !string.IsNullOrEmpty(hist.name) && !unclaimedByName.ContainsKey(hist.name))
                            unclaimedByName[hist.name] = k;
                    }
                }

                SpriteDataExt s = m_SpritesMultiple[i];
                string spriteName = s.name ?? string.Empty;
                if (!string.IsNullOrEmpty(spriteName)
                    && unclaimedByName.TryGetValue(spriteName, out int histIdx)
                    && !claimed[histIdx])
                {
                    claimed[histIdx] = true;
                    SpriteNameFileIdPair existing = m_NameFileIdPairs[histIdx];
                    existing.name = spriteName;
                    existing.SetFileGUID(s.spriteID);
                    if (s.internalID != 0L)
                        existing.InternalFileId = s.internalID;
                    else if (existing.InternalFileId != 0L)
                        s.internalID = existing.InternalFileId;
                }
                else
                {
                    var pair = new SpriteNameFileIdPair(spriteName, s.spriteID);
                    pair.InternalFileId = s.internalID;
                    m_NameFileIdPairs.Add(pair);
                }
            }

            // Pass 3: drop only unclaimed historical entries whose name collides with any active sprite's name.
            bool needsCompact = false;
            for (int k = 0; k < origCount; k++)
            {
                if (!claimed[k])
                {
                    SpriteNameFileIdPair hist = m_NameFileIdPairs[k];
                    if (hist == null || (!string.IsNullOrEmpty(hist.name) && activeNames.Contains(hist.name)))
                    {
                        needsCompact = true;
                        break;
                    }
                }
            }

            if (needsCompact)
            {
                var compacted = new List<SpriteNameFileIdPair>(m_NameFileIdPairs.Count);
                for (int k = 0; k < m_NameFileIdPairs.Count; k++)
                {
                    SpriteNameFileIdPair entry = m_NameFileIdPairs[k];
                    if (entry == null)
                        continue;
                    if (k >= origCount || claimed[k] || string.IsNullOrEmpty(entry.name) || !activeNames.Contains(entry.name))
                        compacted.Add(entry);
                }
                m_NameFileIdPairs = compacted;
            }
        }

        private void WriteNameFileIdTable(SerializedProperty spriteSheetProp)
        {
            SerializedProperty tableProp = spriteSheetProp?.FindPropertyRelative("m_NameFileIdTable");
            if (tableProp == null)
                return;

            int count = m_NameFileIdPairs != null ? m_NameFileIdPairs.Count : 0;
            tableProp.arraySize = count;
            for (int i = 0; i < count; i++)
            {
                SpriteNameFileIdPair pair = m_NameFileIdPairs[i];
                SerializedProperty entry = tableProp.GetArrayElementAtIndex(i);
                SerializedProperty firstProp = entry.FindPropertyRelative("first");
                SerializedProperty secondProp = entry.FindPropertyRelative("second");
                if (firstProp != null) firstProp.stringValue = pair.name ?? string.Empty;
                if (secondProp != null) secondProp.longValue = pair.InternalFileId != 0L ? pair.InternalFileId : (long)pair.GetFileGUID().GetHashCode();
            }
        }

        private void WriteSecondaryTextures(SerializedProperty spriteSheetProp)
        {
            SerializedProperty secProp = spriteSheetProp?.FindPropertyRelative("m_SecondaryTextures");
            if (secProp == null)
                return;

            int count = m_SecondaryTextures != null ? m_SecondaryTextures.Length : 0;
            secProp.arraySize = count;
            for (int i = 0; i < count; i++)
            {
                SecondarySpriteTexture st = m_SecondaryTextures[i];
                SerializedProperty elem = secProp.GetArrayElementAtIndex(i);
                SerializedProperty nameProp = elem.FindPropertyRelative("name");
                SerializedProperty texProp = elem.FindPropertyRelative("texture");
                if (nameProp != null) nameProp.stringValue = st.name ?? string.Empty;
                if (texProp != null) texProp.objectReferenceValue = st.texture;
            }
        }

        private void WriteCustomMetadata(SerializedProperty spriteSheetProp)
        {
            SerializedProperty metaProp = spriteSheetProp?.FindPropertyRelative("m_SpriteCustomMetadata");
            SerializedProperty entriesProp = metaProp?.FindPropertyRelative("m_Entries");
            if (entriesProp == null)
                return;

            int count = m_CustomData != null ? m_CustomData.Count : 0;
            entriesProp.arraySize = count;
            if (count == 0)
                return;

            int idx = 0;
            foreach (KeyValuePair<string, string> kv in m_CustomData)
            {
                SerializedProperty elem = entriesProp.GetArrayElementAtIndex(idx++);
                SerializedProperty keyProp = elem.FindPropertyRelative("m_Key");
                SerializedProperty valProp = elem.FindPropertyRelative("m_Value");
                if (keyProp != null) keyProp.stringValue = kv.Key ?? string.Empty;
                if (valProp != null) valProp.stringValue = kv.Value ?? string.Empty;
            }
        }

        // Internal lookup helpers used by sub-provider transfers (0 B GC on steady-state queries)

        internal SpriteDataExt GetSpriteData(GUID guid)
        {
            if (m_SpriteImportMode == SpriteImportMode.None)
                return null;
            if (m_SpriteImportMode == SpriteImportMode.Multiple)
            {
                if (m_MultipleIndexByGuid != null && m_MultipleIndexByGuid.TryGetValue(guid, out int idx))
                    return m_SpritesMultiple[idx];
                return null;
            }
            return m_SingleSpriteData;
        }

        internal SerializedProperty GetSpriteSerializedProperty(GUID guid)
        {
            if (m_SpriteImportMode == SpriteImportMode.None)
                throw new InvalidOperationException("Cannot access sprite serialized data when SpriteImportMode is None.");

            if (m_CachedSerializedObject == null)
                throw new InvalidOperationException("TextureImporterDataProvider has not been initialized. Call InitSpriteEditorDataProvider() first.");

            SerializedProperty spriteSheetProp = m_CachedSerializedObject.FindProperty("m_SpriteSheet");
            if (spriteSheetProp == null)
                throw new InvalidOperationException("TextureImporter SerializedObject does not expose m_SpriteSheet.");

            if (m_SpriteImportMode == SpriteImportMode.Multiple)
            {
                if (m_MultipleIndexByGuid == null || !m_MultipleIndexByGuid.TryGetValue(guid, out int idx))
                    throw new InvalidOperationException($"Sprite GUID '{guid}' was not found in Multiple sprite list.");

                int serializedIdx = m_SpritesMultiple[idx].originalSerializedIndex;
                SerializedProperty spritesProp = spriteSheetProp.FindPropertyRelative("m_Sprites");
                if (spritesProp == null || serializedIdx < 0 || serializedIdx >= spritesProp.arraySize)
                    throw new InvalidOperationException($"Sprite serialized index {serializedIdx} for GUID '{guid}' is out of range of m_SpriteSheet.m_Sprites.");

                return spritesProp.GetArrayElementAtIndex(serializedIdx);
            }

            return spriteSheetProp;
        }

        internal SecondarySpriteTexture[] SecondaryTextures
        {
            get
            {
                EnsureSecondaryTexturesLoaded();
                return m_SecondaryTextures ?? Array.Empty<SecondarySpriteTexture>();
            }
            set
            {
                m_SecondaryTexturesLoaded = true;
                m_SecondaryTextures = value != null ? (SecondarySpriteTexture[])value.Clone() : Array.Empty<SecondarySpriteTexture>();
                m_SecondaryTexturesDirty = true;
            }
        }

        internal IEnumerable<string> GetCustomDataKeys()
        {
            EnsureCustomDataLoaded();
            return m_CustomData != null ? (IEnumerable<string>)m_CustomData.Keys : Array.Empty<string>();
        }

        internal void SetCustomData(string key, string data)
        {
            if (key == null)
                return;
            EnsureCustomDataLoaded();
            if (m_CustomData == null)
                m_CustomData = new Dictionary<string, string>(StringComparer.Ordinal);
            m_CustomData[key] = data;
            m_CustomDataDirty = true;
        }

        internal void RemoveCustomData(string key)
        {
            if (key == null)
                return;
            EnsureCustomDataLoaded();
            if (m_CustomData != null && m_CustomData.Remove(key))
                m_CustomDataDirty = true;
        }

        internal bool TryGetCustomData(string key, out string data)
        {
            EnsureCustomDataLoaded();
            if (key != null && m_CustomData != null && m_CustomData.TryGetValue(key, out data))
                return true;
            data = null;
            return false;
        }
    }
}
#endif
