using System;
using UnityEditor.ShaderGraph;
using UnityEditor.ShaderGraph.Serialization;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using SGBlendOp = UnityEditor.ShaderGraph.BlendOp;

namespace UnityEditor.Rendering.Canvas.ShaderGraph
{
    [Serializable]
    public class CanvasData : JsonObject
    {
        public enum Version
        {
            Initial = 0,
            Current = 1,
        }

        [SerializeField] private bool m_AlphaClip;
        [SerializeField] private bool m_DisableTint;
        [SerializeField] private Version m_Version = Version.Current;

        public CanvasData() { }

        public bool alphaClip
        {
            get => m_AlphaClip;
            set => m_AlphaClip = value;
        }

        public bool disableTint
        {
            get => m_DisableTint;
            set => m_DisableTint = value;
        }

        public Version version
        {
            get => m_Version;
            set => m_Version = value;
        }
    }

    [Serializable]
    public abstract class CanvasSubTarget<T> : SubTarget<T>, IHasMetadata, IRequiresData<CanvasData> where T : Target
    {
        public static class CanvasKeywords
        {
            public static readonly KeywordDescriptor DisableTint = new KeywordDescriptor
            {
                displayName = "Disable Tint",
                referenceName = "DISABLE_TINT",
                type = KeywordType.Boolean,
                definition = KeywordDefinition.ShaderFeature,
                scope = KeywordScope.Local,
                stages = KeywordShaderStage.Fragment,
            };

            public static KeywordCollection GenerateCoreKeywords()
            {
                return new KeywordCollection
                {
                    new KeywordDescriptor
                    {
                        displayName = "UI Clip Rect",
                        referenceName = "UNITY_UI_CLIP_RECT",
                        type = KeywordType.Boolean,
                        definition = KeywordDefinition.MultiCompile,
                        scope = KeywordScope.Local,
                        stages = KeywordShaderStage.Fragment,
                    },
                    new KeywordDescriptor
                    {
                        displayName = "UI Alpha Clip",
                        referenceName = "UNITY_UI_ALPHACLIP",
                        type = KeywordType.Boolean,
                        definition = KeywordDefinition.MultiCompile,
                        scope = KeywordScope.Local,
                        stages = KeywordShaderStage.Fragment,
                    },
                };
            }
        }

        protected static readonly string kColor = "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl";
        protected static readonly string kCommon = "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl";
        protected static readonly string kFunctions = "Packages/com.unity.shadergraph/ShaderGraphLibrary/Functions.hlsl";
        protected static readonly string kInstancing = "Packages/com.unity.render-pipelines.core/ShaderLibrary/UnityInstancing.hlsl";
        protected static readonly string kPacking = "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl";
        protected static readonly string kSpaceTransforms = "Packages/com.unity.render-pipelines.core/ShaderLibrary/SpaceTransforms.hlsl";
        protected static readonly string kTemplatePath = "Packages/com.unity.shadergraph/Editor/Generation/Targets/Canvas/Templates/PassUI.template";
        protected static readonly string kTexture = "Packages/com.unity.render-pipelines.core/ShaderLibrary/Texture.hlsl";
        protected static readonly string kTextureStack = "Packages/com.unity.render-pipelines.core/ShaderLibrary/TextureStack.hlsl";

        private CanvasData m_CanvasData = new CanvasData();

        public CanvasData canvasData
        {
            get => m_CanvasData;
            set => m_CanvasData = value ?? new CanvasData();
        }

        CanvasData IRequiresData<CanvasData>.data
        {
            get => canvasData;
            set => canvasData = value;
        }

        public virtual string identifier => "CanvasSubTarget";
        protected abstract string pipelineTag { get; }
        protected virtual IncludeCollection pregraphIncludes => SRPPreGraphIncludes();
        protected virtual IncludeCollection postgraphIncludes => SRPPostGraphIncludes();
        public override object saveContext => null;

        public CanvasSubTarget()
        {
            displayName = "Canvas";
        }

        public override bool IsActive() => true;

        public override bool IsNodeAllowedBySubTarget(Type nodeType) => true;

        protected bool TargetsVFX() => false;

        protected virtual Type GetDefaultShaderGUI() => typeof(CanvasShaderGUI);

        public override void Setup(ref TargetSetupContext context)
        {
            if (context == null)
                return;
            context.AddSubShader(GenerateDefaultSubshader(true));
        }

        public override void GetActiveBlocks(ref TargetActiveBlockContext context)
        {
            if (context == null)
                return;
            context.AddBlock(BlockFields.VertexDescription.Position);
            context.AddBlock(BlockFields.SurfaceDescription.BaseColor);
            context.AddBlock(BlockFields.SurfaceDescription.Alpha);
            context.AddBlock(BlockFields.SurfaceDescription.AlphaClipThreshold, canvasData != null && canvasData.alphaClip);
        }

        public override void GetFields(ref TargetFieldContext context)
        {
            if (context == null)
                return;
            context.AddField(Fields.GraphVertex);
            context.AddField(Fields.GraphPixel);
            context.AddField(Fields.AlphaTest, canvasData != null && canvasData.alphaClip);
        }

        public override void CollectShaderProperties(PropertyCollector collector, GenerationMode generationMode)
        {
            if (collector == null)
                return;
            collector.AddShaderProperty(CanvasProperties.MainTex);
            CollectRenderStateShaderProperties(collector, generationMode);
        }

        public void CollectRenderStateShaderProperties(PropertyCollector collector, GenerationMode generationMode)
        {
            if (collector == null)
                return;
            collector.AddShaderProperty(CanvasProperties.StencilComp);
            collector.AddShaderProperty(CanvasProperties.Stencil);
            collector.AddShaderProperty(CanvasProperties.StencilOp);
            collector.AddShaderProperty(CanvasProperties.StencilWriteMask);
            collector.AddShaderProperty(CanvasProperties.StencilReadMask);
            collector.AddShaderProperty(CanvasProperties.ColorMask);
            collector.AddShaderProperty(CanvasProperties.ClipRect);
            collector.AddShaderProperty(CanvasProperties.UIMaskSoftnessX);
            collector.AddShaderProperty(CanvasProperties.UIMaskSoftnessY);
            if (canvasData != null && canvasData.alphaClip)
                collector.AddShaderProperty(CanvasProperties.AlphaTest);
        }

        public override void GetPropertiesGUI(ref TargetPropertyGUIContext context, Action onChange, Action<string> registerUndo)
        {
            if (context == null || canvasData == null)
                return;
            context.AddProperty("Alpha Clipping", new Toggle { value = canvasData.alphaClip }, evt =>
            {
                registerUndo?.Invoke("Change Alpha Clipping");
                canvasData.alphaClip = evt.newValue;
                onChange?.Invoke();
            });
            context.AddProperty("Disable Tint", new Toggle { value = canvasData.disableTint }, evt =>
            {
                registerUndo?.Invoke("Change Disable Tint");
                canvasData.disableTint = evt.newValue;
                onChange?.Invoke();
            });
        }

        public virtual ScriptableObject GetMetadataObject(GraphDataReadOnly graph)
        {
            return ScriptableObject.CreateInstance<CanvasMetaData>();
        }

        protected virtual DefineCollection GetAdditionalDefines() => new DefineCollection();

        protected virtual DefineCollection GetPassDefines()
        {
            var defines = new DefineCollection();
            if (canvasData != null && canvasData.disableTint)
                defines.Add(CanvasKeywords.DisableTint, 1);
            var additional = GetAdditionalDefines();
            if (additional != null)
                defines.Add(additional);
            return defines;
        }

        protected virtual KeywordCollection GetAdditionalKeywords() => new KeywordCollection();

        protected virtual KeywordCollection GetPassKeywords()
        {
            var keywords = CanvasKeywords.GenerateCoreKeywords();
            var additional = GetAdditionalKeywords();
            if (additional != null)
                keywords.Add(additional);
            return keywords;
        }

        public IncludeCollection AdditionalIncludesOnly()
        {
            return new IncludeCollection
            {
                { kFunctions, IncludeLocation.Pregraph },
            };
        }

        public IncludeCollection SRPCoreIncludes()
        {
            return new IncludeCollection
            {
                { kCommon, IncludeLocation.Pregraph },
                { kColor, IncludeLocation.Pregraph },
                { kTexture, IncludeLocation.Pregraph },
                { kSpaceTransforms, IncludeLocation.Pregraph },
                { kPacking, IncludeLocation.Pregraph },
                { kInstancing, IncludeLocation.Pregraph },
                { kTextureStack, IncludeLocation.Pregraph },
                { kFunctions, IncludeLocation.Pregraph },
            };
        }

        public virtual IncludeCollection SRPPreGraphIncludes() => SRPCoreIncludes();

        public virtual IncludeCollection SRPPostGraphIncludes() => new IncludeCollection();

        public virtual PassDescriptor GenerateUIPassDescriptor(bool isSRP)
        {
            var includes = new IncludeCollection();
            var pre = pregraphIncludes;
            if (pre != null) includes.Add(pre);
            var post = postgraphIncludes;
            if (post != null) includes.Add(post);

            return new PassDescriptor
            {
                displayName = "Default",
                referenceName = "SHADERPASS_UI",
                useInPreview = true,
                passTemplatePath = kTemplatePath,
                sharedTemplateDirectories = GenerationUtils.GetDefaultSharedTemplateDirectories(),
                structs = new StructCollection { Structs.Attributes, Structs.VertexDescriptionInputs, Structs.SurfaceDescriptionInputs },
                fieldDependencies = FieldDependencies.Default,
                renderStates = new RenderStateCollection
                {
                    RenderState.Cull(Cull.Off),
                    RenderState.ZWrite(ZWrite.Off),
                    RenderState.Blend(Blend.SrcAlpha, Blend.OneMinusSrcAlpha),
                    RenderState.ColorMask("[_ColorMask]"),
                },
                pragmas = new PragmaCollection
                {
                    Pragma.Target(ShaderModel.Target35),
                    Pragma.Vertex("vert"),
                    Pragma.Fragment("frag"),
                },
                defines = GetPassDefines(),
                keywords = GetPassKeywords(),
                includes = includes,
                validVertexBlocks = new[] { BlockFields.VertexDescription.Position },
                validPixelBlocks = new[]
                {
                    BlockFields.SurfaceDescription.BaseColor,
                    BlockFields.SurfaceDescription.Alpha,
                    BlockFields.SurfaceDescription.AlphaClipThreshold,
                },
            };
        }

        public virtual SubShaderDescriptor GenerateDefaultSubshader(bool isSRP = true)
        {
            return new SubShaderDescriptor
            {
                pipelineTag = pipelineTag ?? string.Empty,
                renderType = "Transparent",
                renderQueue = "Transparent",
                generatesPreview = true,
                passes = new PassCollection { GenerateUIPassDescriptor(isSRP) },
            };
        }
    }
}

namespace UnityEditor.Rendering.Fullscreen.ShaderGraph
{
    [Serializable]
    public class FullscreenData : JsonObject
    {
        public enum Version
        {
            Initial = 0,
            Current = 1,
        }

        [SerializeField] private Version m_Version = Version.Current;
        [SerializeField] private FullscreenMode m_FullscreenMode = FullscreenMode.Fullscreen;
        [SerializeField] private FullscreenBlendMode m_BlendMode = FullscreenBlendMode.Disabled;
        [SerializeField] private BlendMode m_SrcColorBlendMode = BlendMode.One;
        [SerializeField] private BlendMode m_DstColorBlendMode = BlendMode.Zero;
        [SerializeField] private SGBlendOp m_ColorBlendOperation = SGBlendOp.Add;
        [SerializeField] private BlendMode m_SrcAlphaBlendMode = BlendMode.One;
        [SerializeField] private BlendMode m_DstAlphaBlendMode = BlendMode.Zero;
        [SerializeField] private SGBlendOp m_AlphaBlendOperation = SGBlendOp.Add;
        [SerializeField] private bool m_EnableStencil;
        [SerializeField] private int m_StencilReference;
        [SerializeField] private int m_StencilReadMask = 255;
        [SerializeField] private int m_StencilWriteMask = 255;
        [SerializeField] private CompareFunction m_StencilCompareFunction = CompareFunction.Always;
        [SerializeField] private StencilOp m_StencilPassOperation = StencilOp.Keep;
        [SerializeField] private StencilOp m_StencilFailOperation = StencilOp.Keep;
        [SerializeField] private StencilOp m_StencilDepthTestFailOperation = StencilOp.Keep;
        [SerializeField] private bool m_DepthWrite;
        [SerializeField] private FullscreenDepthWriteMode m_DepthWriteMode = FullscreenDepthWriteMode.Disabled;
        [SerializeField] private CompareFunction m_DepthTestMode = CompareFunction.Always;
        [SerializeField] private bool m_AllowMaterialOverride;

        public FullscreenData() { }

        public Version version { get => m_Version; set => m_Version = value; }
        public FullscreenMode fullscreenMode { get => m_FullscreenMode; set => m_FullscreenMode = value; }
        public FullscreenBlendMode blendMode { get => m_BlendMode; set => m_BlendMode = value; }
        public BlendMode srcColorBlendMode { get => m_SrcColorBlendMode; set => m_SrcColorBlendMode = value; }
        public BlendMode dstColorBlendMode { get => m_DstColorBlendMode; set => m_DstColorBlendMode = value; }
        public SGBlendOp colorBlendOperation { get => m_ColorBlendOperation; set => m_ColorBlendOperation = value; }
        public BlendMode srcAlphaBlendMode { get => m_SrcAlphaBlendMode; set => m_SrcAlphaBlendMode = value; }
        public BlendMode dstAlphaBlendMode { get => m_DstAlphaBlendMode; set => m_DstAlphaBlendMode = value; }
        public SGBlendOp alphaBlendOperation { get => m_AlphaBlendOperation; set => m_AlphaBlendOperation = value; }
        public bool enableStencil { get => m_EnableStencil; set => m_EnableStencil = value; }
        public int stencilReference { get => m_StencilReference; set => m_StencilReference = value; }
        public int stencilReadMask { get => m_StencilReadMask; set => m_StencilReadMask = value; }
        public int stencilWriteMask { get => m_StencilWriteMask; set => m_StencilWriteMask = value; }
        public CompareFunction stencilCompareFunction { get => m_StencilCompareFunction; set => m_StencilCompareFunction = value; }
        public StencilOp stencilPassOperation { get => m_StencilPassOperation; set => m_StencilPassOperation = value; }
        public StencilOp stencilFailOperation { get => m_StencilFailOperation; set => m_StencilFailOperation = value; }
        public StencilOp stencilDepthTestFailOperation { get => m_StencilDepthTestFailOperation; set => m_StencilDepthTestFailOperation = value; }
        public bool depthWrite { get => m_DepthWrite; set => m_DepthWrite = value; }
        public FullscreenDepthWriteMode depthWriteMode { get => m_DepthWriteMode; set => m_DepthWriteMode = value; }
        public CompareFunction depthTestMode { get => m_DepthTestMode; set => m_DepthTestMode = value; }
        public bool allowMaterialOverride { get => m_AllowMaterialOverride; set => m_AllowMaterialOverride = value; }
    }

    [Serializable]
    public abstract class FullscreenSubTarget<T> : SubTarget<T>, IHasMetadata, IRequiresData<FullscreenData> where T : Target
    {
        public static StructDescriptor Varyings = new StructDescriptor
        {
            name = StructFields.Varyings.name,
            packFields = false,
            fields = new[]
            {
                StructFields.Varyings.positionCS,
                StructFields.Varyings.texCoord0,
            },
        };

        protected static readonly string kColor = "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl";
        protected static readonly string kCommon = "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl";
        protected static readonly string kFullscreenCommon = "Packages/com.unity.shadergraph/Editor/Generation/Targets/Fullscreen/Includes/FullscreenCommon.hlsl";
        protected static readonly string kFullscreenShaderPass = "Packages/com.unity.shadergraph/Editor/Generation/Targets/Fullscreen/Includes/FullscreenShaderPass.cs.hlsl";
        protected static readonly string kFunctions = "Packages/com.unity.shadergraph/ShaderGraphLibrary/Functions.hlsl";
        protected static readonly string kInstancing = "Packages/com.unity.render-pipelines.core/ShaderLibrary/UnityInstancing.hlsl";
        protected static readonly string kSpaceTransforms = "Packages/com.unity.render-pipelines.core/ShaderLibrary/SpaceTransforms.hlsl";
        protected static readonly string kTemplatePath = "Packages/com.unity.shadergraph/Editor/Generation/Targets/Fullscreen/Templates/ShaderPass.template";
        protected static readonly string kTexture = "Packages/com.unity.render-pipelines.core/ShaderLibrary/Texture.hlsl";
        protected static readonly string kTextureStack = "Packages/com.unity.render-pipelines.core/ShaderLibrary/TextureStack.hlsl";

        private FullscreenData m_FullscreenData = new FullscreenData();

        public FullscreenData fullscreenData
        {
            get => m_FullscreenData;
            set => m_FullscreenData = value ?? new FullscreenData();
        }

        FullscreenData IRequiresData<FullscreenData>.data
        {
            get => fullscreenData;
            set => fullscreenData = value;
        }

        protected virtual string fullscreenBlitInclude => "Packages/com.unity.shadergraph/Editor/Generation/Targets/Fullscreen/Includes/FullscreenBlit.hlsl";
        protected virtual string fullscreenDrawProceduralInclude => "Packages/com.unity.shadergraph/Editor/Generation/Targets/Fullscreen/Includes/FullscreenDrawProcedural.hlsl";
        public virtual string identifier => "FullscreenSubTarget";
        protected abstract string pipelineTag { get; }
        protected virtual IncludeCollection pregraphIncludes => GetPreGraphIncludes();
        public override object saveContext => null;

        public FullscreenSubTarget()
        {
            displayName = "Fullscreen";
        }

        public static Blend BlendModeToBlend(BlendMode mode)
        {
            switch (mode)
            {
                case BlendMode.Zero: return Blend.Zero;
                case BlendMode.One: return Blend.One;
                case BlendMode.DstColor: return Blend.DstColor;
                case BlendMode.SrcColor: return Blend.SrcColor;
                case BlendMode.OneMinusDstColor: return Blend.OneMinusDstColor;
                case BlendMode.SrcAlpha: return Blend.SrcAlpha;
                case BlendMode.OneMinusSrcColor: return Blend.OneMinusSrcColor;
                case BlendMode.DstAlpha: return Blend.DstAlpha;
                case BlendMode.OneMinusDstAlpha: return Blend.OneMinusDstAlpha;
                case BlendMode.OneMinusSrcAlpha: return Blend.OneMinusSrcAlpha;
                default: return Blend.One;
            }
        }

        public static ZTest CompareFunctionToZTest(CompareFunction mode)
        {
            switch (mode)
            {
                case CompareFunction.Less: return ZTest.Less;
                case CompareFunction.Equal: return ZTest.Equal;
                case CompareFunction.LessEqual: return ZTest.LEqual;
                case CompareFunction.Greater: return ZTest.Greater;
                case CompareFunction.NotEqual: return ZTest.NotEqual;
                case CompareFunction.GreaterEqual: return ZTest.GEqual;
                case CompareFunction.Always: return ZTest.Always;
                default: return ZTest.Always;
            }
        }

        public static string CompareFunctionToStencilString(CompareFunction compare)
        {
            switch (compare)
            {
                case CompareFunction.Never: return "Never";
                case CompareFunction.Less: return "Less";
                case CompareFunction.Equal: return "Equal";
                case CompareFunction.LessEqual: return "LEqual";
                case CompareFunction.Greater: return "Greater";
                case CompareFunction.NotEqual: return "NotEqual";
                case CompareFunction.GreaterEqual: return "GEqual";
                case CompareFunction.Always: return "Always";
                default: return "Always";
            }
        }

        public static string StencilOpToStencilString(StencilOp op)
        {
            switch (op)
            {
                case StencilOp.Keep: return "Keep";
                case StencilOp.Zero: return "Zero";
                case StencilOp.Replace: return "Replace";
                case StencilOp.IncrementSaturate: return "IncrSat";
                case StencilOp.DecrementSaturate: return "DecrSat";
                case StencilOp.Invert: return "Invert";
                case StencilOp.IncrementWrap: return "IncrWrap";
                case StencilOp.DecrementWrap: return "DecrWrap";
                default: return "Keep";
            }
        }

        public override bool IsActive() => true;

        public override bool IsNodeAllowedBySubTarget(Type nodeType) => true;

        protected virtual Type GetDefaultShaderGUI() => typeof(FullscreenShaderGUI);

        public override void Setup(ref TargetSetupContext context)
        {
            if (context == null)
                return;
            context.AddSubShader(GenerateSubShader());
        }

        public override void GetActiveBlocks(ref TargetActiveBlockContext context)
        {
            if (context == null)
                return;
            context.AddBlock(BlockFields.SurfaceDescription.BaseColor);
            context.AddBlock(BlockFields.SurfaceDescription.Alpha);
        }

        public override void GetFields(ref TargetFieldContext context)
        {
            if (context == null)
                return;
            context.AddField(Fields.GraphPixel);
        }

        public override void CollectShaderProperties(PropertyCollector collector, GenerationMode generationMode)
        {
            CollectRenderStateShaderProperties(collector, generationMode);
        }

        public void CollectRenderStateShaderProperties(PropertyCollector collector, GenerationMode generationMode)
        {
        }

        public override void GetPropertiesGUI(ref TargetPropertyGUIContext context, Action onChange, Action<string> registerUndo)
        {
            GetRenderStatePropertiesGUI(ref context, onChange, registerUndo);
            GetBlendingPropertiesGUI(ref context, onChange, registerUndo);
            GetStencilPropertiesGUI(ref context, onChange, registerUndo);
        }

        protected virtual void GetRenderStatePropertiesGUI(ref TargetPropertyGUIContext context, Action onChange, Action<string> registerUndo) { }
        protected virtual void GetBlendingPropertiesGUI(ref TargetPropertyGUIContext context, Action onChange, Action<string> registerUndo) { }
        protected virtual void GetStencilPropertiesGUI(ref TargetPropertyGUIContext context, Action onChange, Action<string> registerUndo) { }

        public virtual ScriptableObject GetMetadataObject(GraphDataReadOnly graph)
        {
            return ScriptableObject.CreateInstance<FullscreenMetaData>();
        }

        protected virtual DefineCollection GetPassDefines(FullscreenCompatibility compatibility) => new DefineCollection();

        protected virtual KeywordCollection GetPassKeywords(FullscreenCompatibility compatibility) => new KeywordCollection();

        public virtual IncludeCollection GetPreGraphIncludes()
        {
            return new IncludeCollection
            {
                { kCommon, IncludeLocation.Pregraph },
                { kColor, IncludeLocation.Pregraph },
                { kTexture, IncludeLocation.Pregraph },
                { kSpaceTransforms, IncludeLocation.Pregraph },
                { kInstancing, IncludeLocation.Pregraph },
                { kTextureStack, IncludeLocation.Pregraph },
                { kFunctions, IncludeLocation.Pregraph },
                { kFullscreenShaderPass, IncludeLocation.Pregraph },
                { kFullscreenCommon, IncludeLocation.Pregraph },
            };
        }

        public virtual IncludeCollection GetPostGraphIncludes()
        {
            return new IncludeCollection
            {
                { fullscreenBlitInclude, IncludeLocation.Postgraph },
            };
        }

        public RenderStateCollection GetRenderState()
        {
            var states = new RenderStateCollection();
            states.Add(RenderState.Cull(Cull.Off));
            var data = fullscreenData;
            if (data != null)
            {
                states.Add(RenderState.ZWrite(data.depthWrite ? ZWrite.On : ZWrite.Off));
                states.Add(RenderState.ZTest(CompareFunctionToZTest(data.depthTestMode)));
                if (data.blendMode != FullscreenBlendMode.Disabled)
                {
                    states.Add(RenderState.Blend(
                        BlendModeToBlend(data.srcColorBlendMode),
                        BlendModeToBlend(data.dstColorBlendMode),
                        BlendModeToBlend(data.srcAlphaBlendMode),
                        BlendModeToBlend(data.dstAlphaBlendMode)));
                    states.Add(RenderState.BlendOp(data.colorBlendOperation, data.alphaBlendOperation));
                }
                if (data.enableStencil)
                {
                    states.Add(RenderState.Stencil(new StencilDescriptor
                    {
                        Ref = data.stencilReference.ToString(),
                        ReadMask = data.stencilReadMask.ToString(),
                        WriteMask = data.stencilWriteMask.ToString(),
                        Comp = CompareFunctionToStencilString(data.stencilCompareFunction),
                        Pass = StencilOpToStencilString(data.stencilPassOperation),
                        Fail = StencilOpToStencilString(data.stencilFailOperation),
                        ZFail = StencilOpToStencilString(data.stencilDepthTestFailOperation),
                    }));
                }
            }
            return states;
        }

        public virtual PassDescriptor GenerateFullscreenPass(FullscreenCompatibility compatibility)
        {
            var includes = new IncludeCollection();
            var pre = pregraphIncludes;
            if (pre != null) includes.Add(pre);
            var post = GetPostGraphIncludes();
            if (post != null) includes.Add(post);

            return new PassDescriptor
            {
                displayName = compatibility == FullscreenCompatibility.Blit ? "Blit" : "DrawProcedural",
                referenceName = compatibility == FullscreenCompatibility.Blit ? "SHADERPASS_BLIT" : "SHADERPASS_DRAWPROCEDURAL",
                useInPreview = true,
                passTemplatePath = kTemplatePath,
                sharedTemplateDirectories = GenerationUtils.GetDefaultSharedTemplateDirectories(),
                structs = new StructCollection { Structs.Attributes, Varyings, Structs.SurfaceDescriptionInputs },
                fieldDependencies = FieldDependencies.Default,
                renderStates = GetRenderState(),
                pragmas = new PragmaCollection
                {
                    Pragma.Target(ShaderModel.Target35),
                    Pragma.Vertex("vert"),
                    Pragma.Fragment("frag"),
                },
                defines = GetPassDefines(compatibility),
                keywords = GetPassKeywords(compatibility),
                includes = includes,
                validPixelBlocks = new[]
                {
                    BlockFields.SurfaceDescription.BaseColor,
                    BlockFields.SurfaceDescription.Alpha,
                },
            };
        }

        public virtual SubShaderDescriptor GenerateSubShader()
        {
            return new SubShaderDescriptor
            {
                pipelineTag = pipelineTag ?? string.Empty,
                renderType = "Opaque",
                renderQueue = "Overlay",
                generatesPreview = true,
                passes = new PassCollection
                {
                    GenerateFullscreenPass(FullscreenCompatibility.DrawProcedural),
                    GenerateFullscreenPass(FullscreenCompatibility.Blit),
                },
            };
        }
    }
}
