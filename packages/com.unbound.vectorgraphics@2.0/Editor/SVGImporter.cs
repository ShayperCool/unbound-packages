// Clean-room Unbound VectorGraphics SVG ScriptedImporter (MIT License)
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.UIElements;

namespace Unity.VectorGraphics.Editor
{
    public enum SVGType
    {
        VectorSprite = 0,
        TexturedSprite = 1,
        Texture2D = 2,
        UIElement = 3,
        UIToolkit = 3,
        UISVGImage = 4
    }

    [Serializable]
    [ScriptedImporter(6, "svg")]
    public class SVGImporter : ScriptedImporter, ISpriteEditorDataProvider
    {
        [SerializeField] private SVGType m_SvgType = SVGType.VectorSprite;
        [SerializeField] private SpriteMeshType m_TexturedSpriteMeshType = SpriteMeshType.FullRect;
        [SerializeField] private float m_SvgPixelsPerUnit = 100f;
        [SerializeField] private ushort m_GradientResolution = 64;
        [SerializeField] private VectorUtils.Alignment m_Alignment = VectorUtils.Alignment.Center;
        [SerializeField] private Vector2 m_CustomPivot = Vector2.zero;
        [SerializeField] private bool m_GeneratePhysicsShape = false;
        [SerializeField] private ViewportOptions m_ViewportOptions = ViewportOptions.DontPreserve;
        [SerializeField] private bool m_PreserveViewport = false;
        [SerializeField] private bool m_AdvancedMode = false;
        [SerializeField] private int m_PredefinedResolutionIndex = 1;
        [SerializeField] private int m_TargetResolution = 1080;
        [SerializeField] private float m_ResolutionMultiplier = 1f;
        [SerializeField] private float m_StepDistance = 10f;
        [SerializeField] private float m_SamplingStepDistance = 100f;
        [SerializeField] private bool m_MaxCordDeviationEnabled = false;
        [SerializeField] private float m_MaxCordDeviation = 1f;
        [SerializeField] private bool m_MaxTangentAngleEnabled = false;
        [SerializeField] private float m_MaxTangentAngle = 5f;
        [SerializeField] private bool m_KeepTextureAspectRatio = true;
        [SerializeField] private int m_TextureSize = 256;
        [SerializeField] private int m_TextureWidth = 256;
        [SerializeField] private int m_TextureHeight = 256;
        [SerializeField] private TextureWrapMode m_WrapMode = TextureWrapMode.Repeat;
        [SerializeField] private FilterMode m_FilterMode = FilterMode.Bilinear;
        [SerializeField] private int m_SampleCount = 4;
        [SerializeField] private bool m_PreserveSVGImageAspect = false;
        [SerializeField] private bool m_UseSVGPixelsPerUnit = false;
        [SerializeField] private SVGSpriteData m_SpriteData;

        private PhysicsOutlineProvider m_OutlineProvider;
        private TextureDataProvider m_TextureProvider;

        public SVGImporter()
        {
        }

        public SVGType SvgType { get => m_SvgType; set => m_SvgType = value; }
        public SpriteMeshType TexturedSpriteMeshType { get => m_TexturedSpriteMeshType; set => m_TexturedSpriteMeshType = value; }
        public float SvgPixelsPerUnit { get => m_SvgPixelsPerUnit; set => m_SvgPixelsPerUnit = value; }
        public ushort GradientResolution { get => m_GradientResolution; set => m_GradientResolution = value; }
        public VectorUtils.Alignment Alignment { get => m_Alignment; set => m_Alignment = value; }
        public Vector2 CustomPivot { get => m_CustomPivot; set => m_CustomPivot = value; }
        public bool GeneratePhysicsShape { get => m_GeneratePhysicsShape; set => m_GeneratePhysicsShape = value; }
        public ViewportOptions ViewportOptions { get => m_ViewportOptions; set => m_ViewportOptions = value; }

        [Obsolete("Use the ViewportOptions property instead")]
        public bool PreserveViewport
        {
            get => m_ViewportOptions == ViewportOptions.PreserveViewport || m_PreserveViewport;
            set
            {
                m_PreserveViewport = value;
                m_ViewportOptions = value ? ViewportOptions.PreserveViewport : ViewportOptions.DontPreserve;
            }
        }

        public bool AdvancedMode { get => m_AdvancedMode; set => m_AdvancedMode = value; }
        public int PredefinedResolutionIndex { get => m_PredefinedResolutionIndex; set => m_PredefinedResolutionIndex = value; }
        public int TargetResolution { get => m_TargetResolution; set => m_TargetResolution = value; }
        public float ResolutionMultiplier { get => m_ResolutionMultiplier; set => m_ResolutionMultiplier = value; }
        public float StepDistance { get => m_StepDistance; set => m_StepDistance = value; }
        public float SamplingStepDistance { get => m_SamplingStepDistance; set => m_SamplingStepDistance = value; }
        public bool MaxCordDeviationEnabled { get => m_MaxCordDeviationEnabled; set => m_MaxCordDeviationEnabled = value; }
        public float MaxCordDeviation { get => m_MaxCordDeviation; set => m_MaxCordDeviation = value; }
        public bool MaxTangentAngleEnabled { get => m_MaxTangentAngleEnabled; set => m_MaxTangentAngleEnabled = value; }
        public float MaxTangentAngle { get => m_MaxTangentAngle; set => m_MaxTangentAngle = value; }
        public bool KeepTextureAspectRatio { get => m_KeepTextureAspectRatio; set => m_KeepTextureAspectRatio = value; }
        public int TextureSize { get => m_TextureSize; set => m_TextureSize = value; }
        public int TextureWidth { get => m_TextureWidth; set => m_TextureWidth = value; }
        public int TextureHeight { get => m_TextureHeight; set => m_TextureHeight = value; }
        public TextureWrapMode WrapMode { get => m_WrapMode; set => m_WrapMode = value; }
        public FilterMode FilterMode { get => m_FilterMode; set => m_FilterMode = value; }
        public int SampleCount { get => m_SampleCount; set => m_SampleCount = value; }
        public bool PreserveSVGImageAspect { get => m_PreserveSVGImageAspect; set => m_PreserveSVGImageAspect = value; }
        public bool UseSVGPixelsPerUnit { get => m_UseSVGPixelsPerUnit; set => m_UseSVGPixelsPerUnit = value; }

        public float pixelsPerUnit => m_SvgPixelsPerUnit;
        public SpriteImportMode spriteImportMode => SpriteImportMode.Single;
        public UnityEngine.Object targetObject => this;

        public override void OnImportAsset(AssetImportContext ctx)
        {
            if (ctx == null || string.IsNullOrEmpty(ctx.assetPath))
                return;

            string assetName = Path.GetFileNameWithoutExtension(ctx.assetPath);
            string svgText = File.ReadAllText(ctx.assetPath);

            ViewportOptions effectiveVp = m_ViewportOptions;
            if (effectiveVp == ViewportOptions.DontPreserve && m_PreserveViewport)
                effectiveVp = ViewportOptions.PreserveViewport;

            SVGParser.SceneInfo sceneInfo;
            using (var reader = new StringReader(svgText))
            {
                sceneInfo = SVGParser.ImportSVG(reader, effectiveVp, dpi: 0f, pixelsPerUnit: 1f);
            }

            VectorUtils.TessellationOptions tessOpts = ComputeTessellationOptions(sceneInfo.Scene);
            List<VectorUtils.Geometry> geoms = VectorUtils.TessellateScene(sceneInfo.Scene, tessOpts, sceneInfo.NodeOpacity);

            float ppu = m_SvgType == SVGType.UIToolkit ? 1.0f : (m_SvgPixelsPerUnit > 0f ? m_SvgPixelsPerUnit : 100f);
            bool useViewportRect = effectiveVp == ViewportOptions.PreserveViewport &&
                                   sceneInfo.SceneViewport.width > VectorUtils.Epsilon &&
                                   sceneInfo.SceneViewport.height > VectorUtils.Epsilon;

            switch (m_SvgType)
            {
                case SVGType.VectorSprite:
                    ImportVectorSprite(ctx, assetName, geoms, ppu, useViewportRect, sceneInfo.SceneViewport);
                    break;

                case SVGType.UISVGImage:
                    ImportUiSvgImage(ctx, assetName, geoms, ppu, useViewportRect, sceneInfo.SceneViewport);
                    break;

                case SVGType.TexturedSprite:
                    ImportTexturedSprite(ctx, assetName, geoms, ppu, useViewportRect, sceneInfo.SceneViewport);
                    break;

                case SVGType.Texture2D:
                    ImportTexture2D(ctx, assetName, geoms, ppu, useViewportRect, sceneInfo.SceneViewport);
                    break;

                case SVGType.UIToolkit:
                    ImportUiToolkit(ctx, assetName, geoms);
                    break;
            }
        }

        private Sprite BuildSpriteForImport(
            List<VectorUtils.Geometry> geoms,
            float ppu,
            bool useViewportRect,
            Rect viewportRect)
        {
            return useViewportRect
                ? VectorUtils.BuildSprite(geoms, viewportRect, ppu, m_Alignment, m_CustomPivot, m_GradientResolution, flipYAxis: true)
                : VectorUtils.BuildSprite(geoms, ppu, m_Alignment, m_CustomPivot, m_GradientResolution, flipYAxis: true);
        }

        private void ImportVectorSprite(AssetImportContext ctx, string assetName, List<VectorUtils.Geometry> geoms, float ppu, bool useViewportRect, Rect viewportRect)
        {
            Sprite sprite = BuildSpriteForImport(geoms, ppu, useViewportRect, viewportRect);
            sprite.name = assetName;
            ApplyPhysicsOutlinesIfNeeded(sprite);

            var go = new GameObject(assetName);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            bool hasAtlas = sprite.texture != null;
            sr.sharedMaterial = LoadBuiltInMaterial(hasAtlas, isUi: false);

            ctx.AddObjectToAsset("sprite", sprite);
            if (hasAtlas)
            {
                sprite.texture.name = assetName + "_Atlas";
                ctx.AddObjectToAsset("texAtlas", sprite.texture);
            }
            ctx.AddObjectToAsset("gameObject", go);
            ctx.SetMainObject(go);
        }

        private void ImportUiSvgImage(AssetImportContext ctx, string assetName, List<VectorUtils.Geometry> geoms, float ppu, bool useViewportRect, Rect viewportRect)
        {
            Sprite sprite = BuildSpriteForImport(geoms, ppu, useViewportRect, viewportRect);
            sprite.name = assetName;
            ApplyPhysicsOutlinesIfNeeded(sprite);

            var go = new GameObject(assetName);
            var rt = go.AddComponent<RectTransform>();
            var cr = go.AddComponent<CanvasRenderer>();
            var svgImg = go.AddComponent<SVGImage>();
            svgImg.sprite = sprite;
            svgImg.preserveAspect = m_PreserveSVGImageAspect;
            bool hasAtlas = sprite.texture != null;
            svgImg.material = LoadBuiltInMaterial(hasAtlas, isUi: true);

            ctx.AddObjectToAsset("sprite", sprite);
            if (hasAtlas)
            {
                sprite.texture.name = assetName + "_Atlas";
                ctx.AddObjectToAsset("texAtlas", sprite.texture);
            }
            ctx.AddObjectToAsset("svgImage", svgImg);
            ctx.AddObjectToAsset("canvasRenderer", cr);
            ctx.AddObjectToAsset("rectTransform", rt);
            ctx.AddObjectToAsset("gameObject", go);
            ctx.SetMainObject(go);
        }

        private void ImportTexturedSprite(AssetImportContext ctx, string assetName, List<VectorUtils.Geometry> geoms, float ppu, bool useViewportRect, Rect viewportRect)
        {
            Rect sourceRect = useViewportRect ? viewportRect : VectorUtils.ComputeGeometriesWorldBounds(geoms);
            Texture2D tex = RasterizeGeomsToTexture(geoms, ppu, assetName, useViewportRect, viewportRect);
            tex.wrapMode = m_WrapMode;
            tex.filterMode = m_FilterMode;

            Vector2 pivot = ComputeNormalizedPivot(m_Alignment, m_CustomPivot, sourceRect, flipYAxis: true);
            Sprite texturedSprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, tex.width, tex.height),
                pivot,
                ppu,
                0,
                m_TexturedSpriteMeshType,
                Vector4.zero,
                m_GeneratePhysicsShape);
            texturedSprite.name = assetName;
            ApplyPhysicsOutlinesIfNeeded(texturedSprite);

            ctx.AddObjectToAsset("tex", tex);
            ctx.AddObjectToAsset("sprite", texturedSprite);
            ctx.SetMainObject(tex);
        }

        private void ImportTexture2D(AssetImportContext ctx, string assetName, List<VectorUtils.Geometry> geoms, float ppu, bool useViewportRect, Rect viewportRect)
        {
            Texture2D tex = RasterizeGeomsToTexture(geoms, ppu, assetName, useViewportRect, viewportRect);
            tex.wrapMode = m_WrapMode;
            tex.filterMode = m_FilterMode;

            ctx.AddObjectToAsset("tex", tex);
            ctx.SetMainObject(tex);
        }

        private void ImportUiToolkit(AssetImportContext ctx, string assetName, List<VectorUtils.Geometry> geoms)
        {
            VectorImage asset = VectorImageUtils.MakeVectorImageAsset(geoms, m_GradientResolution, out Texture2D texAtlas);
            asset.name = assetName;

            ctx.AddObjectToAsset("uiAsset", asset);
            if (texAtlas != null)
            {
                texAtlas.name = assetName + "_Atlas";
                ctx.AddObjectToAsset("tex", texAtlas);
            }
            ctx.SetMainObject(asset);
        }

        private Texture2D RasterizeGeomsToTexture(List<VectorUtils.Geometry> geoms, float ppu, string assetName, bool useViewportRect, Rect viewportRect)
        {
            Sprite vecSprite = BuildSpriteForImport(geoms, ppu, useViewportRect, viewportRect);
            ResolveTargetTextureSize(vecSprite.rect, out int texW, out int texH);

            bool hasAtlas = vecSprite.texture != null;
            Material mat = LoadBuiltInMaterial(hasAtlas, isUi: false);
            Texture2D tex = null;
            if (mat != null)
            {
                tex = VectorUtils.RenderSpriteToTexture2D(vecSprite, texW, texH, mat, Mathf.Max(1, m_SampleCount), expandEdges: true);
            }

            if (vecSprite.texture != null)
                DestroyImmediate(vecSprite.texture);
            DestroyImmediate(vecSprite);

            if (tex == null)
            {
                tex = new Texture2D(texW, texH, TextureFormat.RGBA32, false);
            }
            tex.name = assetName;
            return tex;
        }

        private void ResolveTargetTextureSize(Rect spriteRect, out int width, out int height)
        {
            if (m_KeepTextureAspectRatio)
            {
                int size = Mathf.Max(1, m_TextureSize > 0 ? m_TextureSize : Mathf.Max(m_TextureWidth, m_TextureHeight));
                if (spriteRect.width > VectorUtils.Epsilon && spriteRect.height > VectorUtils.Epsilon)
                {
                    if (spriteRect.width >= spriteRect.height)
                    {
                        width = size;
                        height = Mathf.Max(1, Mathf.RoundToInt(size * (spriteRect.height / spriteRect.width)));
                    }
                    else
                    {
                        height = size;
                        width = Mathf.Max(1, Mathf.RoundToInt(size * (spriteRect.width / spriteRect.height)));
                    }
                }
                else
                {
                    width = size;
                    height = size;
                }
            }
            else
            {
                width = Mathf.Max(1, m_TextureWidth);
                height = Mathf.Max(1, m_TextureHeight);
            }
        }

        private VectorUtils.TessellationOptions ComputeTessellationOptions(Scene scene)
        {
            if (m_AdvancedMode)
            {
                return new VectorUtils.TessellationOptions
                {
                    StepDistance = m_StepDistance > 0f ? m_StepDistance : float.MaxValue,
                    SamplingStepSize = m_SamplingStepDistance > 0f ? (1f / m_SamplingStepDistance) : 0.01f,
                    MaxCordDeviation = m_MaxCordDeviationEnabled ? Mathf.Max(1e-4f, m_MaxCordDeviation) : float.MaxValue,
                    MaxTanAngleDeviation = m_MaxTangentAngleEnabled ? Mathf.Max(1e-4f, m_MaxTangentAngle * Mathf.Deg2Rad) : float.MaxValue
                };
            }

            Rect bounds = VectorUtils.ApproximateSceneNodeBounds(scene.Root);
            float maxDim = Mathf.Max(bounds.width, bounds.height);
            float targetRes = Mathf.Max(1f, m_TargetResolution * Mathf.Max(0.01f, m_ResolutionMultiplier));
            float cordDev = maxDim > VectorUtils.Epsilon ? Mathf.Clamp(maxDim / targetRes, 0.05f, 10f) : 0.5f;

            return new VectorUtils.TessellationOptions
            {
                StepDistance = float.MaxValue,
                MaxCordDeviation = cordDev,
                MaxTanAngleDeviation = 0.1f,
                SamplingStepSize = 0.01f
            };
        }

        private static Material LoadBuiltInMaterial(bool hasGradient, bool isUi)
        {
            string matFile = hasGradient
                ? (isUi ? "Unlit_VectorGradientUI.mat" : "Unlit_VectorGradient.mat")
                : (isUi ? "Unlit_VectorUI.mat" : "Unlit_Vector.mat");

            Material mat = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.vectorgraphics/Runtime/Materials/" + matFile);
            if (mat != null)
                return mat;

            mat = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unbound.vectorgraphics/Runtime/Materials/" + matFile);
            if (mat != null)
                return mat;

            string shaderName = hasGradient
                ? (isUi ? "Unlit/VectorGradientUI" : "Unlit/VectorGradient")
                : (isUi ? "Unlit/VectorUI" : "Unlit/Vector");
            Shader shader = Shader.Find(shaderName);
            return shader != null ? new Material(shader) : null;
        }

        private void ApplyPhysicsOutlinesIfNeeded(Sprite sprite)
        {
            if (m_SpriteData != null && m_SpriteData.PhysicsOutlines != null && m_SpriteData.PhysicsOutlines.Count > 0)
            {
                var list = new List<Vector2[]>(m_SpriteData.PhysicsOutlines.Count);
                for (int i = 0; i < m_SpriteData.PhysicsOutlines.Count; i++)
                {
                    if (m_SpriteData.PhysicsOutlines[i]?.Vertices != null)
                        list.Add(m_SpriteData.PhysicsOutlines[i].Vertices);
                }
                if (list.Count > 0)
                    InternalBridge.OverridePhysicsShape(sprite, list);
            }
        }

        private static Vector2 ComputeNormalizedPivot(VectorUtils.Alignment alignment, Vector2 customPivot, Rect sourceRect, bool flipYAxis)
        {
            switch (alignment)
            {
                case VectorUtils.Alignment.Center: return new Vector2(0.5f, 0.5f);
                case VectorUtils.Alignment.TopLeft: return new Vector2(0f, 1f);
                case VectorUtils.Alignment.TopCenter: return new Vector2(0.5f, 1f);
                case VectorUtils.Alignment.TopRight: return new Vector2(1f, 1f);
                case VectorUtils.Alignment.LeftCenter: return new Vector2(0f, 0.5f);
                case VectorUtils.Alignment.RightCenter: return new Vector2(1f, 0.5f);
                case VectorUtils.Alignment.BottomLeft: return new Vector2(0f, 0f);
                case VectorUtils.Alignment.BottomCenter: return new Vector2(0.5f, 0f);
                case VectorUtils.Alignment.BottomRight: return new Vector2(1f, 0f);
                case VectorUtils.Alignment.Custom: return customPivot;
                case VectorUtils.Alignment.SVGOrigin:
                    {
                        float px = sourceRect.width > VectorUtils.Epsilon ? -sourceRect.xMin / sourceRect.width : 0f;
                        float py = sourceRect.height > VectorUtils.Epsilon
                            ? (flipYAxis ? (sourceRect.yMax / sourceRect.height) : (-sourceRect.yMin / sourceRect.height))
                            : 0f;
                        return new Vector2(px, py);
                    }
                default: return new Vector2(0.5f, 0.5f);
            }
        }

        private void EnsureSpriteDataInitialized()
        {
            if (m_SpriteData == null)
                m_SpriteData = new SVGSpriteData();
            if (m_SpriteData.PhysicsOutlines == null)
                m_SpriteData.PhysicsOutlines = new List<OutlineData>();
            if (m_SpriteData.SpriteRect == null)
            {
                var defaultRect = new Rect(0f, 0f, m_TextureWidth, m_TextureHeight);
                var sr = new SpriteRect
                {
                    name = string.IsNullOrEmpty(assetPath) ? name : Path.GetFileNameWithoutExtension(assetPath),
                    alignment = SpriteAlignment.Center,
                    pivot = ComputeNormalizedPivot(m_Alignment, m_CustomPivot, defaultRect, flipYAxis: true),
                    rect = defaultRect,
                    spriteID = GUID.Generate()
                };
                if (!string.IsNullOrEmpty(assetPath))
                {
                    var loadedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                    if (loadedSprite != null)
                    {
                        sr.rect = loadedSprite.rect;
                        sr.name = loadedSprite.name;
                    }
                }
                m_SpriteData.SpriteRect = sr;
            }
        }

        void ISpriteEditorDataProvider.InitSpriteEditorDataProvider()
        {
            EnsureSpriteDataInitialized();
        }

        SpriteRect[] ISpriteEditorDataProvider.GetSpriteRects()
        {
            EnsureSpriteDataInitialized();
            return new[] { m_SpriteData.SpriteRect };
        }

        void ISpriteEditorDataProvider.SetSpriteRects(SpriteRect[] rects)
        {
            EnsureSpriteDataInitialized();
            if (rects != null && rects.Length > 0 && rects[0] != null)
            {
                m_SpriteData.SpriteRect = rects[0];
            }
        }

        void ISpriteEditorDataProvider.Apply()
        {
            EditorUtility.SetDirty(this);
            SaveAndReimport();
        }

        bool ISpriteEditorDataProvider.HasDataProvider(Type type)
        {
            if (type == null)
                return false;
            return type == typeof(ISpritePhysicsOutlineDataProvider) ||
                   type == typeof(ITextureDataProvider) ||
                   type == typeof(ISpriteEditorDataProvider);
        }

        T ISpriteEditorDataProvider.GetDataProvider<T>()
        {
            if (typeof(T) == typeof(ISpriteEditorDataProvider))
                return this as T;
            if (typeof(T) == typeof(ISpritePhysicsOutlineDataProvider))
            {
                if (m_OutlineProvider == null)
                    m_OutlineProvider = new PhysicsOutlineProvider(this);
                return m_OutlineProvider as T;
            }
            if (typeof(T) == typeof(ITextureDataProvider))
            {
                if (m_TextureProvider == null)
                    m_TextureProvider = new TextureDataProvider(this);
                return m_TextureProvider as T;
            }
            return null;
        }

        private sealed class PhysicsOutlineProvider : ISpritePhysicsOutlineDataProvider
        {
            private readonly SVGImporter m_Importer;

            public PhysicsOutlineProvider(SVGImporter importer)
            {
                m_Importer = importer;
            }

            public List<Vector2[]> GetOutlines(GUID guid)
            {
                m_Importer.EnsureSpriteDataInitialized();
                var res = new List<Vector2[]>();
                var outlines = m_Importer.m_SpriteData.PhysicsOutlines;
                if (outlines != null)
                {
                    for (int i = 0; i < outlines.Count; i++)
                    {
                        if (outlines[i]?.Vertices != null)
                            res.Add(outlines[i].Vertices);
                    }
                }
                return res;
            }

            public void SetOutlines(GUID guid, List<Vector2[]> data)
            {
                m_Importer.EnsureSpriteDataInitialized();
                m_Importer.m_SpriteData.PhysicsOutlines.Clear();
                if (data != null)
                {
                    for (int i = 0; i < data.Count; i++)
                    {
                        m_Importer.m_SpriteData.PhysicsOutlines.Add(new OutlineData { Vertices = data[i] });
                    }
                }
            }

            public float GetTessellationDetail(GUID guid)
            {
                m_Importer.EnsureSpriteDataInitialized();
                return m_Importer.m_SpriteData.TessellationDetail;
            }

            public void SetTessellationDetail(GUID guid, float value)
            {
                m_Importer.EnsureSpriteDataInitialized();
                m_Importer.m_SpriteData.TessellationDetail = value;
            }
        }

        private sealed class TextureDataProvider : ITextureDataProvider
        {
            private readonly SVGImporter m_Importer;

            public TextureDataProvider(SVGImporter importer)
            {
                m_Importer = importer;
            }

            public Texture2D texture =>
                !string.IsNullOrEmpty(m_Importer.assetPath)
                    ? AssetDatabase.LoadAssetAtPath<Texture2D>(m_Importer.assetPath)
                    : null;

            public Texture2D previewTexture => texture;

            public void GetTextureActualWidthAndHeight(out int width, out int height)
            {
                Texture2D t = texture;
                if (t != null)
                {
                    width = t.width;
                    height = t.height;
                }
                else
                {
                    width = m_Importer.m_TextureWidth;
                    height = m_Importer.m_TextureHeight;
                }
            }

            public Texture2D GetReadableTexture2D()
            {
                return texture;
            }
        }
    }
}
