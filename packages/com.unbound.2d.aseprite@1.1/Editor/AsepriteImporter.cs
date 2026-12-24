#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using UnityEditor.Animations;
using UnityEditor.AssetImporters;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Serialization;

namespace UnityEditor.U2D.Aseprite
{
    [ScriptedImporter(21300004, new string[] { "aseprite", "ase" }, AllowCaching = true)]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.2d.aseprite@latest")]
    public partial class AsepriteImporter : ScriptedImporter, ISpriteEditorDataProvider
    {
        public delegate void AsepriteImportEventHandler(ImportEventArgs args);

        public readonly struct ImportEventArgs
        {
            public readonly AsepriteImporter importer;
            public readonly AssetImportContext context;

            public ImportEventArgs(AsepriteImporter importer, AssetImportContext context)
            {
                this.importer = importer;
                this.context = context;
            }
        }

        private const int CurrentImporterVersion = 2;

        [SerializeField] private int m_ImporterVersion = 0;

        [SerializeField] private TextureImporterSettings m_TextureImporterSettings = CreateDefaultTextureImporterSettings();

        [SerializeField] private AsepriteImporterSettings m_PreviousAsepriteImporterSettings = AsepriteImporterSettings.Default;

        [SerializeField] private AsepriteImporterSettings m_AsepriteImporterSettings = AsepriteImporterSettings.Default;

        [SerializeField] private bool m_ImportFileNodeState = true;

        [SerializeField] private long m_PlatformSettingsDirtyTick = 0;

        [SerializeField] private string m_TextureAssetName = null;

        [SerializeField] private List<SpriteMetaData> m_SingleSpriteImportData = new List<SpriteMetaData> { new SpriteMetaData() };

        [FormerlySerializedAs("m_MultiSpriteImportData")]
        [SerializeField] private List<SpriteMetaData> m_AnimatedSpriteImportData = new List<SpriteMetaData>();

        [SerializeField] private List<SpriteMetaData> m_SpriteSheetImportData = new List<SpriteMetaData>();

        [SerializeField] private List<Layer> m_AsepriteLayers = new List<Layer>();

        [SerializeField] private List<TextureImporterPlatformSettings> m_PlatformSettings = new List<TextureImporterPlatformSettings>
        {
            PlatformSettingsUtilities.CreateDefaultPlatformSettings()
        };

        [SerializeField] private bool m_GeneratePhysicsShape = false;

        [SerializeField] private SecondarySpriteTexture[] m_SecondarySpriteTextures = null;

        [SerializeField] private string m_SpritePackingTag = string.Empty;

        [SerializeField] private Vector2Int m_CanvasSize;

        [SerializeField] private Vector2 m_PreviousTextureSize;

        [NonSerialized] private AsepriteFile m_AsepriteFile;
        [NonSerialized] private AsepriteImportData m_ImportData;
        [NonSerialized] private Texture2D m_CurrentImportedTexture;

        public AsepriteImporter()
        {
            EnsureDefaultsInitialized();
        }

        private static TextureImporterSettings CreateDefaultTextureImporterSettings()
        {
            var settings = new TextureImporterSettings
            {
                textureType = TextureImporterType.Sprite,
                textureShape = TextureImporterShape.Texture2D,
                spriteMode = (int)SpriteImportMode.Multiple,
                spritePixelsPerUnit = 100f,
                spriteExtrude = 1u,
                spriteMeshType = SpriteMeshType.Tight,
                spriteAlignment = (int)SpriteAlignment.Center,
                spritePivot = new Vector2(0.5f, 0.5f),
                spriteBorder = Vector4.zero,
                spriteTessellationDetail = -1f,
                spriteGenerateFallbackPhysicsShape = false,
                filterMode = FilterMode.Point,
                aniso = 1,
                wrapModeU = TextureWrapMode.Clamp,
                wrapModeV = TextureWrapMode.Clamp,
                wrapModeW = TextureWrapMode.Clamp,
                sRGBTexture = true,
                alphaSource = TextureImporterAlphaSource.FromInput,
                alphaIsTransparency = true,
                alphaTestReferenceValue = 0.5f,
                readable = false,
                mipmapEnabled = false,
                mipmapFilter = TextureImporterMipFilter.BoxFilter,
                mipmapBias = 0f,
                borderMipmap = false,
                mipMapsPreserveCoverage = false,
                fadeOut = false,
                mipmapFadeDistanceStart = 1,
                mipmapFadeDistanceEnd = 3,
                npotScale = TextureImporterNPOTScale.ToNearest,
                convertToNormalMap = false,
                heightmapScale = 0.25f,
                normalMapFilter = TextureImporterNormalFilter.Standard,
                generateCubemap = TextureImporterGenerateCubemap.AutoCubemap,
                cubemapConvolution = TextureImporterCubemapConvolution.None,
                seamlessCubemap = false,
                swizzleR = TextureImporterSwizzle.R,
                swizzleG = TextureImporterSwizzle.G,
                swizzleB = TextureImporterSwizzle.B,
                swizzleA = TextureImporterSwizzle.A
            };

#if ENABLE_TEXTURE_STREAMING
            settings.streamingMipmaps = false;
            settings.streamingMipmapsPriority = 0;
#else
            settings.streamingMipmaps = false;
            settings.streamingMipmapsPriority = 0;
#endif
            return settings;
        }

        internal void EnsureDefaultsInitialized()
        {
            if (m_TextureImporterSettings == null)
                m_TextureImporterSettings = CreateDefaultTextureImporterSettings();
            if (m_SingleSpriteImportData == null)
                m_SingleSpriteImportData = new List<SpriteMetaData>();
            if (m_SingleSpriteImportData.Count == 0)
                m_SingleSpriteImportData.Add(new SpriteMetaData());
            if (m_AnimatedSpriteImportData == null)
                m_AnimatedSpriteImportData = new List<SpriteMetaData>();
            if (m_SpriteSheetImportData == null)
                m_SpriteSheetImportData = new List<SpriteMetaData>();
            if (m_AsepriteLayers == null)
                m_AsepriteLayers = new List<Layer>();
            if (m_PlatformSettings == null || m_PlatformSettings.Count == 0)
            {
                m_PlatformSettings = new List<TextureImporterPlatformSettings>
                {
                    PlatformSettingsUtilities.CreateDefaultPlatformSettings()
                };
            }
        }

        internal TextureImporterSettings textureImporterSettings
        {
            get
            {
                EnsureDefaultsInitialized();
                return m_TextureImporterSettings;
            }
        }

        internal List<TextureImporterPlatformSettings> platformSettingsList
        {
            get
            {
                EnsureDefaultsInitialized();
                return m_PlatformSettings;
            }
        }

        internal SecondarySpriteTexture[] secondarySpriteTextures
        {
            get => m_SecondarySpriteTextures;
            set
            {
                m_SecondarySpriteTextures = value;
                EditorUtility.SetDirty(this);
            }
        }

        public override bool SupportsRemappedAssetType(Type type)
        {
            if (type == typeof(AnimationClip))
                return true;
            return base.SupportsRemappedAssetType(type);
        }

        public override void OnImportAsset(AssetImportContext ctx)
        {
            if (ctx == null)
                return;

            EnsureDefaultsInitialized();

            string filePath = ctx.assetPath;
            string assetName = Path.GetFileNameWithoutExtension(filePath);

            NativeArray<Color32> atlasBuffer = default;
            List<Layer> activeLayers = null;
            GameObject tempRootToCleanup = null;

            try
            {
                m_AsepriteFile = AsepriteReader.ReadFile(filePath);
                if (m_AsepriteFile == null)
                {
                    ctx.LogImportError($"Failed to parse Aseprite file '{filePath}'.");
                    return;
                }

                m_CanvasSize = new Vector2Int(m_AsepriteFile.width, m_AsepriteFile.height);

                // Upgrade importer schema version (0 -> 1 -> 2)
                UpgradeImporterVersion();

                // Extract layers, frames, and tags from parsed Aseprite DOM
                ImportUtilities.ExtractLayersFramesAndTags(
                    m_AsepriteFile,
                    m_AsepriteImporterSettings.importHiddenLayers,
                    out activeLayers,
                    out FrameInfo[] frames,
                    out List<TagInfo> tags);

                // Merge frames when LayerImportModes.MergeFrame is selected
                bool isMerged = m_AsepriteImporterSettings.layerImportMode == LayerImportModes.MergeFrame;
                if (isMerged)
                {
                    activeLayers = ImportMergedLayers.Merge(
                        activeLayers,
                        m_AsepriteFile.noOfFrames,
                        assetName);
                }

                // Pair extracted layers & cells with persisted m_AsepriteLayers to retain spriteIDs
                bool layersChanged = PairWithPreviousLayers(activeLayers);

                // Resolve active platform texture settings
                TextureImporterPlatformSettings activePlatform = TextureImporterPlatformUtilities.GetActivePlatformSettings(
                    m_PlatformSettings,
                    ctx.selectedBuildTarget);

                bool isAnimatedMode = m_AsepriteImporterSettings.fileImportMode == FileImportModes.AnimatedSprite;
                uint effectiveSpritePadding = isAnimatedMode ? m_AsepriteImporterSettings.spritePadding : 0u;
                bool requireSquare = TextureImporterPlatformUtilities.RequiresSquareTexture(activePlatform);

                // Pack all non-empty cells into POT texture atlas
                TextureTasks.PackCellsToAtlas(
                    activeLayers,
                    m_AsepriteImporterSettings.mosaicPadding,
                    effectiveSpritePadding,
                    requireSquare,
                    out atlasBuffer,
                    out int atlasWidth,
                    out int atlasHeight,
                    out List<TextureTasks.PackedCell> packedCells);

                // Update SpriteMetaData list for active import mode
                List<SpriteMetaData> activeSpriteMeta = UpdateSpriteMetaData(
                    assetName,
                    packedCells,
                    atlasWidth,
                    atlasHeight,
                    effectiveSpritePadding,
                    layersChanged);

                // Generate Texture2D & Sprite[] via Unbound's native TextureGenerator
                TextureGenerationOutput texOutput = TextureGeneration.Generate(
                    ctx,
                    atlasBuffer,
                    atlasWidth,
                    atlasHeight,
                    m_TextureImporterSettings,
                    activePlatform,
                    activeSpriteMeta,
                    m_SpritePackingTag,
                    m_SecondarySpriteTextures,
                    m_GeneratePhysicsShape);

                Texture2D texture = texOutput.texture;
                Sprite[] sprites = texOutput.sprites ?? Array.Empty<Sprite>();
                m_CurrentImportedTexture = texture;

                // Create hidden AsepriteImportData sub-asset
                m_ImportData = ScriptableObject.CreateInstance<AsepriteImportData>();
                m_ImportData.hideFlags = HideFlags.HideInHierarchy;
                m_ImportData.textureActualWidth = atlasWidth;
                m_ImportData.textureActualHeight = atlasHeight;
                if (texture != null)
                {
                    texture.name = assetName;
                    m_ImportData.importedTextureWidth = texture.width;
                    m_ImportData.importedTextureHeight = texture.height;
                }

                // 1. Register Texture2D sub-asset
                UnityEngine.Object mainAsset = null;
                if (texture != null)
                {
                    string texId = string.IsNullOrEmpty(m_TextureAssetName) ? "Texture" : m_TextureAssetName;
                    ctx.AddObjectToAsset(texId, texture, texOutput.thumbNail);
                    mainAsset = texture;
                }

                // 2. Register Sprite sub-assets
                var spritesById = new Dictionary<string, Sprite>(sprites.Length, StringComparer.Ordinal);
                var usedSpriteIds = new HashSet<string>(StringComparer.Ordinal);
                for (int i = 0; i < sprites.Length; i++)
                {
                    Sprite sp = sprites[i];
                    if (sp == null)
                        continue;

                    GUID sid = sp.GetSpriteID();
                    string idStr = !sid.Empty() ? sid.ToString() : $"{sp.name}_{i}";
                    if (!spritesById.ContainsKey(idStr))
                        spritesById[idStr] = sp;

                    string uniqueId = idStr;
                    int suffix = 1;
                    while (!usedSpriteIds.Add(uniqueId))
                        uniqueId = $"{idStr}_{suffix++}";

                    ctx.AddObjectToAsset(uniqueId, sp);
                }

                // 3-5. AnimatedSprite mode: Prefab, AnimationClips, AnimatorController
                if (isAnimatedMode && sprites.Length > 0)
                {
                    GameObject rootGo = PrefabGeneration.Generate(
                        activeLayers,
                        spritesById,
                        m_CanvasSize,
                        m_AsepriteImporterSettings,
                        m_TextureImporterSettings.spritePixelsPerUnit,
                        out Dictionary<Layer, string> layerTransformPaths);

                    if (rootGo != null)
                    {
                        if (m_AsepriteImporterSettings.generateModelPrefab)
                        {
                            ctx.AddObjectToAsset("Root", rootGo);
                            mainAsset = rootGo;
                        }
                        else
                        {
                            rootGo.hideFlags = HideFlags.HideAndDontSave;
                            tempRootToCleanup = rootGo;
                        }
                    }

                    if (m_AsepriteImporterSettings.generateAnimationClips && m_AsepriteFile.noOfFrames > 1)
                    {
                        List<AnimationClip> clips = AnimationClipGeneration.Generate(
                            ctx,
                            assetName,
                            activeLayers,
                            layerTransformPaths,
                            spritesById,
                            frames,
                            tags);

                        if (clips.Count > 0)
                        {
                            AnimatorControllerGeneration.Generate(
                                ctx,
                                assetName,
                                clips,
                                rootGo,
                                attachToPrefab: m_AsepriteImporterSettings.generateModelPrefab);
                        }
                    }
                }

                // 6. Register hidden AsepriteImportData sub-asset
                ctx.AddObjectToAsset("AsepriteImportData", m_ImportData);

                // 7. Set main asset
                if (mainAsset != null)
                    ctx.SetMainObject(mainAsset);

                // Persist updated layer metadata & previous settings snapshot
                m_AsepriteLayers = activeLayers;
                m_PreviousAsepriteImporterSettings = m_AsepriteImporterSettings;
                m_PreviousTextureSize = new Vector2(atlasWidth, atlasHeight);
                m_ImporterVersion = CurrentImporterVersion;

                // Invoke post-import hook BEFORE disposing m_AsepriteFile
                OnPostAsepriteImport?.Invoke(new ImportEventArgs(this, ctx));
            }
            finally
            {
                if (tempRootToCleanup != null)
                    UnityEngine.Object.DestroyImmediate(tempRootToCleanup);

                if (atlasBuffer.IsCreated)
                    atlasBuffer.Dispose();

                if (activeLayers != null)
                {
                    for (int i = 0; i < activeLayers.Count; i++)
                        activeLayers[i]?.Dispose();
                }

                if (m_AsepriteFile != null)
                {
                    m_AsepriteFile.Dispose();
                    m_AsepriteFile = null;
                }

                m_CurrentImportedTexture = null;
            }
        }

        private void UpgradeImporterVersion()
        {
            if (m_ImporterVersion < 2 && m_AsepriteLayers != null)
            {
                for (int i = 0; i < m_AsepriteLayers.Count; i++)
                {
                    Layer l = m_AsepriteLayers[i];
                    if (l != null && l.uuid.isEmpty)
                        l.uuid = ImportUtilities.ComputeLayerUuid(l.name);
                }
                m_ImporterVersion = CurrentImporterVersion;
            }
        }

        private bool PairWithPreviousLayers(List<Layer> newLayers)
        {
            bool changed = m_AsepriteLayers == null || m_AsepriteLayers.Count != newLayers.Count;

            var prevByUuid = new Dictionary<UUID, Layer>();
            var prevByName = new Dictionary<string, Queue<Layer>>(StringComparer.Ordinal);

            if (m_AsepriteLayers != null)
            {
                for (int i = 0; i < m_AsepriteLayers.Count; i++)
                {
                    Layer pl = m_AsepriteLayers[i];
                    if (pl == null) continue;
                    if (!pl.uuid.isEmpty && !prevByUuid.ContainsKey(pl.uuid))
                        prevByUuid[pl.uuid] = pl;

                    string pname = pl.name ?? string.Empty;
                    if (!prevByName.TryGetValue(pname, out var q))
                    {
                        q = new Queue<Layer>(1);
                        prevByName[pname] = q;
                    }
                    q.Enqueue(pl);
                }
            }

            for (int i = 0; i < newLayers.Count; i++)
            {
                Layer nl = newLayers[i];
                Layer matched = null;

                if (!nl.uuid.isEmpty && prevByUuid.TryGetValue(nl.uuid, out var byUuid))
                    matched = byUuid;
                else if (prevByName.TryGetValue(nl.name ?? string.Empty, out var q) && q.Count > 0)
                    matched = q.Dequeue();

                if (matched == null)
                {
                    changed = true;
                    for (int c = 0; c < nl.cells.Count; c++)
                    {
                        nl.cells[c].spriteId = GUID.Generate().ToString();
                        nl.cells[c].updatedCellRect = true;
                    }
                    continue;
                }

                var prevCellsByFrame = new Dictionary<int, Cell>(matched.cells != null ? matched.cells.Count : 0);
                if (matched.cells != null)
                {
                    for (int c = 0; c < matched.cells.Count; c++)
                    {
                        Cell pc = matched.cells[c];
                        if (pc != null)
                            prevCellsByFrame[pc.frameIndex] = pc;
                    }
                }

                for (int c = 0; c < nl.cells.Count; c++)
                {
                    Cell nc = nl.cells[c];
                    if (prevCellsByFrame.TryGetValue(nc.frameIndex, out Cell prevCell) &&
                        !string.IsNullOrEmpty(prevCell.spriteId))
                    {
                        nc.spriteId = prevCell.spriteId;
                        nc.updatedCellRect = prevCell.cellRect != nc.cellRect;
                    }
                    else
                    {
                        nc.spriteId = GUID.Generate().ToString();
                        nc.updatedCellRect = true;
                        changed = true;
                    }
                }
            }

            return changed;
        }

        private List<SpriteMetaData> UpdateSpriteMetaData(
            string assetName,
            List<TextureTasks.PackedCell> packedCells,
            int atlasWidth,
            int atlasHeight,
            uint effectiveSpritePadding,
            bool layersChanged)
        {
            var spriteMode = (SpriteImportMode)m_TextureImporterSettings.spriteMode;
            if (spriteMode == SpriteImportMode.Single)
            {
                if (m_SingleSpriteImportData.Count == 0)
                    m_SingleSpriteImportData.Add(new SpriteMetaData());

                SpriteMetaData single = m_SingleSpriteImportData[0];
                if (string.IsNullOrEmpty(single.name))
                    single.name = assetName;
                if (single.spriteID.Empty())
                    single.spriteID = GUID.Generate();
                single.rect = new Rect(0, 0, atlasWidth, atlasHeight);
                single.alignment = (SpriteAlignment)m_TextureImporterSettings.spriteAlignment;
                single.pivot = m_TextureImporterSettings.spritePivot;
                single.border = m_TextureImporterSettings.spriteBorder;
                return m_SingleSpriteImportData;
            }

            if (m_AsepriteImporterSettings.fileImportMode == FileImportModes.SpriteSheet)
            {
                // Preserve user-authored Sprite Sheet slices verbatim
                for (int i = 0; i < m_SpriteSheetImportData.Count; i++)
                {
                    var sm = m_SpriteSheetImportData[i];
                    if (sm != null && sm.spriteID.Empty())
                        sm.spriteID = GUID.Generate();
                }
                return m_SpriteSheetImportData;
            }

            // AnimatedSprite + Multiple mode: synchronize m_AnimatedSpriteImportData with packed cells
            bool pivotSettingsChanged =
                m_PreviousAsepriteImporterSettings.defaultPivotSpace != m_AsepriteImporterSettings.defaultPivotSpace ||
                m_PreviousAsepriteImporterSettings.defaultPivotAlignment != m_AsepriteImporterSettings.defaultPivotAlignment ||
                m_PreviousAsepriteImporterSettings.customPivotPosition != m_AsepriteImporterSettings.customPivotPosition ||
                m_PreviousAsepriteImporterSettings.spritePadding != m_AsepriteImporterSettings.spritePadding;

            bool textureSizeChanged =
                Mathf.Abs(m_PreviousTextureSize.x - atlasWidth) > 0.5f ||
                Mathf.Abs(m_PreviousTextureSize.y - atlasHeight) > 0.5f;

            var existingById = new Dictionary<GUID, SpriteMetaData>(m_AnimatedSpriteImportData.Count);
            for (int i = 0; i < m_AnimatedSpriteImportData.Count; i++)
            {
                var item = m_AnimatedSpriteImportData[i];
                if (item != null && !item.spriteID.Empty() && !existingById.ContainsKey(item.spriteID))
                    existingById[item.spriteID] = item;
            }

            var updated = new List<SpriteMetaData>(packedCells.Count);
            for (int i = 0; i < packedCells.Count; i++)
            {
                TextureTasks.PackedCell pc = packedCells[i];
                Cell cell = pc.cell;

                GUID sid = !string.IsNullOrEmpty(cell.spriteId) ? new GUID(cell.spriteId) : GUID.Generate();
                if (sid.Empty())
                    sid = GUID.Generate();
                cell.spriteId = sid.ToString();

                bool hasExisting = existingById.TryGetValue(sid, out SpriteMetaData meta);
                if (!hasExisting)
                {
                    meta = new SpriteMetaData
                    {
                        spriteID = sid,
                        border = Vector4.zero
                    };
                }

                meta.name = cell.name;
                meta.rect = new Rect(pc.packedRect.x, pc.packedRect.y, pc.packedRect.width, pc.packedRect.height);
                meta.uvTransform = pc.uvTransform;

                bool refreshPivot = !hasExisting || pivotSettingsChanged || textureSizeChanged || layersChanged || cell.updatedCellRect;
                if (refreshPivot)
                {
                    meta.pivot = ImportUtilities.CalculateCellPivot(
                        cell.cellRect,
                        m_CanvasSize,
                        m_AsepriteImporterSettings.defaultPivotSpace,
                        m_AsepriteImporterSettings.defaultPivotAlignment,
                        m_AsepriteImporterSettings.customPivotPosition,
                        effectiveSpritePadding,
                        out SpriteAlignment resolvedAlignment);
                    meta.alignment = resolvedAlignment;
                }

                updated.Add(meta);
            }

            m_AnimatedSpriteImportData = updated;
            return m_AnimatedSpriteImportData;
        }
    }
}
#endif
