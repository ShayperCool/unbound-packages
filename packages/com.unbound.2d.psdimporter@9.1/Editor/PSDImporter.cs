#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using PaintDotNet.Data.PhotoshopFileType;
using PDNWrapper;
using PhotoshopFile;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEditor.AssetImporters;
using UnityEditor.U2D.Common;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.U2D;
#if ENABLE_2D_ANIMATION
using UnityEditor.U2D.Animation;
using UnityEngine.U2D.Animation;
#endif

namespace UnityEditor.U2D.PSD
{
    [Serializable]
    internal struct PSDApplyEvent
    {
        public int instance_id;
        public int texture_type;
        public int sprite_mode;
        public bool mosaic_layer;
        public bool import_hidden_layer;
        public bool character_mode;
        public bool generate_go_hierarchy;
        public bool reslice_from_layer;
        public bool is_character_rigged;
        public SpriteAlignment character_alignment;
        public bool is_psd;
        public PsdColorMode color_mode;
    }

    [ScriptedImporter(23100002, new string[] { "psb" }, new[] { "psd" }, AllowCaching = true)]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.2d.psdimporter@9.1")]
    [MovedFrom("UnityEditor.Experimental.AssetImporters")]
    public partial class PSDImporter : ScriptedImporter, ISpriteEditorDataProvider
    {
        internal enum ELayerMappingOption
        {
            UseLayerName = 0,
            UseLayerNameCaseSensitive = 1,
            UseLayerId = 2
        }

        [SerializeField]
        private TextureImporterSettings m_TextureImporterSettings = new TextureImporterSettings
        {
            textureType = TextureImporterType.Sprite,
            textureShape = TextureImporterShape.Texture2D,
            spriteMode = (int)SpriteImportMode.Multiple,
            spriteExtrude = 1u,
            spriteMeshType = SpriteMeshType.Tight,
            spriteAlignment = (int)SpriteAlignment.Center,
            spritePivot = new Vector2(0.5f, 0.5f),
            spritePixelsPerUnit = 100f,
            spriteBorder = Vector4.zero,
            spriteTessellationDetail = -1f,
            mipmapEnabled = true,
            mipmapFilter = TextureImporterMipFilter.BoxFilter,
            sRGBTexture = true,
            borderMipmap = false,
            mipMapsPreserveCoverage = false,
            alphaTestReferenceValue = 0.5f,
            readable = false,
            streamingMipmaps = false,
            streamingMipmapsPriority = 0,
            fadeOut = false,
            mipmapFadeDistanceStart = 1,
            mipmapFadeDistanceEnd = 3,
            alphaSource = TextureImporterAlphaSource.FromInput,
            alphaIsTransparency = true,
            npotScale = TextureImporterNPOTScale.ToNearest,
            filterMode = FilterMode.Bilinear,
            aniso = 1,
            mipmapBias = 0f,
            wrapModeU = TextureWrapMode.Repeat,
            wrapModeV = TextureWrapMode.Repeat,
            wrapModeW = TextureWrapMode.Repeat,
            swizzleR = TextureImporterSwizzle.R,
            swizzleG = TextureImporterSwizzle.G,
            swizzleB = TextureImporterSwizzle.B,
            swizzleA = TextureImporterSwizzle.A
        };

        [SerializeField]
        private List<SpriteMetaData> m_SingleSpriteImportData = new List<SpriteMetaData> { new SpriteMetaData() };

        [SerializeField]
        private List<SpriteMetaData> m_MultiSpriteImportData = new List<SpriteMetaData>();

        [SerializeField]
        private List<SpriteMetaData> m_LayeredSpriteImportData = new List<SpriteMetaData>();

        [Obsolete("Legacy pre-9.0 container retained for migration.")]
        [SerializeField]
        private List<SpriteMetaData> m_SpriteImportData = new List<SpriteMetaData>();

        [Obsolete("Legacy pre-9.0 container retained for migration.")]
        [SerializeField]
        private List<SpriteMetaData> m_RigSpriteImportData = new List<SpriteMetaData>();

        [Obsolete("Legacy pre-9.0 container retained for migration.")]
        [SerializeField]
        private List<SpriteMetaData> m_SharedRigSpriteImportData = new List<SpriteMetaData>();

        [Obsolete("Legacy pre-9.0 container retained for migration.")]
        [SerializeField]
        private List<SpriteMetaData> m_MosaicSpriteImportData = new List<SpriteMetaData>();

#if ENABLE_2D_ANIMATION
        [SerializeField]
        private CharacterData m_SharedRigCharacterData;

        [SerializeField]
        private CharacterData m_CharacterData;
#endif

        [SerializeField]
        private List<TextureImporterPlatformSettings> m_PlatformSettings = new List<TextureImporterPlatformSettings>();

        [SerializeField]
        private bool m_MosaicLayers = true;

        [SerializeField]
        private bool m_CharacterMode = true;

        [SerializeField]
        private Vector2 m_DocumentPivot = Vector2.zero;

        [SerializeField]
        private SpriteAlignment m_DocumentAlignment = SpriteAlignment.BottomCenter;

        [SerializeField]
        private bool m_ImportHiddenLayers = false;

        [SerializeField]
        private ELayerMappingOption m_LayerMappingOption = ELayerMappingOption.UseLayerId;

        [SerializeField]
        private bool m_GeneratePhysicsShape = false;

        [SerializeField]
        private bool m_PaperDollMode = false;

        [SerializeField]
        private bool m_KeepDupilcateSpriteName = true;

        [SerializeField]
        private int m_Padding = 4;

        [SerializeField]
        private ushort m_SpriteSizeExpand = 0;

        [SerializeField]
        private string m_SkeletonAssetReferenceID = null;

        [SerializeField]
        private ScriptableObject m_Pipeline = null;

        [SerializeField]
        private string m_PipelineVersion = null;

#if ENABLE_2D_ANIMATION
        [SerializeField]
        private SpriteCategoryList m_SpriteCategoryList = new SpriteCategoryList { categories = new List<SpriteCategory>() };
#endif

        [SerializeField]
        private string m_SpritePackingTag = string.Empty;

        [SerializeField]
        private bool m_ResliceFromLayer = false;

        [SerializeField]
        private PSDLayerImportSetting[] m_PSDLayerImportSetting = null;

        [SerializeField]
        private List<PSDLayer> m_PsdLayers = new List<PSDLayer>();

        [Obsolete("Legacy pre-9.0 container retained for migration.")]
        [SerializeField]
        private List<PSDLayer> m_MosaicPSDLayers = new List<PSDLayer>();

        [Obsolete("Legacy pre-9.0 container retained for migration.")]
        [SerializeField]
        private List<PSDLayer> m_RigPSDLayers = new List<PSDLayer>();

        [Obsolete("Legacy pre-9.0 container retained for migration.")]
        [SerializeField]
        private List<PSDLayer> m_SharedRigPSDLayers = new List<PSDLayer>();

        [SerializeField]
        private bool m_ImportFileNodeState = true;

        [SerializeField]
        private long m_PlatformSettingsDirtyTick = 0;

        [SerializeField]
        private bool m_SpriteSizeExpandChanged = false;

        [SerializeField]
        private bool m_GenerateGOHierarchy = false;

        [SerializeField]
        private string m_TextureAssetName = null;

        [SerializeField]
        private string m_PrefabAssetName = null;

        [SerializeField]
        private string m_SpriteLibAssetName = null;

        [SerializeField]
        private string m_SkeletonAssetName = null;

        [SerializeField]
        private SecondarySpriteTexture[] m_SecondarySpriteTextures = null;

        [NonSerialized]
        private PSDImportData m_ImportData;

        [NonSerialized]
        private Texture2D m_CurrentImportedTexture;

        public PSDImporter()
        {
            if (m_TextureImporterSettings != null)
            {
                m_TextureImporterSettings.swizzleR = TextureImporterSwizzle.R;
                m_TextureImporterSettings.swizzleG = TextureImporterSwizzle.G;
                m_TextureImporterSettings.swizzleB = TextureImporterSwizzle.B;
                m_TextureImporterSettings.swizzleA = TextureImporterSwizzle.A;
            }
        }

        internal TextureImporterSettings textureImporterSettings => m_TextureImporterSettings;

        internal List<TextureImporterPlatformSettings> platformSettingsList
        {
            get
            {
                if (m_PlatformSettings == null)
                    m_PlatformSettings = new List<TextureImporterPlatformSettings>();
                return m_PlatformSettings;
            }
        }

        internal void EnsureSpriteImportDataContainers()
        {
            if (m_TextureImporterSettings == null)
                m_TextureImporterSettings = new TextureImporterSettings();
            if (m_SingleSpriteImportData == null)
                m_SingleSpriteImportData = new List<SpriteMetaData>();
            if (m_SingleSpriteImportData.Count == 0)
                m_SingleSpriteImportData.Add(new SpriteMetaData());
            if (m_MultiSpriteImportData == null)
                m_MultiSpriteImportData = new List<SpriteMetaData>();
            if (m_LayeredSpriteImportData == null)
                m_LayeredSpriteImportData = new List<SpriteMetaData>();
            if (m_PsdLayers == null)
                m_PsdLayers = new List<PSDLayer>();
        }

#pragma warning disable CS0618
        internal void MigrateOlderData()
        {
            EnsureSpriteImportDataContainers();

            if (m_LayeredSpriteImportData.Count == 0)
            {
                if (m_SharedRigSpriteImportData != null && m_SharedRigSpriteImportData.Count > 0)
                    m_LayeredSpriteImportData.AddRange(m_SharedRigSpriteImportData);
                else if (m_RigSpriteImportData != null && m_RigSpriteImportData.Count > 0)
                    m_LayeredSpriteImportData.AddRange(m_RigSpriteImportData);
                else if (m_MosaicSpriteImportData != null && m_MosaicSpriteImportData.Count > 0)
                    m_LayeredSpriteImportData.AddRange(m_MosaicSpriteImportData);
            }

            if (m_MultiSpriteImportData.Count == 0 && m_SpriteImportData != null && m_SpriteImportData.Count > 0)
            {
                if ((SpriteImportMode)m_TextureImporterSettings.spriteMode == SpriteImportMode.Multiple && !m_MosaicLayers)
                    m_MultiSpriteImportData.AddRange(m_SpriteImportData);
                else if (m_SingleSpriteImportData.Count == 0 ||
                         (string.IsNullOrEmpty(m_SingleSpriteImportData[0].name) && m_SingleSpriteImportData[0].spriteID.Empty()))
                {
                    m_SingleSpriteImportData.Clear();
                    m_SingleSpriteImportData.Add(m_SpriteImportData[0]);
                }
            }

            if (m_PsdLayers.Count == 0)
            {
                if (m_SharedRigPSDLayers != null && m_SharedRigPSDLayers.Count > 0)
                    m_PsdLayers.AddRange(m_SharedRigPSDLayers);
                else if (m_RigPSDLayers != null && m_RigPSDLayers.Count > 0)
                    m_PsdLayers.AddRange(m_RigPSDLayers);
                else if (m_MosaicPSDLayers != null && m_MosaicPSDLayers.Count > 0)
                    m_PsdLayers.AddRange(m_MosaicPSDLayers);
            }
        }
#pragma warning restore CS0618

        public override void OnImportAsset(AssetImportContext ctx)
        {
            EnsureSpriteImportDataContainers();
            m_CurrentImportedTexture = null;

            string filePath = ctx.assetPath;
            string assetStem = Path.GetFileNameWithoutExtension(filePath);

            Document doc = null;
            var ownedTempBuffers = new List<NativeArray<Color32>>();
            NativeArray<Color32> finalBuffer = default;

            try
            {
                bool hasPerLayerOverrides = m_PSDLayerImportSetting != null && m_PSDLayerImportSetting.Length > 0;
                bool decodeHidden = m_ImportHiddenLayers || hasPerLayerOverrides;

                // Read source file in a single pooled syscall and close FileStream before parsing
                doc = PsdLoad.LoadFromFile(filePath, decodeHiddenLayers: decodeHidden);

                int docW = doc.width;
                int docH = doc.height;

                // Create hidden PSDImportData sub-asset
                m_ImportData = ScriptableObject.CreateInstance<PSDImportData>();
                m_ImportData.name = "PSDImportData";
                m_ImportData.hideFlags = HideFlags.HideInHierarchy;
                m_ImportData.documentSize = new Vector2Int(docW, docH);

                // Validate/deduplicate layer IDs when mapping by LayerID
                ValidateLayerIds(doc.Layers, ctx);

                // Build parent index map for doc.Layers
                var layerIndexMap = new Dictionary<BitmapLayer, int>(doc.Layers.Count);
                for (int i = 0; i < doc.Layers.Count; i++)
                    layerIndexMap[doc.Layers[i]] = i;

                // Pair current document layers 1-to-1 in document order with previous m_PsdLayers and m_PSDLayerImportSetting
                List<PSDLayer> pairedLayers = PairLayersWithPrevious(doc.Layers, layerIndexMap, out bool[] importFlag, out bool[] flattenFlag, out PSDLayer[] matchedPrev);

                var spriteModeToUse = (SpriteImportMode)m_TextureImporterSettings.spriteMode;
                bool isSprite = m_TextureImporterSettings.textureType == TextureImporterType.Sprite;
                bool useMosaic = isSprite && m_MosaicLayers && spriteModeToUse == SpriteImportMode.Multiple;

                int finalW = 0;
                int finalH = 0;
                List<SpriteMetaData> activeSprites = null;

                var platformSettings = GetImporterPlatformSettings(EditorUserBuildSettings.activeBuildTarget);
                bool requireSquarePOT = IsPvrtcFormat(platformSettings.format);

                if (useMosaic)
                {
                    // Collect extractable non-empty layers (including flattened groups)
                    var extractedIndices = new List<int>(doc.Layers.Count);
                    var extractedBuffers = new List<NativeArray<Color32>>(doc.Layers.Count);
                    var extractedWidths = new List<int>(doc.Layers.Count);
                    var extractedHeights = new List<int>(doc.Layers.Count);
                    var extractedUnityRects = new List<RectInt>(doc.Layers.Count);

                    bool[] consumedByGroup = new bool[doc.Layers.Count];

                    for (int i = 0; i < doc.Layers.Count; i++)
                    {
                        if (consumedByGroup[i])
                            continue;

                        BitmapLayer layer = doc.Layers[i];
                        PSDLayer psdLayer = pairedLayers[i];
                        psdLayer.isImported = false;

                        if (!importFlag[i])
                            continue;

                        if (layer.IsGroup)
                        {
                            if (!flattenFlag[i])
                                continue;

                            // Mark all descendants as consumed and composite them back-to-front
                            if (TryFlattenGroup(doc.Layers, layerIndexMap, i, importFlag, consumedByGroup, docW, docH, out NativeArray<Color32> groupBuf, out RectInt groupRect))
                            {
                                ownedTempBuffers.Add(groupBuf);
                                if (PrepareMosaicLayer(groupBuf))
                                {
                                    psdLayer.isImported = true;
                                    extractedIndices.Add(i);
                                    extractedBuffers.Add(groupBuf);
                                    extractedWidths.Add(groupRect.width);
                                    extractedHeights.Add(groupRect.height);
                                    extractedUnityRects.Add(groupRect);
                                }
                            }
                            continue;
                        }

                        // Skip if any ancestor group is not imported
                        if (!AreAncestorsImported(doc.Layers, layerIndexMap, i, importFlag))
                            continue;

                        if (layer.Surface == null || !layer.Surface.IsCreated)
                            continue;

                        RectInt srcRect = layer.UnityDocumentRect;
                        RectInt clipped = IntersectRect(srcRect, new RectInt(0, 0, docW, docH));
                        if (clipped.width <= 0 || clipped.height <= 0)
                            continue;

                        NativeArray<Color32> layerBuf;
                        if (clipped.x == srcRect.x && clipped.y == srcRect.y &&
                            clipped.width == srcRect.width && clipped.height == srcRect.height)
                        {
                            layerBuf = layer.Surface.color;
                        }
                        else
                        {
                            layerBuf = CropSurface(layer.Surface.color, srcRect, clipped);
                            ownedTempBuffers.Add(layerBuf);
                        }

                        if (!PrepareMosaicLayer(layerBuf))
                            continue;

                        psdLayer.isImported = true;
                        extractedIndices.Add(i);
                        extractedBuffers.Add(layerBuf);
                        extractedWidths.Add(clipped.width);
                        extractedHeights.Add(clipped.height);
                        extractedUnityRects.Add(clipped);
                    }

                    // Populate PSDImportData layer summary
                    PopulateImportDataLayers(m_ImportData, doc.Layers, pairedLayers);
                    ctx.AddObjectToAsset("PSDImportData", m_ImportData);

                    if (extractedBuffers.Count == 0)
                    {
                        // 9.1.1: Zero visible/extractable layers must warn and complete safely without throwing
                        m_PsdLayers = pairedLayers;
                        m_LayeredSpriteImportData.Clear();
                        ctx.LogImportWarning($"No visible non-empty layers found to import in '{filePath}'.");
                        return;
                    }

                    // Pack extracted layer buffers into a mosaic atlas
                    RectInt[] packedRects;
                    Vector2Int[] uvTransforms;
                    NativeArray<Color32>[] bufArr = extractedBuffers.ToArray();
                    int[] wArr = extractedWidths.ToArray();
                    int[] hArr = extractedHeights.ToArray();

                    if (m_Pipeline is Pipeline customPipeline)
                    {
                        customPipeline.PackImage(
                            bufArr,
                            wArr,
                            hArr,
                            m_Padding,
                            m_SpriteSizeExpand,
                            out finalBuffer,
                            out finalW,
                            out finalH,
                            out packedRects,
                            out uvTransforms,
                            requireSquarePOT);
                    }
                    else
                    {
                        ImagePacker.Pack(
                            bufArr,
                            wArr,
                            hArr,
                            m_Padding,
                            m_SpriteSizeExpand,
                            out finalBuffer,
                            out finalW,
                            out finalH,
                            out packedRects,
                            out uvTransforms,
                            requireSquarePOT);
                    }

                    // Sync m_LayeredSpriteImportData preserving SpriteIDs, pivots, borders, bones, meshes, outlines
                    SyncMosaicSpriteMetaData(
                        filePath,
                        pairedLayers,
                        matchedPrev,
                        extractedIndices,
                        extractedUnityRects,
                        packedRects,
                        uvTransforms,
                        finalW,
                        finalH);

                    m_PsdLayers = pairedLayers;
                    m_SpriteSizeExpandChanged = false;
                    activeSprites = m_LayeredSpriteImportData;
                }
                else
                {
                    // Flattened path (Default / Non-Sprite, Single Sprite, or Multiple without Mosaic)
                    finalW = docW;
                    finalH = docH;
                    finalBuffer = new NativeArray<Color32>(checked(docW * docH), Allocator.Persistent, NativeArrayOptions.ClearMemory);
                    CompositeDocumentFlattened(doc.Layers, layerIndexMap, importFlag, finalBuffer, docW, docH);

                    PopulateImportDataLayers(m_ImportData, doc.Layers, pairedLayers);
                    ctx.AddObjectToAsset("PSDImportData", m_ImportData);

                    m_PsdLayers = pairedLayers;

                    if (isSprite)
                    {
                        if (spriteModeToUse == SpriteImportMode.Multiple)
                        {
                            for (int i = 0; i < m_MultiSpriteImportData.Count; i++)
                            {
                                var sm = m_MultiSpriteImportData[i];
                                if (sm != null && sm.alignment != SpriteAlignment.Custom)
                                    sm.pivot = GetSpritePivotForAlignment(sm.alignment, sm.pivot);
                            }
                            activeSprites = m_MultiSpriteImportData;
                        }
                        else
                        {
                            if (m_SingleSpriteImportData.Count == 0)
                                m_SingleSpriteImportData.Add(new SpriteMetaData());

                            var single = m_SingleSpriteImportData[0];
                            if (string.IsNullOrEmpty(single.name))
                                single.name = assetStem + "_1";
                            single.rect = new Rect(0, 0, docW, docH);
                            single.alignment = (SpriteAlignment)m_TextureImporterSettings.spriteAlignment;
                            single.pivot = GetSpritePivotForAlignment(single.alignment, m_TextureImporterSettings.spritePivot);
                            single.border = m_TextureImporterSettings.spriteBorder;
                            if (single.spriteID.Empty())
                                single.spriteID = ComputeDeterministicGuid(filePath, single.name, 0, 0);
                            activeSprites = m_SingleSpriteImportData;
                        }
                    }
                }

                // Update actual texture size BEFORE TextureGenerator runs postprocessors (SpritePostProcess reads it!)
                m_ImportData.textureActualWidth = finalW;
                m_ImportData.textureActualHeight = finalH;

#if ENABLE_2D_ANIMATION
                if (inCharacterMode)
                {
                    CharacterData syncedCharData = BuildSyncedCharacterData();
                    bool useShared = ResolveMainSkeletonAsset() != null;
                    if (useShared)
                        m_SharedRigCharacterData = syncedCharData;
                    else
                        m_CharacterData = syncedCharData;
                }
#endif

                // Generate Texture2D & Sprite[] via com.unbound.2d.common TextureGeneratorHelper
                TextureGenerationOutput output = GenerateTextureAndSprites(
                    filePath,
                    finalBuffer,
                    finalW,
                    finalH,
                    useMosaic,
                    activeSprites,
                    platformSettings);

                if (output.texture == null && (output.sprites == null || output.sprites.Length == 0))
                {
                    ctx.LogImportWarning($"Texture generation produced no output for '{filePath}'.");
                    return;
                }

                m_CurrentImportedTexture = output.texture;
                if (output.texture != null)
                {
                    m_ImportData.importedTextureWidth = output.texture.width;
                    m_ImportData.importedTextureHeight = output.texture.height;
                    output.texture.name = assetStem;
                }

                // Apply custom or auto-generated physics outlines
                ApplySpritePhysicsShapes(output.sprites, activeSprites);

                // Register sub-assets with exact deterministic identifiers
                UnityEngine.Object mainAsset = null;

                if (output.texture != null)
                {
                    string texId = string.IsNullOrEmpty(m_TextureAssetName) ? "Texture" : m_TextureAssetName;
                    ctx.AddObjectToAsset(texId, output.texture, output.thumbNail);
                    mainAsset = output.texture;
                }

                var spritesById = new Dictionary<GUID, Sprite>();
                if (output.sprites != null)
                {
                    var usedSpriteIds = new HashSet<string>(StringComparer.Ordinal);
                    for (int i = 0; i < output.sprites.Length; i++)
                    {
                        Sprite s = output.sprites[i];
                        if (s == null)
                            continue;
                        GUID sid = s.GetSpriteID();
                        if (!sid.Empty())
                            spritesById[sid] = s;

                        string baseId = !sid.Empty() ? sid.ToString() : $"{s.name}_{i}";
                        string uniqueId = baseId;
                        int suffix = 1;
                        while (!usedSpriteIds.Add(uniqueId))
                            uniqueId = $"{baseId}_{suffix++}";

                        ctx.AddObjectToAsset(uniqueId, s);
                    }
                }

#if ENABLE_2D_ANIMATION
                SpriteLibraryAsset spriteLibAsset = null;
                if (inCharacterMode)
                {
                    spriteLibAsset = CreateSpriteLibraryAssetIfPopulated(assetStem, spritesById);
                    if (spriteLibAsset != null)
                    {
                        string libId = string.IsNullOrEmpty(m_SpriteLibAssetName) ? "SpriteLibAsset" : m_SpriteLibAssetName;
                        ctx.AddObjectToAsset(libId, spriteLibAsset);
                    }
                }
#endif

                bool shouldProduceGameObject = m_CharacterMode && m_MosaicLayers && isSprite && spriteModeToUse == SpriteImportMode.Multiple;
                if (shouldProduceGameObject)
                {
                    GameObject prefab = BuildCharacterRigPrefab(
                        ctx,
                        assetStem,
                        docW,
                        docH,
                        finalW,
                        finalH,
                        output.texture,
                        spritesById,
                        importFlag
#if ENABLE_2D_ANIMATION
                        , spriteLibAsset
#endif
                    );
                    if (prefab != null)
                    {
                        string prefabId = string.IsNullOrEmpty(m_PrefabAssetName) ? "Prefab" : m_PrefabAssetName;
                        ctx.AddObjectToAsset(prefabId, prefab);
                        mainAsset = prefab;
                    }

#if ENABLE_2D_ANIMATION
                    RegisterOrDependOnSkeletonAsset(ctx, assetStem);
#endif
                }

                if (mainAsset != null)
                    ctx.SetMainObject(mainAsset);
            }
            finally
            {
                if (finalBuffer.IsCreated)
                    finalBuffer.Dispose();
                for (int i = 0; i < ownedTempBuffers.Count; i++)
                {
                    if (ownedTempBuffers[i].IsCreated)
                        ownedTempBuffers[i].Dispose();
                }
                doc?.Dispose();
                m_CurrentImportedTexture = null;
            }
        }

        private void ValidateLayerIds(List<BitmapLayer> layers, AssetImportContext ctx)
        {
            if (m_LayerMappingOption != ELayerMappingOption.UseLayerId || layers.Count == 0)
                return;

            var seen = new HashSet<int>(layers.Count);
            bool warned = false;
            for (int i = 0; i < layers.Count; i++)
            {
                var layer = layers[i];
                if (!seen.Add(layer.LayerID))
                {
                    if (!warned)
                    {
                        ctx.LogImportWarning($"Duplicate Photoshop layer IDs detected in '{ctx.assetPath}'. Synthesizing unique IDs.");
                        warned = true;
                    }
                    int synth = ComputeDeterministicLayerHash(layer.Name, i);
                    while (!seen.Add(synth))
                        synth++;
                    layer.LayerID = synth;
                }
            }
        }

        private static int ComputeDeterministicLayerHash(string name, int occurrence)
        {
            unchecked
            {
                uint hash = 2166136261u;
                if (!string.IsNullOrEmpty(name))
                {
                    for (int i = 0; i < name.Length; i++)
                        hash = (hash ^ name[i]) * 16777619u;
                }
                hash = (hash ^ (uint)(occurrence + 1)) * 16777619u;
                return (int)(hash & 0x7FFFFFFFu);
            }
        }

        private List<PSDLayer> PairLayersWithPrevious(
            List<BitmapLayer> docLayers,
            Dictionary<BitmapLayer, int> layerIndexMap,
            out bool[] importFlag,
            out bool[] flattenFlag,
            out PSDLayer[] matchedPrev)
        {
            int count = docLayers.Count;
            var result = new List<PSDLayer>(count);
            importFlag = new bool[count];
            flattenFlag = new bool[count];
            matchedPrev = new PSDLayer[count];

            // Build O(L) FIFO lookup queues for previous m_PsdLayers so duplicate keys pair strictly 1-to-1 in document order (9.1.3)
            Dictionary<string, Queue<PSDLayer>> prevByName = null;
            Dictionary<int, Queue<PSDLayer>> prevById = null;

            if (m_PsdLayers != null && m_PsdLayers.Count > 0)
            {
                if (m_LayerMappingOption == ELayerMappingOption.UseLayerId)
                {
                    prevById = new Dictionary<int, Queue<PSDLayer>>(m_PsdLayers.Count);
                    for (int i = 0; i < m_PsdLayers.Count; i++)
                    {
                        var pl = m_PsdLayers[i];
                        if (pl == null) continue;
                        if (!prevById.TryGetValue(pl.layerID, out var q))
                        {
                            q = new Queue<PSDLayer>(1);
                            prevById[pl.layerID] = q;
                        }
                        q.Enqueue(pl);
                    }
                }
                else
                {
                    var cmp = m_LayerMappingOption == ELayerMappingOption.UseLayerNameCaseSensitive
                        ? StringComparer.Ordinal
                        : StringComparer.OrdinalIgnoreCase;
                    prevByName = new Dictionary<string, Queue<PSDLayer>>(m_PsdLayers.Count, cmp);
                    for (int i = 0; i < m_PsdLayers.Count; i++)
                    {
                        var pl = m_PsdLayers[i];
                        if (pl == null) continue;
                        string key = pl.name ?? string.Empty;
                        if (!prevByName.TryGetValue(key, out var q))
                        {
                            q = new Queue<PSDLayer>(1);
                            prevByName[key] = q;
                        }
                        q.Enqueue(pl);
                    }
                }
            }

            // Build O(L) FIFO lookup queues for per-layer import settings overrides
            Dictionary<string, Queue<PSDLayerImportSetting>> settingByName = null;
            Dictionary<int, Queue<PSDLayerImportSetting>> settingById = null;
            if (m_PSDLayerImportSetting != null && m_PSDLayerImportSetting.Length > 0)
            {
                if (m_LayerMappingOption == ELayerMappingOption.UseLayerId)
                {
                    settingById = new Dictionary<int, Queue<PSDLayerImportSetting>>(m_PSDLayerImportSetting.Length);
                    for (int i = 0; i < m_PSDLayerImportSetting.Length; i++)
                    {
                        var st = m_PSDLayerImportSetting[i];
                        if (st == null) continue;
                        if (!settingById.TryGetValue(st.layerId, out var q))
                        {
                            q = new Queue<PSDLayerImportSetting>(1);
                            settingById[st.layerId] = q;
                        }
                        q.Enqueue(st);
                    }
                }
                else
                {
                    var cmp = m_LayerMappingOption == ELayerMappingOption.UseLayerNameCaseSensitive
                        ? StringComparer.Ordinal
                        : StringComparer.OrdinalIgnoreCase;
                    settingByName = new Dictionary<string, Queue<PSDLayerImportSetting>>(m_PSDLayerImportSetting.Length, cmp);
                    for (int i = 0; i < m_PSDLayerImportSetting.Length; i++)
                    {
                        var st = m_PSDLayerImportSetting[i];
                        if (st == null) continue;
                        string key = st.name ?? string.Empty;
                        if (!settingByName.TryGetValue(key, out var q))
                        {
                            q = new Queue<PSDLayerImportSetting>(1);
                            settingByName[key] = q;
                        }
                        q.Enqueue(st);
                    }
                }
            }

            for (int i = 0; i < count; i++)
            {
                BitmapLayer dl = docLayers[i];
                int parentIdx = (dl.ParentLayer != null && layerIndexMap.TryGetValue(dl.ParentLayer, out int pi)) ? pi : -1;

                PSDLayer prev = null;
                if (prevById != null && prevById.TryGetValue(dl.LayerID, out var qId) && qId.Count > 0)
                    prev = qId.Dequeue();
                else if (prevByName != null && prevByName.TryGetValue(dl.Name ?? string.Empty, out var qName) && qName.Count > 0)
                    prev = qName.Dequeue();

                PSDLayerImportSetting overrideSetting = null;
                if (settingById != null && settingById.TryGetValue(dl.LayerID, out var sqId) && sqId.Count > 0)
                    overrideSetting = sqId.Dequeue();
                else if (settingByName != null && settingByName.TryGetValue(dl.Name ?? string.Empty, out var sqName) && sqName.Count > 0)
                    overrideSetting = sqName.Dequeue();

                matchedPrev[i] = prev;

                bool effectivelyVisible = dl.Visible;
                if (effectivelyVisible && parentIdx >= 0)
                {
                    BitmapLayer anc = dl.ParentLayer;
                    while (anc != null)
                    {
                        if (!anc.Visible)
                        {
                            effectivelyVisible = false;
                            break;
                        }
                        anc = anc.ParentLayer;
                    }
                }

                bool doImport = overrideSetting != null
                    ? overrideSetting.importLayer
                    : (effectivelyVisible || m_ImportHiddenLayers);
                bool doFlatten = overrideSetting != null
                    ? overrideSetting.flatten
                    : (prev != null && prev.flatten);

                importFlag[i] = doImport;
                flattenFlag[i] = dl.IsGroup && doFlatten;

                var entry = new PSDLayer
                {
                    name = dl.Name ?? string.Empty,
                    spriteName = prev != null && !string.IsNullOrEmpty(prev.spriteName) ? prev.spriteName : (dl.IsGroup ? string.Empty : (dl.Name ?? string.Empty)),
                    isGroup = dl.IsGroup,
                    parentIndex = parentIdx,
                    spriteID = prev != null ? prev.spriteID : default,
                    layerID = dl.LayerID,
                    mosaicPosition = prev != null ? prev.mosaicPosition : Vector2Int.zero,
                    flatten = doFlatten,
                    isImported = false,
                    isVisible = dl.Visible
                };
                result.Add(entry);
            }

            return result;
        }

        private static bool AreAncestorsImported(
            List<BitmapLayer> layers,
            Dictionary<BitmapLayer, int> indexMap,
            int index,
            bool[] importFlag)
        {
            BitmapLayer anc = layers[index].ParentLayer;
            while (anc != null)
            {
                if (indexMap.TryGetValue(anc, out int ancIdx) && !importFlag[ancIdx])
                    return false;
                anc = anc.ParentLayer;
            }
            return true;
        }

        private static bool TryFlattenGroup(
            List<BitmapLayer> layers,
            Dictionary<BitmapLayer, int> indexMap,
            int groupIndex,
            bool[] importFlag,
            bool[] consumedByGroup,
            int docW,
            int docH,
            out NativeArray<Color32> outBuffer,
            out RectInt outRect)
        {
            outBuffer = default;
            outRect = default;

            BitmapLayer group = layers[groupIndex];
            var members = new List<int>();
            int minX = int.MaxValue, minY = int.MaxValue;
            int maxX = int.MinValue, maxY = int.MinValue;
            var canvas = new RectInt(0, 0, docW, docH);

            for (int i = groupIndex + 1; i < layers.Count; i++)
            {
                if (!IsDescendantOf(layers[i], group))
                    break;

                consumedByGroup[i] = true;
                if (layers[i].IsGroup || !importFlag[i])
                    continue;
                if (!AreAncestorsImported(layers, indexMap, i, importFlag))
                    continue;
                if (layers[i].Surface == null || !layers[i].Surface.IsCreated)
                    continue;

                RectInt clipped = IntersectRect(layers[i].UnityDocumentRect, canvas);
                if (clipped.width <= 0 || clipped.height <= 0)
                    continue;

                members.Add(i);
                if (clipped.xMin < minX) minX = clipped.xMin;
                if (clipped.yMin < minY) minY = clipped.yMin;
                if (clipped.xMax > maxX) maxX = clipped.xMax;
                if (clipped.yMax > maxY) maxY = clipped.yMax;
            }

            if (members.Count == 0 || maxX <= minX || maxY <= minY)
                return false;

            outRect = new RectInt(minX, minY, maxX - minX, maxY - minY);
            outBuffer = new NativeArray<Color32>(checked(outRect.width * outRect.height), Allocator.Persistent, NativeArrayOptions.ClearMemory);

            // Composite back-to-front (highest index = bottommost layer in PSD)
            for (int m = members.Count - 1; m >= 0; m--)
            {
                BitmapLayer srcLayer = layers[members[m]];
                AlphaOverComposite(
                    outBuffer,
                    outRect.x,
                    outRect.y,
                    outRect.width,
                    outRect.height,
                    srcLayer.Surface.color,
                    srcLayer.UnityDocumentRect,
                    srcLayer.BlendMode);
            }

            return true;
        }

        private static bool IsDescendantOf(BitmapLayer candidate, BitmapLayer ancestor)
        {
            BitmapLayer cur = candidate.ParentLayer;
            while (cur != null)
            {
                if (ReferenceEquals(cur, ancestor))
                    return true;
                cur = cur.ParentLayer;
            }
            return false;
        }

        private static void CompositeDocumentFlattened(
            List<BitmapLayer> layers,
            Dictionary<BitmapLayer, int> indexMap,
            bool[] importFlag,
            NativeArray<Color32> dstCanvas,
            int docW,
            int docH)
        {
            // Composite back-to-front (highest index to lowest index)
            for (int i = layers.Count - 1; i >= 0; i--)
            {
                BitmapLayer layer = layers[i];
                if (layer.IsGroup || !importFlag[i])
                    continue;
                if (!AreAncestorsImported(layers, indexMap, i, importFlag))
                    continue;
                if (layer.Surface == null || !layer.Surface.IsCreated)
                    continue;

                AlphaOverComposite(
                    dstCanvas,
                    0,
                    0,
                    docW,
                    docH,
                    layer.Surface.color,
                    layer.UnityDocumentRect,
                    layer.BlendMode);
            }
        }

        private static unsafe void AlphaOverComposite(
            NativeArray<Color32> dstBuffer,
            int dstOriginX,
            int dstOriginY,
            int dstW,
            int dstH,
            NativeArray<Color32> srcBuffer,
            RectInt srcRect,
            LayerBlendMode blendMode)
        {
            int x0 = Math.Max(dstOriginX, srcRect.x);
            int y0 = Math.Max(dstOriginY, srcRect.y);
            int x1 = Math.Min(dstOriginX + dstW, srcRect.xMax);
            int y1 = Math.Min(dstOriginY + dstH, srcRect.yMax);
            if (x1 <= x0 || y1 <= y0)
                return;

            Color32* dstBase = (Color32*)NativeArrayUnsafeUtility.GetUnsafePtr(dstBuffer);
            Color32* srcBase = (Color32*)NativeArrayUnsafeUtility.GetUnsafeReadOnlyPtr(srcBuffer);
            int srcW = srcRect.width;

            const float inv255 = 1f / 255f;

            for (int y = y0; y < y1; y++)
            {
                int sy = y - srcRect.y;
                int dy = y - dstOriginY;
                Color32* srcRow = srcBase + sy * srcW + (x0 - srcRect.x);
                Color32* dstRow = dstBase + dy * dstW + (x0 - dstOriginX);
                int count = x1 - x0;

                for (int x = 0; x < count; x++)
                {
                    Color32 src = srcRow[x];
                    if (src.a == 0)
                        continue;

                    Color32 dst = dstRow[x];
                    if (dst.a == 0)
                    {
                        dstRow[x] = src;
                        continue;
                    }

                    if (src.a == 255 && blendMode == LayerBlendMode.Normal)
                    {
                        dstRow[x] = src;
                        continue;
                    }

                    float sr = src.r * inv255;
                    float sg = src.g * inv255;
                    float sb = src.b * inv255;
                    float sa = src.a * inv255;

                    float dr = dst.r * inv255;
                    float dg = dst.g * inv255;
                    float db = dst.b * inv255;
                    float da = dst.a * inv255;

                    float br = sr, bg = sg, bb = sb;
                    if (blendMode != LayerBlendMode.Normal)
                        ApplyBlendMode(blendMode, dr, dg, db, sr, sg, sb, out br, out bg, out bb);

                    // Straight-alpha Porter-Duff Source-Over
                    float destAlpha = da * (1f - sa);
                    float outA = sa + destAlpha;
                    if (outA <= 0f)
                    {
                        dstRow[x] = new Color32(0, 0, 0, 0);
                    }
                    else
                    {
                        float invOutA = 1f / outA;
                        float cSrc = sa * (1f - da);
                        float cBoth = sa * da;
                        float or = ((sr * cSrc + br * cBoth) + dr * destAlpha) * invOutA;
                        float og = ((sg * cSrc + bg * cBoth) + dg * destAlpha) * invOutA;
                        float ob = ((sb * cSrc + bb * cBoth) + db * destAlpha) * invOutA;
                        dstRow[x] = new Color32(
                            FloatToByte(or),
                            FloatToByte(og),
                            FloatToByte(ob),
                            FloatToByte(outA));
                    }
                }
            }
        }

        private static void ApplyBlendMode(
            LayerBlendMode mode,
            float dr, float dg, float db,
            float sr, float sg, float sb,
            out float br, out float bg, out float bb)
        {
            switch (mode)
            {
                case LayerBlendMode.Multiply:
                    br = dr * sr; bg = dg * sg; bb = db * sb;
                    break;
                case LayerBlendMode.Screen:
                    br = 1f - (1f - dr) * (1f - sr);
                    bg = 1f - (1f - dg) * (1f - sg);
                    bb = 1f - (1f - db) * (1f - sb);
                    break;
                case LayerBlendMode.Darken:
                    br = dr < sr ? dr : sr;
                    bg = dg < sg ? dg : sg;
                    bb = db < sb ? db : sb;
                    break;
                case LayerBlendMode.Lighten:
                    br = dr > sr ? dr : sr;
                    bg = dg > sg ? dg : sg;
                    bb = db > sb ? db : sb;
                    break;
                case LayerBlendMode.Overlay:
                    br = dr < 0.5f ? 2f * dr * sr : 1f - 2f * (1f - dr) * (1f - sr);
                    bg = dg < 0.5f ? 2f * dg * sg : 1f - 2f * (1f - dg) * (1f - sg);
                    bb = db < 0.5f ? 2f * db * sb : 1f - 2f * (1f - db) * (1f - sb);
                    break;
                case LayerBlendMode.ColorDodge:
                    br = dr <= 0f ? 0f : (sr >= 1f ? 1f : Math.Min(1f, dr / (1f - sr)));
                    bg = dg <= 0f ? 0f : (sg >= 1f ? 1f : Math.Min(1f, dg / (1f - sg)));
                    bb = db <= 0f ? 0f : (sb >= 1f ? 1f : Math.Min(1f, db / (1f - sb)));
                    break;
                case LayerBlendMode.ColorBurn:
                    br = dr >= 1f ? 1f : (sr <= 0f ? 0f : 1f - Math.Min(1f, (1f - dr) / sr));
                    bg = dg >= 1f ? 1f : (sg <= 0f ? 0f : 1f - Math.Min(1f, (1f - dg) / sg));
                    bb = db >= 1f ? 1f : (sb <= 0f ? 0f : 1f - Math.Min(1f, (1f - db) / sb));
                    break;
                case LayerBlendMode.HardLight:
                    br = sr < 0.5f ? 2f * dr * sr : 1f - 2f * (1f - dr) * (1f - sr);
                    bg = sg < 0.5f ? 2f * dg * sg : 1f - 2f * (1f - dg) * (1f - sg);
                    bb = sb < 0.5f ? 2f * db * sb : 1f - 2f * (1f - db) * (1f - sb);
                    break;
                case LayerBlendMode.SoftLight:
                    br = SoftLightChannel(dr, sr);
                    bg = SoftLightChannel(dg, sg);
                    bb = SoftLightChannel(db, sb);
                    break;
                case LayerBlendMode.Difference:
                    br = MathF.Abs(dr - sr);
                    bg = MathF.Abs(dg - sg);
                    bb = MathF.Abs(db - sb);
                    break;
                case LayerBlendMode.Exclusion:
                    br = dr + sr - 2f * dr * sr;
                    bg = dg + sg - 2f * dg * sg;
                    bb = db + sb - 2f * db * sb;
                    break;
                default:
                    br = sr; bg = sg; bb = sb;
                    break;
            }
        }

        private static float SoftLightChannel(float d, float s)
        {
            if (s <= 0.5f)
                return d - (1f - 2f * s) * d * (1f - d);
            float g = d <= 0.25f ? ((16f * d - 12f) * d + 4f) * d : MathF.Sqrt(d);
            return d + (2f * s - 1f) * (g - d);
        }

        private static byte FloatToByte(float v)
        {
            int iv = (int)(v * 255f + 0.5f);
            return iv <= 0 ? (byte)0 : iv >= 255 ? (byte)255 : (byte)iv;
        }

        private static RectInt IntersectRect(RectInt a, RectInt b)
        {
            int x0 = Math.Max(a.xMin, b.xMin);
            int y0 = Math.Max(a.yMin, b.yMin);
            int x1 = Math.Min(a.xMax, b.xMax);
            int y1 = Math.Min(a.yMax, b.yMax);
            if (x1 <= x0 || y1 <= y0)
                return new RectInt(0, 0, 0, 0);
            return new RectInt(x0, y0, x1 - x0, y1 - y0);
        }

        private static unsafe NativeArray<Color32> CropSurface(NativeArray<Color32> src, RectInt srcRect, RectInt clipped)
        {
            var dst = new NativeArray<Color32>(checked(clipped.width * clipped.height), Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            Color32* srcBase = (Color32*)NativeArrayUnsafeUtility.GetUnsafeReadOnlyPtr(src);
            Color32* dstBase = (Color32*)NativeArrayUnsafeUtility.GetUnsafePtr(dst);
            int offsetX = clipped.x - srcRect.x;
            int offsetY = clipped.y - srcRect.y;
            long rowBytes = (long)clipped.width * sizeof(Color32);

            for (int y = 0; y < clipped.height; y++)
            {
                Color32* sRow = srcBase + (offsetY + y) * srcRect.width + offsetX;
                Color32* dRow = dstBase + y * clipped.width;
                UnsafeUtility.MemCpy(dRow, sRow, rowBytes);
            }
            return dst;
        }

        private static unsafe bool PrepareMosaicLayer(NativeArray<Color32> buffer)
        {
            if (!buffer.IsCreated || buffer.Length == 0)
                return false;
            // Extract onto transparent black just as for a flattened group. Hidden RGB
            // from the source must not bleed into neighboring sprites through atlas mips.
            Color32* ptr = (Color32*)NativeArrayUnsafeUtility.GetUnsafePtr(buffer);
            bool visible = false;
            int len = buffer.Length;
            for (int i = 0; i < len; i++)
            {
                if (ptr[i].a == 0)
                    ptr[i] = default;
                else
                    visible = true;
            }
            return visible;
        }

        private static void PopulateImportDataLayers(PSDImportData importData, List<BitmapLayer> docLayers, List<PSDLayer> paired)
        {
            var arr = new PSDLayerData[docLayers.Count];
            for (int i = 0; i < docLayers.Count; i++)
            {
                arr[i] = new PSDLayerData
                {
                    name = paired[i].name,
                    parentIndex = paired[i].parentIndex,
                    layerID = paired[i].layerID,
                    isVisible = paired[i].isVisible,
                    isGroup = paired[i].isGroup,
                    isImported = paired[i].isImported,
                    layerSizeOnFile = new Vector2Int(docLayers[i].DocumentRect.Width, docLayers[i].DocumentRect.Height)
                };
            }
            importData.psdLayerData = arr;
        }

        private void SyncMosaicSpriteMetaData(
            string assetPath,
            List<PSDLayer> pairedLayers,
            PSDLayer[] matchedPrev,
            List<int> extractedIndices,
            List<RectInt> extractedUnityRects,
            RectInt[] packedRects,
            Vector2Int[] uvTransforms,
            int packedW,
            int packedH)
        {
            var prevSpritesById = new Dictionary<GUID, SpriteMetaData>(m_LayeredSpriteImportData.Count);
            for (int i = 0; i < m_LayeredSpriteImportData.Count; i++)
            {
                var sm = m_LayeredSpriteImportData[i];
                if (sm != null && !sm.spriteID.Empty())
                    prevSpritesById[sm.spriteID] = sm;
            }

            // Track which SpriteIDs belonged to previous PSD layers so we can distinguish
            // removed/hidden layers (which must be purged) from user-created manual SpriteRects
            // sliced in the Sprite Editor on top of the mosaic texture (which must be preserved
            // unless Automatic Reslice is enabled).
            var prevPsdLayerSpriteIds = new HashSet<GUID>();
            if (m_PsdLayers != null)
            {
                for (int i = 0; i < m_PsdLayers.Count; i++)
                {
                    var pl = m_PsdLayers[i];
                    if (pl != null && !pl.spriteID.Empty())
                        prevPsdLayerSpriteIds.Add(pl.spriteID);
                }
            }

            var updated = new List<SpriteMetaData>(Math.Max(extractedIndices.Count, m_LayeredSpriteImportData.Count));
            var emittedSpriteIds = new HashSet<GUID>();
            var usedNames = m_KeepDupilcateSpriteName ? null : new HashSet<string>(StringComparer.Ordinal);
            var oldLayerCells = new List<(Rect OldCell, Vector2 Delta)>(extractedIndices.Count);

            for (int k = 0; k < extractedIndices.Count; k++)
            {
                int layerIdx = extractedIndices[k];
                PSDLayer layer = pairedLayers[layerIdx];
                PSDLayer prevLayer = matchedPrev[layerIdx];
                RectInt packedRect = packedRects[k];
                Vector2Int uvTransform = uvTransforms[k];
                RectInt unityRect = extractedUnityRects[k];

                if (prevLayer != null)
                {
                    Vector2Int oldPos = prevLayer.mosaicPosition;
                    Vector2 cellDelta = new Vector2(packedRect.x - oldPos.x, packedRect.y - oldPos.y);
                    oldLayerCells.Add((new Rect(oldPos.x, oldPos.y, packedRect.width, packedRect.height), cellDelta));
                }

                GUID spriteId = !layer.spriteID.Empty()
                    ? layer.spriteID
                    : ComputeDeterministicGuid(assetPath, layer.name, layer.layerID, k);
                layer.spriteID = spriteId;

                SpriteMetaData meta;
                if (prevSpritesById.TryGetValue(spriteId, out var existing))
                {
                    meta = existing;
                    if (string.IsNullOrEmpty(meta.name))
                        meta.name = layer.name;
                    if (meta.alignment != SpriteAlignment.Custom)
                        meta.pivot = GetSpritePivotForAlignment(meta.alignment, meta.pivot);

                    Vector2Int oldMosaicPos = prevLayer != null ? prevLayer.mosaicPosition : Vector2Int.zero;
                    Vector2Int newMosaicPos = packedRect.position;

                    if (m_ResliceFromLayer || m_SpriteSizeExpandChanged || meta.rect.width <= 0f || meta.rect.height <= 0f)
                    {
                        meta.rect = new Rect(packedRect.x, packedRect.y, packedRect.width, packedRect.height);
                    }
                    else
                    {
                        Vector2 delta = new Vector2(newMosaicPos.x - oldMosaicPos.x, newMosaicPos.y - oldMosaicPos.y);
                        Rect shifted = new Rect(meta.rect.x + delta.x, meta.rect.y + delta.y, meta.rect.width, meta.rect.height);
                        meta.rect = ClampRectToBounds(shifted, packedW, packedH, packedRect);
                    }
                }
                else
                {
                    var alignment = (SpriteAlignment)m_TextureImporterSettings.spriteAlignment;
                    meta = new SpriteMetaData
                    {
                        name = layer.name,
                        spriteID = spriteId,
                        rect = new Rect(packedRect.x, packedRect.y, packedRect.width, packedRect.height),
                        alignment = alignment,
                        pivot = GetSpritePivotForAlignment(alignment, m_TextureImporterSettings.spritePivot),
                        border = m_TextureImporterSettings.spriteBorder
                    };
                }

                if (!m_KeepDupilcateSpriteName && usedNames != null)
                {
                    string baseName = meta.name ?? string.Empty;
                    string candidate = baseName;
                    int dupIdx = 1;
                    while (!usedNames.Add(candidate))
                        candidate = $"{baseName}_{dupIdx++}";
                    meta.name = candidate;
                }

                layer.spriteName = meta.name;
                layer.mosaicPosition = packedRect.position;
                meta.uvTransform = uvTransform;
                meta.spritePosition = new Vector2(unityRect.x, unityRect.y) + (meta.rect.position - (Vector2)uvTransform);
                updated.Add(meta);
                emittedSpriteIds.Add(spriteId);
            }

            // Preserve user-created manual SpriteRects (not owned by any previous PSDLayer) unless
            // Automatic Reslice is enabled, shifting each manual rect by the mosaic movement delta
            // of the layer cell it overlapped so it tracks its source pixels across atlas repacks.
            if (!m_ResliceFromLayer && m_LayeredSpriteImportData != null)
            {
                for (int i = 0; i < m_LayeredSpriteImportData.Count; i++)
                {
                    var sm = m_LayeredSpriteImportData[i];
                    if (sm == null || sm.spriteID.Empty())
                        continue;
                    if (emittedSpriteIds.Contains(sm.spriteID))
                        continue;
                    if (prevPsdLayerSpriteIds.Contains(sm.spriteID))
                        continue;
                    if (sm.rect.width <= 0f || sm.rect.height <= 0f)
                        continue;

                    Vector2 bestDelta = Vector2.zero;
                    float bestOverlap = 0f;
                    for (int c = 0; c < oldLayerCells.Count; c++)
                    {
                        float area = RectOverlapArea(sm.rect, oldLayerCells[c].OldCell);
                        if (area > bestOverlap)
                        {
                            bestOverlap = area;
                            bestDelta = oldLayerCells[c].Delta;
                        }
                    }

                    Rect shifted = new Rect(
                        sm.rect.x + bestDelta.x,
                        sm.rect.y + bestDelta.y,
                        sm.rect.width,
                        sm.rect.height);
                    RectInt fallbackRect = new RectInt(0, 0, Math.Min((int)Mathf.Max(1f, sm.rect.width), Math.Max(1, packedW)), Math.Min((int)Mathf.Max(1f, sm.rect.height), Math.Max(1, packedH)));
                    sm.rect = ClampRectToBounds(shifted, packedW, packedH, fallbackRect);
                    sm.uvTransform = new Vector2Int(Mathf.RoundToInt(sm.rect.x), Mathf.RoundToInt(sm.rect.y));
                    if (sm.alignment != SpriteAlignment.Custom)
                        sm.pivot = GetSpritePivotForAlignment(sm.alignment, sm.pivot);

                    if (!m_KeepDupilcateSpriteName && usedNames != null)
                    {
                        string baseName = sm.name ?? string.Empty;
                        string candidate = baseName;
                        int dupIdx = 1;
                        while (!usedNames.Add(candidate))
                            candidate = $"{baseName}_{dupIdx++}";
                        sm.name = candidate;
                    }

                    updated.Add(sm);
                    emittedSpriteIds.Add(sm.spriteID);
                }
            }

            m_LayeredSpriteImportData = updated;
        }

        private static float RectOverlapArea(Rect a, Rect b)
        {
            float x0 = Math.Max(a.xMin, b.xMin);
            float y0 = Math.Max(a.yMin, b.yMin);
            float x1 = Math.Min(a.xMax, b.xMax);
            float y1 = Math.Min(a.yMax, b.yMax);
            if (x1 <= x0 || y1 <= y0)
                return 0f;
            return (x1 - x0) * (y1 - y0);
        }

        private static Rect ClampRectToBounds(Rect r, int texW, int texH, RectInt fallback)
        {
            if (texW <= 0 || texH <= 0)
                return new Rect(fallback.x, fallback.y, fallback.width, fallback.height);
            float xMin = Mathf.Clamp(r.xMin, 0f, texW);
            float yMin = Mathf.Clamp(r.yMin, 0f, texH);
            float xMax = Mathf.Clamp(r.xMax, 0f, texW);
            float yMax = Mathf.Clamp(r.yMax, 0f, texH);
            float w = xMax - xMin;
            float h = yMax - yMin;
            if (w <= 0f || h <= 0f)
                return new Rect(fallback.x, fallback.y, fallback.width, fallback.height);
            return new Rect(xMin, yMin, w, h);
        }

        private TextureGenerationOutput GenerateTextureAndSprites(
            string filePath,
            NativeArray<Color32> buffer,
            int width,
            int height,
            bool useMosaic,
            List<SpriteMetaData> sprites,
            TextureImporterPlatformSettings platformSettings)
        {
            var tis = m_TextureImporterSettings;
            var texSettings = tis.ExtractTextureSettings();
            texSettings.assetPath = filePath;
            texSettings.enablePostProcessor = true;
            texSettings.containsAlpha = true;
            texSettings.hdr = false;
            texSettings.secondaryTextures = m_SecondarySpriteTextures;
            if (useMosaic)
                texSettings.npotScale = TextureImporterNPOTScale.None;

            var alphaSettings = tis.ExtractTextureAlphaSettings();
            var mipSettings = tis.ExtractTextureMipmapSettings();
            var wrapSettings = tis.ExtractTextureWrapSettings();

            switch (tis.textureType)
            {
                case TextureImporterType.Sprite:
                {
                    var spriteSettings = tis.ExtractTextureSpriteSettings();
                    spriteSettings.packingTag = m_SpritePackingTag ?? string.Empty;
                    spriteSettings.qualifyForPacking = !string.IsNullOrEmpty(m_SpritePackingTag);
                    if (sprites != null && sprites.Count > 0)
                    {
                        var importArr = new SpriteImportData[sprites.Count];
                        for (int i = 0; i < sprites.Count; i++)
                        {
                            var sm = sprites[i];
                            List<Vector2[]> outlines = null;
                            if (sm.spriteOutline != null && sm.spriteOutline.Count > 0)
                            {
                                outlines = new List<Vector2[]>(sm.spriteOutline.Count);
                                for (int o = 0; o < sm.spriteOutline.Count; o++)
                                {
                                    if (sm.spriteOutline[o]?.outline != null)
                                        outlines.Add(sm.spriteOutline[o].outline);
                                }
                            }
                            importArr[i] = new SpriteImportData
                            {
                                name = sm.name ?? string.Empty,
                                rect = sm.rect,
                                alignment = sm.alignment,
                                pivot = GetSpritePivotForAlignment(sm.alignment, sm.pivot),
                                border = sm.border,
                                outline = outlines,
                                tessellationDetail = sm.tessellationDetail,
                                spriteID = sm.spriteID.Empty() ? string.Empty : sm.spriteID.ToString()
                            };
                        }
                        spriteSettings.spriteSheetData = importArr;
                    }
                    return TextureGeneratorHelper.GenerateTextureSprite(
                        buffer, width, height, texSettings, platformSettings, spriteSettings, alphaSettings, mipSettings, wrapSettings);
                }
                case TextureImporterType.NormalMap:
                    return TextureGeneratorHelper.GenerateNormalMap(
                        buffer, width, height, texSettings, platformSettings, tis.ExtractTextureNormalSettings(), mipSettings, tis.ExtractTextureCubemapSettings(), wrapSettings);
                case TextureImporterType.GUI:
                    return TextureGeneratorHelper.GenerateTextureGUI(
                        buffer, width, height, texSettings, platformSettings, alphaSettings, mipSettings, wrapSettings);
                case TextureImporterType.Cursor:
                    return TextureGeneratorHelper.GenerateTextureCursor(
                        buffer, width, height, texSettings, platformSettings, alphaSettings, mipSettings, wrapSettings);
                case TextureImporterType.Cookie:
                    return TextureGeneratorHelper.GenerateCookie(
                        buffer, width, height, texSettings, platformSettings, alphaSettings, mipSettings, tis.ExtractTextureCubemapSettings(), wrapSettings);
                case TextureImporterType.Lightmap:
                    return TextureGeneratorHelper.GenerateLightmap(
                        buffer, width, height, texSettings, platformSettings, mipSettings, wrapSettings);
                case TextureImporterType.SingleChannel:
                    return TextureGeneratorHelper.GenerateTextureSingleChannel(
                        buffer, width, height, texSettings, platformSettings, alphaSettings, mipSettings, tis.ExtractTextureCubemapSettings(), wrapSettings);
                default:
                    return TextureGeneratorHelper.GenerateTextureDefault(
                        buffer, width, height, texSettings, platformSettings, alphaSettings, mipSettings, tis.ExtractTextureCubemapSettings(), wrapSettings);
            }
        }

        private void ApplySpritePhysicsShapes(Sprite[] sprites, List<SpriteMetaData> metaList)
        {
            if (sprites == null || sprites.Length == 0 || metaList == null)
                return;

            var byId = new Dictionary<GUID, SpriteMetaData>(metaList.Count);
            for (int i = 0; i < metaList.Count; i++)
            {
                if (metaList[i] != null && !metaList[i].spriteID.Empty())
                    byId[metaList[i].spriteID] = metaList[i];
            }

            for (int i = 0; i < sprites.Length; i++)
            {
                Sprite s = sprites[i];
                if (s == null)
                    continue;

                if (byId.TryGetValue(s.GetSpriteID(), out var meta) &&
                    meta.spritePhysicsOutline != null && meta.spritePhysicsOutline.Count > 0)
                {
                    var paths = new List<Vector2[]>(meta.spritePhysicsOutline.Count);
                    for (int p = 0; p < meta.spritePhysicsOutline.Count; p++)
                    {
                        if (meta.spritePhysicsOutline[p]?.outline != null && meta.spritePhysicsOutline[p].outline.Length >= 3)
                            paths.Add(meta.spritePhysicsOutline[p].outline);
                    }
                    if (paths.Count > 0)
                        s.OverridePhysicsShape(paths);
                }
                else if (m_GeneratePhysicsShape)
                {
                    InternalEditorBridge.GenerateOutlineFromSprite(s, 0.25f, 200, true, out Vector2[][] paths);
                    if (paths != null && paths.Length > 0)
                        s.OverridePhysicsShape(paths);
                }
            }
        }

#if ENABLE_2D_ANIMATION
        private static int BoneParentIndex(SpriteBone[] bones, int index)
        {
            int parent = bones[index].parentId;
            return parent >= 0 && parent < bones.Length && parent != index ? parent : -1;
        }

        // A bone can precede its parent in the document. Walk each new chain once,
        // reversing it into parent-first order before we allocate any prefab objects.
        private static int[] GetBoneParentingOrder(SpriteBone[] bones)
        {
            if (bones == null || bones.Length == 0)
                return Array.Empty<int>();

            var order = new int[bones.Length];
            var visited = new int[bones.Length];
            int count = 0;
            for (int b = 0; b < bones.Length; b++)
            {
                if (visited[b] != 0)
                    continue;

                int first = count;
                int chainId = b + 1;
                int index = b;
                while (index >= 0 && visited[index] == 0)
                {
                    visited[index] = chainId;
                    order[count++] = index;
                    index = BoneParentIndex(bones, index);
                }
                if (index >= 0 && visited[index] == chainId)
                    throw new InvalidDataException($"Cyclic character bone hierarchy at bone {index}.");
                if (count - first > 1)
                    Array.Reverse(order, first, count - first);
            }
            return order;
        }
#endif

        private GameObject BuildCharacterRigPrefab(
            AssetImportContext ctx,
            string assetStem,
            int docW,
            int docH,
            int actualTexW,
            int actualTexH,
            Texture2D importedTex,
            Dictionary<GUID, Sprite> spritesById,
            bool[] importFlag
#if ENABLE_2D_ANIMATION
            , SpriteLibraryAsset spriteLibAsset
#endif
        )
        {
#if ENABLE_2D_ANIMATION
            CharacterData charData = BuildSyncedCharacterData();
            SkeletonAsset sharedSkel = ResolveMainSkeletonAsset();
            SpriteBone[] bones = sharedSkel != null ? sharedSkel.GetSpriteBones() : charData.bones;
            int[] boneOrder = GetBoneParentingOrder(bones);
#endif
            string rootName = (string.IsNullOrEmpty(m_TextureAssetName) ? "root" : m_TextureAssetName) + "_GO";
            var root = new GameObject(rootName);

            float ppu = m_TextureImporterSettings.spritePixelsPerUnit > 0f ? m_TextureImporterSettings.spritePixelsPerUnit : 100f;
            float defScale = 1f;
            if (importedTex != null && actualTexW > 0 && actualTexH > 0)
                defScale = Mathf.Min((float)importedTex.width / actualTexW, (float)importedTex.height / actualTexH);

            Vector2 docPivotOffset = GetPivotPoint(new Rect(0f, 0f, docW / ppu, docH / ppu), m_DocumentAlignment, m_DocumentPivot);

            var metaById = new Dictionary<GUID, SpriteMetaData>(m_LayeredSpriteImportData.Count);
            for (int i = 0; i < m_LayeredSpriteImportData.Count; i++)
            {
                var sm = m_LayeredSpriteImportData[i];
                if (sm != null && !sm.spriteID.Empty())
                    metaById[sm.spriteID] = sm;
            }

            // Track prefab-wide unique GameObject names (groups, sprites, bones) so colliding names
            // (e.g., a bone sharing a name with a sprite layer or another bone) receive deterministic
            // _1, _2, ... suffixes matching Unity's prefab hierarchy and FileID conventions.
            var usedGoNames = new HashSet<string>(StringComparer.Ordinal);

            // Build group hierarchy GameObjects if m_GenerateGOHierarchy is enabled
            var groupObjects = new Dictionary<int, Transform>();
            if (m_GenerateGOHierarchy && m_PsdLayers != null)
            {
                for (int i = 0; i < m_PsdLayers.Count; i++)
                {
                    var layer = m_PsdLayers[i];
                    if (layer == null || !layer.isGroup || layer.flatten)
                        continue;
                    if (importFlag != null && i < importFlag.Length && !importFlag[i])
                        continue;
                    if (layer.parentIndex >= 0 && !groupObjects.ContainsKey(layer.parentIndex))
                        continue;

                    string uniqueGroupName = GetUniqueGoName(string.IsNullOrEmpty(layer.name) ? $"Group_{i}" : layer.name, usedGoNames);
                    var groupGo = new GameObject(uniqueGroupName);
                    Transform parentTr = (layer.parentIndex >= 0 && groupObjects.TryGetValue(layer.parentIndex, out var pg))
                        ? pg
                        : root.transform;
                    groupGo.transform.SetParent(parentTr, false);
                    groupObjects[i] = groupGo.transform;
                }
            }

            // Create sprite renderer child GameObjects.
            // When a SpriteLibraryAsset is generated from m_SpriteCategoryList, all sprite labels
            // belonging to a category share a single GameObject named after the category (initialized
            // with the category's first imported label and driven by a SpriteResolver), matching
            // Unity's 2D Animation Sprite Swap rig contract and preserving deterministic prefab FileIDs.
            var spriteGoById = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);
            int totalLayers = m_PsdLayers != null ? m_PsdLayers.Count : 0;

#if ENABLE_2D_ANIMATION
            Dictionary<string, (int CatIndex, string CategoryName, string PrimaryLabelName, bool IsPrimary)> spriteIdToCategory = null;
            bool[] categoryCreated = null;
            List<(GameObject Go, string CategoryName, string LabelName)> categoryResolvers = null;

            if (spriteLibAsset != null && m_SpriteCategoryList.categories != null && m_SpriteCategoryList.categories.Count > 0)
            {
                var importedLayerIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < totalLayers; i++)
                {
                    var layer = m_PsdLayers[i];
                    if (layer != null && layer.isImported && !layer.spriteID.Empty() &&
                        spritesById.ContainsKey(layer.spriteID) && metaById.ContainsKey(layer.spriteID))
                    {
                        importedLayerIds.Add(layer.spriteID.ToString());
                    }
                }

                int catCount = m_SpriteCategoryList.categories.Count;
                spriteIdToCategory = new Dictionary<string, (int, string, string, bool)>(importedLayerIds.Count, StringComparer.OrdinalIgnoreCase);
                categoryCreated = new bool[catCount];
                categoryResolvers = new List<(GameObject, string, string)>(catCount);

                for (int c = 0; c < catCount; c++)
                {
                    var cat = m_SpriteCategoryList.categories[c];
                    if (string.IsNullOrEmpty(cat.name) || cat.labels == null || cat.labels.Count == 0)
                        continue;

                    string primarySpriteId = null;
                    string primaryLabelName = null;
                    for (int l = 0; l < cat.labels.Count; l++)
                    {
                        var lbl = cat.labels[l];
                        if (string.IsNullOrEmpty(lbl.name) || string.IsNullOrEmpty(lbl.spriteId))
                            continue;
                        if (importedLayerIds.Contains(lbl.spriteId) && !spriteIdToCategory.ContainsKey(lbl.spriteId))
                        {
                            primarySpriteId = lbl.spriteId;
                            primaryLabelName = lbl.name;
                            break;
                        }
                    }

                    if (primarySpriteId == null)
                        continue;

                    for (int l = 0; l < cat.labels.Count; l++)
                    {
                        var lbl = cat.labels[l];
                        if (string.IsNullOrEmpty(lbl.name) || string.IsNullOrEmpty(lbl.spriteId))
                            continue;
                        if (!importedLayerIds.Contains(lbl.spriteId) || spriteIdToCategory.ContainsKey(lbl.spriteId))
                            continue;
                        bool isPrimary = string.Equals(lbl.spriteId, primarySpriteId, StringComparison.OrdinalIgnoreCase);
                        spriteIdToCategory[lbl.spriteId] = (c, cat.name, primaryLabelName, isPrimary);
                    }
                }
            }
#endif

            for (int i = 0; i < totalLayers; i++)
            {
                var layer = m_PsdLayers[i];
                if (layer == null || !layer.isImported || layer.spriteID.Empty())
                    continue;
                if (!spritesById.TryGetValue(layer.spriteID, out Sprite sprite) || sprite == null)
                    continue;
                if (!metaById.TryGetValue(layer.spriteID, out SpriteMetaData meta))
                    continue;

                string sidStr = layer.spriteID.ToString();
                string goName = sprite.name;

#if ENABLE_2D_ANIMATION
                bool isCategoryGo = false;
                string catNameForGo = null;
                string labelNameForGo = null;
                if (spriteIdToCategory != null && spriteIdToCategory.TryGetValue(sidStr, out var catInfo))
                {
                    if (!catInfo.IsPrimary || categoryCreated[catInfo.CatIndex])
                        continue;
                    categoryCreated[catInfo.CatIndex] = true;
                    goName = catInfo.CategoryName;
                    isCategoryGo = true;
                    catNameForGo = catInfo.CategoryName;
                    labelNameForGo = catInfo.PrimaryLabelName;
                }
#endif

                var childGo = new GameObject(GetUniqueGoName(goName, usedGoNames));
                Transform parentTr = root.transform;
                if (m_GenerateGOHierarchy && layer.parentIndex >= 0 && groupObjects.TryGetValue(layer.parentIndex, out var grpTr))
                    parentTr = grpTr;
                childGo.transform.SetParent(parentTr, false);

                float spritePpu = sprite.pixelsPerUnit > 0f ? sprite.pixelsPerUnit : ppu;
                Vector2 effectivePivot = GetSpritePivotForAlignment(meta.alignment, meta.pivot);
                Vector2 worldPos = (meta.spritePosition + effectivePivot * meta.rect.size) * (defScale / spritePpu) - docPivotOffset;
                childGo.transform.localPosition = new Vector3(worldPos.x, worldPos.y, 0f);

                var sr = childGo.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingOrder = totalLayers - i;

                spriteGoById[sidStr] = childGo;
#if ENABLE_2D_ANIMATION
                if (isCategoryGo && categoryResolvers != null)
                    categoryResolvers.Add((childGo, catNameForGo, labelNameForGo));
#endif
            }

#if ENABLE_2D_ANIMATION
            // Build bone hierarchy and attach SpriteSkin / PaperDoll parenting
            Transform[] boneTransforms = null;
            if (bones != null && bones.Length > 0)
            {
                boneTransforms = new Transform[bones.Length];
                for (int b = 0; b < bones.Length; b++)
                {
                    string rawBoneName = string.IsNullOrEmpty(bones[b].name) ? $"bone_{b}" : bones[b].name;
                    var boneGo = new GameObject(GetUniqueGoName(rawBoneName, usedGoNames));
                    boneTransforms[b] = boneGo.transform;
                }

                foreach (int index in boneOrder)
                {
                    int parent = BoneParentIndex(bones, index);
                    Transform bone = boneTransforms[index];
                    // Preserve the new bone's world scale against the completed parent
                    // transform, including roundoff from rotated ancestors.
                    bone.SetParent(parent < 0 ? root.transform : boneTransforms[parent], true);
                    Vector3 position = bones[index].position / ppu;
                    if (parent < 0)
                    {
                        position.x -= docPivotOffset.x;
                        position.y -= docPivotOffset.y;
                    }
                    bone.localPosition = position;
                    bone.localRotation = bones[index].rotation;
                }
            }

            if (charData.parts != null && boneTransforms != null && boneTransforms.Length > 0)
            {
                for (int p = 0; p < charData.parts.Length; p++)
                {
                    var part = charData.parts[p];
                    if (string.IsNullOrEmpty(part.spriteId) || part.bones == null || part.bones.Length == 0)
                        continue;
                    if (!spriteGoById.TryGetValue(part.spriteId, out var spriteGo))
                        continue;

                    if (m_PaperDollMode)
                    {
                        int minBoneIdx = int.MaxValue;
                        for (int bi = 0; bi < part.bones.Length; bi++)
                        {
                            int idx = part.bones[bi];
                            if (idx >= 0 && idx < boneTransforms.Length && idx < minBoneIdx)
                                minBoneIdx = idx;
                        }
                        if (minBoneIdx < boneTransforms.Length)
                            spriteGo.transform.SetParent(boneTransforms[minBoneIdx], true);
                    }
                    else
                    {
                        var skin = spriteGo.AddComponent<SpriteSkin>();
                        var sr = spriteGo.GetComponent<SpriteRenderer>();
                        var sprite = sr != null ? sr.sprite : null;
                        if (sprite != null && sprite.GetBindPoses().Length > 0)
                        {
                            var partBoneTrs = new Transform[part.bones.Length];
                            for (int bi = 0; bi < part.bones.Length; bi++)
                            {
                                int idx = part.bones[bi];
                                partBoneTrs[bi] = (idx >= 0 && idx < boneTransforms.Length) ? boneTransforms[idx] : root.transform;
                            }
                            skin.SetRootBone(root.transform);
                            skin.SetBoneTransforms(partBoneTrs);
                            if (skin.isValid)
                                skin.CalculateBounds();
                        }
                    }
                }
            }

            // Attach SpriteLibrary and SpriteResolver components if SpriteLibraryAsset was generated
            if (spriteLibAsset != null)
            {
                var spriteLib = root.AddComponent<SpriteLibrary>();
                spriteLib.spriteLibraryAsset = spriteLibAsset;

                if (categoryResolvers != null)
                {
                    for (int r = 0; r < categoryResolvers.Count; r++)
                    {
                        var (spriteGo, catName, labelName) = categoryResolvers[r];
                        var resolver = spriteGo.GetComponent<SpriteResolver>() ?? spriteGo.AddComponent<SpriteResolver>();
                        resolver.SetCategoryAndLabel(catName, labelName);
                    }
                }
            }
#endif

            return root;
        }

#if ENABLE_2D_ANIMATION
        private SpriteLibraryAsset CreateSpriteLibraryAssetIfPopulated(string assetStem, Dictionary<GUID, Sprite> spritesById)
        {
            if (m_SpriteCategoryList.categories == null || m_SpriteCategoryList.categories.Count == 0)
                return null;

            SpriteLibraryAsset asset = null;
            for (int c = 0; c < m_SpriteCategoryList.categories.Count; c++)
            {
                var cat = m_SpriteCategoryList.categories[c];
                if (string.IsNullOrEmpty(cat.name) || cat.labels == null || cat.labels.Count == 0)
                    continue;
                for (int l = 0; l < cat.labels.Count; l++)
                {
                    var lbl = cat.labels[l];
                    if (string.IsNullOrEmpty(lbl.name) || string.IsNullOrEmpty(lbl.spriteId))
                        continue;
                    if (!spritesById.TryGetValue(new GUID(lbl.spriteId), out Sprite sp))
                        continue;
                    if (asset == null)
                    {
                        asset = ScriptableObject.CreateInstance<SpriteLibraryAsset>();
                        asset.name = assetStem;
                    }
                    asset.AddCategoryLabel(sp, cat.name, lbl.name);
                }
            }
            return asset;
        }

        private void RegisterOrDependOnSkeletonAsset(AssetImportContext ctx, string assetStem)
        {
            if (!string.IsNullOrEmpty(m_SkeletonAssetReferenceID))
            {
                string primaryPath = AssetDatabase.GUIDToAssetPath(m_SkeletonAssetReferenceID);
                if (!string.IsNullOrEmpty(primaryPath) &&
                    !string.Equals(primaryPath, ctx.assetPath, StringComparison.OrdinalIgnoreCase))
                {
                    ctx.DependsOnArtifact(primaryPath);
                    return;
                }
            }

            var skeletonAsset = ScriptableObject.CreateInstance<SkeletonAsset>();
            skeletonAsset.name = assetStem + " Skeleton";
            skeletonAsset.SetSpriteBones(m_CharacterData.bones ?? Array.Empty<SpriteBone>());
            string skelId = string.IsNullOrEmpty(m_SkeletonAssetName) ? "SkeletonAsset" : m_SkeletonAssetName;
            ctx.AddObjectToAsset(skelId, skeletonAsset);
        }
#endif

        internal static Vector2 GetPivotPoint(Rect rect, SpriteAlignment alignment, Vector2 customPivot)
        {
            Vector2 normalized = GetSpritePivotForAlignment(alignment, customPivot);
            return new Vector2(rect.x + rect.width * normalized.x, rect.y + rect.height * normalized.y);
        }

        private static string GetUniqueGoName(string baseName, HashSet<string> used)
        {
            string name = string.IsNullOrEmpty(baseName) ? "GameObject" : baseName;
            if (used.Add(name))
                return name;
            int suffix = 1;
            string candidate;
            do
            {
                candidate = $"{name}_{suffix++}";
            }
            while (!used.Add(candidate));
            return candidate;
        }

        internal static Vector2 GetSpritePivotForAlignment(SpriteAlignment alignment, Vector2 customPivot)
        {
            return alignment switch
            {
                SpriteAlignment.Center => new Vector2(0.5f, 0.5f),
                SpriteAlignment.TopLeft => new Vector2(0f, 1f),
                SpriteAlignment.TopCenter => new Vector2(0.5f, 1f),
                SpriteAlignment.TopRight => new Vector2(1f, 1f),
                SpriteAlignment.LeftCenter => new Vector2(0f, 0.5f),
                SpriteAlignment.RightCenter => new Vector2(1f, 0.5f),
                SpriteAlignment.BottomLeft => new Vector2(0f, 0f),
                SpriteAlignment.BottomCenter => new Vector2(0.5f, 0f),
                SpriteAlignment.BottomRight => new Vector2(1f, 0f),
                SpriteAlignment.Custom => customPivot,
                _ => new Vector2(0.5f, 0.5f)
            };
        }

        private static GUID ComputeDeterministicGuid(string assetPath, string layerName, int layerId, int index)
        {
            // FNV-1a 128-bit deterministic GUID for new sprites without a pre-existing .meta spriteID
            ulong h1 = 0x6C62272E07BB0142UL;
            ulong h2 = 0x62B821756295C58DUL;
            MixString(ref h1, ref h2, assetPath);
            MixString(ref h1, ref h2, layerName);
            MixUInt64(ref h1, ref h2, (uint)layerId);
            MixUInt64(ref h1, ref h2, (uint)index);
            return new GUID($"{h1:x16}{h2:x16}");
        }

        private static void MixString(ref ulong h1, ref ulong h2, string s)
        {
            if (string.IsNullOrEmpty(s))
                return;
            for (int i = 0; i < s.Length; i++)
                MixUInt64(ref h1, ref h2, s[i]);
        }

        private static void MixUInt64(ref ulong h1, ref ulong h2, ulong v)
        {
            unchecked
            {
                h1 = (h1 ^ v) * 0x100000001B3UL;
                h2 = (h2 ^ ((v << 13) | (v >> 51)) ^ h1) * 0x9E3779B97F4A7C15UL;
            }
        }

        private static bool IsPvrtcFormat(TextureImporterFormat format)
        {
            return format == TextureImporterFormat.PVRTC_RGB2 ||
                   format == TextureImporterFormat.PVRTC_RGBA2 ||
                   format == TextureImporterFormat.PVRTC_RGB4 ||
                   format == TextureImporterFormat.PVRTC_RGBA4;
        }
    }

    internal sealed class PSDImporterAssetPostProcessor : AssetPostprocessor
    {
        public override int GetPostprocessOrder() => int.MinValue;

        private void OnPreprocessAsset()
        {
            if (assetImporter is PSDImporter psdImporter)
                psdImporter.MigrateOlderData();
        }
    }
}
#endif
