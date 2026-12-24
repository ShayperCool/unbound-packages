// Clean-room Unbound Shader Graph contract types.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace UnityEditor.ShaderGraph
{
    [global::System.Serializable]
    public partial class AbstractShaderGraphDataExtension : global::UnityEditor.ShaderGraph.Serialization.JsonObject
    {
    }

    [global::System.Serializable]
    public partial class BitangentMaterialSlot : global::UnityEditor.ShaderGraph.SpaceMaterialSlot
    {
    }

    [global::UnityEditor.ShaderGraph.GenerationAPI]
    public enum Blend
    {
        One = 0,
        Zero = 1,
        SrcColor = 2,
        SrcAlpha = 3,
        DstColor = 4,
        DstAlpha = 5,
        OneMinusSrcColor = 6,
        OneMinusSrcAlpha = 7,
        OneMinusDstColor = 8,
        OneMinusDstAlpha = 9,
    }

    [global::System.Serializable]
    public partial class BooleanMaterialSlot : global::UnityEditor.ShaderGraph.MaterialSlot
    {
        [global::UnityEngine.SerializeField]
        private bool m_Value;
        [global::UnityEngine.SerializeField]
        private bool m_DefaultValue;
        public override global::UnityEditor.ShaderGraph.SlotValueType valueType => default;
        public override global::UnityEditor.ShaderGraph.ConcreteSlotValueType concreteValueType => default;
        public override bool isDefaultValue => true;
        public override void AddDefaultProperty(global::UnityEditor.ShaderGraph.PropertyCollector properties, global::UnityEditor.ShaderGraph.GenerationMode generationMode) { }
        public override void CopyValuesFrom(global::UnityEditor.ShaderGraph.MaterialSlot foundSlot) { }
    }

    [global::System.Serializable]
    public partial class BranchOnInputConnectionNode : global::UnityEditor.ShaderGraph.AbstractMaterialNode
    {
    }

    public partial class ChannelMixerNode : global::UnityEditor.ShaderGraph.AbstractMaterialNode
    {
        [global::System.Serializable]
        public partial struct ChannelMixer
        {
            public global::UnityEngine.Vector3 outRed;
            public global::UnityEngine.Vector3 outGreen;
            public global::UnityEngine.Vector3 outBlue;
        }
    }

    public partial class ColorNode : global::UnityEditor.ShaderGraph.AbstractMaterialNode
    {
        [global::System.Serializable]
        public partial struct Color
        {
            public global::UnityEngine.Color color;
            public global::UnityEditor.ShaderGraph.Internal.ColorMode mode;
        }
    }

    [global::System.Serializable]
    public partial struct ColorspaceConversion
    {
        public global::UnityEditor.ShaderGraph.Colorspace from;
        public global::UnityEditor.ShaderGraph.Colorspace to;
    }

    [global::System.Serializable]
    public partial class ContextData
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Vector2 m_Position;
        [global::UnityEngine.SerializeField]
        private global::System.Collections.Generic.List<global::UnityEditor.ShaderGraph.Serialization.JsonRef<global::UnityEditor.ShaderGraph.BlockNode>> m_Blocks;
    }

    [global::System.Serializable]
    public partial struct CoordinateSpaceConversion
    {
        public global::UnityEditor.ShaderGraph.Internal.CoordinateSpace from;
        public global::UnityEditor.ShaderGraph.Internal.CoordinateSpace to;
    }

    [global::System.Serializable]
    public partial class CopyPasteGraph : global::UnityEditor.ShaderGraph.Serialization.JsonObject
    {
        [global::UnityEngine.SerializeField]
        private global::System.Collections.Generic.List<global::UnityEditor.Graphing.Edge> m_Edges;
        [global::UnityEngine.SerializeField]
        private global::System.Collections.Generic.List<global::UnityEditor.ShaderGraph.Serialization.JsonData<global::UnityEditor.ShaderGraph.AbstractMaterialNode>> m_Nodes;
        [global::UnityEngine.SerializeField]
        private global::System.Collections.Generic.List<global::UnityEditor.ShaderGraph.Serialization.JsonData<global::UnityEditor.ShaderGraph.GroupData>> m_Groups;
        [global::UnityEngine.SerializeField]
        private global::System.Collections.Generic.List<global::UnityEditor.ShaderGraph.Serialization.JsonData<global::UnityEditor.ShaderGraph.StickyNoteData>> m_StickyNotes;
        [global::UnityEngine.SerializeField]
        private global::System.Collections.Generic.List<global::UnityEditor.ShaderGraph.Serialization.JsonRef<global::UnityEditor.ShaderGraph.Internal.ShaderInput>> m_Inputs;
        [global::UnityEngine.SerializeField]
        private global::System.Collections.Generic.List<global::UnityEditor.ShaderGraph.Serialization.JsonData<global::UnityEditor.ShaderGraph.CategoryData>> m_Categories;
        [global::UnityEngine.SerializeField]
        private global::System.Collections.Generic.List<global::UnityEditor.ShaderGraph.Serialization.JsonData<global::UnityEditor.ShaderGraph.Internal.AbstractShaderProperty>> m_MetaProperties;
        [global::UnityEngine.SerializeField]
        private global::System.Collections.Generic.List<string> m_MetaPropertyIds;
        [global::UnityEngine.SerializeField]
        private global::System.Collections.Generic.List<global::UnityEditor.ShaderGraph.Serialization.JsonData<global::UnityEditor.ShaderGraph.ShaderKeyword>> m_MetaKeywords;
        [global::UnityEngine.SerializeField]
        private global::System.Collections.Generic.List<string> m_MetaKeywordIds;
        [global::UnityEngine.SerializeField]
        private global::System.Collections.Generic.List<global::UnityEditor.ShaderGraph.Serialization.JsonData<global::UnityEditor.ShaderGraph.ShaderDropdown>> m_MetaDropdowns;
        [global::UnityEngine.SerializeField]
        private global::System.Collections.Generic.List<string> m_MetaDropdownIds;
    }

    [global::System.Serializable]
    public partial class CubemapInputMaterialSlot : global::UnityEditor.ShaderGraph.CubemapMaterialSlot
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEditor.ShaderGraph.Internal.SerializableCubemap m_Cubemap;
        public override global::UnityEditor.ShaderGraph.SlotValueType valueType => default;
        public override global::UnityEditor.ShaderGraph.ConcreteSlotValueType concreteValueType => default;
        public override bool isDefaultValue => true;
        public override void AddDefaultProperty(global::UnityEditor.ShaderGraph.PropertyCollector properties, global::UnityEditor.ShaderGraph.GenerationMode generationMode) { }
        public override void CopyValuesFrom(global::UnityEditor.ShaderGraph.MaterialSlot foundSlot) { }
    }

    [global::System.Serializable]
    public partial class CubemapMaterialSlot : global::UnityEditor.ShaderGraph.MaterialSlot
    {
        [global::UnityEngine.SerializeField]
        private bool m_BareResource;
        public override global::UnityEditor.ShaderGraph.SlotValueType valueType => default;
        public override global::UnityEditor.ShaderGraph.ConcreteSlotValueType concreteValueType => default;
        public override bool isDefaultValue => true;
        public override void AddDefaultProperty(global::UnityEditor.ShaderGraph.PropertyCollector properties, global::UnityEditor.ShaderGraph.GenerationMode generationMode) { }
        public override void CopyValuesFrom(global::UnityEditor.ShaderGraph.MaterialSlot foundSlot) { }
    }

    [global::UnityEditor.ShaderGraph.GenerationAPI]
    public enum Cull
    {
        Back = 0,
        Front = 1,
        Off = 2,
    }

    public partial class CustomFunctionNode : global::UnityEditor.ShaderGraph.AbstractMaterialNode
    {
        [global::System.Serializable]
        public partial class MinimalCustomFunctionNode
        {
            [global::UnityEngine.SerializeField]
            private global::UnityEditor.ShaderGraph.Drawing.HlslSourceType m_SourceType;
            [global::UnityEngine.SerializeField]
            private string m_FunctionName;
            [global::UnityEngine.SerializeField]
            private string m_FunctionSource;
        }
    }

    [global::System.Serializable]
    public partial class CustomInterpolatorNode : global::UnityEditor.ShaderGraph.AbstractMaterialNode
    {
        [global::UnityEngine.SerializeField]
        internal string customBlockNodeName;
        [global::UnityEngine.SerializeField]
        private global::UnityEditor.ShaderGraph.BlockNode.CustomBlockType serializedType;
    }

    public partial class DielectricSpecularNode : global::UnityEditor.ShaderGraph.AbstractMaterialNode
    {
        [global::System.Serializable]
        public partial struct DielectricMaterial
        {
            public global::UnityEditor.ShaderGraph.DielectricMaterialType type;
            public float range;
            public float indexOfRefraction;
        }
    }

    [global::UnityEditor.ShaderGraph.GenerationAPI]
    public enum DisableBatching
    {
        True = 0,
        False = 1,
        LODFading = 2,
    }

    [global::System.Serializable]
    public partial class DropdownEntry
    {
        public int id;
        public string displayName;
    }

    [global::System.Serializable]
    public partial class DropdownNode : global::UnityEditor.ShaderGraph.AbstractMaterialNode
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEditor.ShaderGraph.Serialization.JsonRef<global::UnityEditor.ShaderGraph.ShaderDropdown> m_Dropdown;
    }

    [global::System.Serializable]
    public partial class DynamicMatrixMaterialSlot : global::UnityEditor.ShaderGraph.MaterialSlot
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Matrix4x4 m_Value;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Matrix4x4 m_DefaultValue;
        public override global::UnityEditor.ShaderGraph.SlotValueType valueType => default;
        public override global::UnityEditor.ShaderGraph.ConcreteSlotValueType concreteValueType => default;
        public override bool isDefaultValue => true;
        public override void AddDefaultProperty(global::UnityEditor.ShaderGraph.PropertyCollector properties, global::UnityEditor.ShaderGraph.GenerationMode generationMode) { }
        public override void CopyValuesFrom(global::UnityEditor.ShaderGraph.MaterialSlot foundSlot) { }
    }

    [global::System.Serializable]
    public partial class DynamicValueMaterialSlot : global::UnityEditor.ShaderGraph.MaterialSlot
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Matrix4x4 m_Value;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Matrix4x4 m_DefaultValue;
        public override global::UnityEditor.ShaderGraph.SlotValueType valueType => default;
        public override global::UnityEditor.ShaderGraph.ConcreteSlotValueType concreteValueType => default;
        public override bool isDefaultValue => true;
        public override void AddDefaultProperty(global::UnityEditor.ShaderGraph.PropertyCollector properties, global::UnityEditor.ShaderGraph.GenerationMode generationMode) { }
        public override void CopyValuesFrom(global::UnityEditor.ShaderGraph.MaterialSlot foundSlot) { }
    }

    [global::System.Serializable]
    public partial class DynamicVectorMaterialSlot : global::UnityEditor.ShaderGraph.MaterialSlot
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Vector4 m_Value;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Vector4 m_DefaultValue;
        public override global::UnityEditor.ShaderGraph.SlotValueType valueType => default;
        public override global::UnityEditor.ShaderGraph.ConcreteSlotValueType concreteValueType => default;
        public override bool isDefaultValue => true;
        public override void AddDefaultProperty(global::UnityEditor.ShaderGraph.PropertyCollector properties, global::UnityEditor.ShaderGraph.GenerationMode generationMode) { }
        public override void CopyValuesFrom(global::UnityEditor.ShaderGraph.MaterialSlot foundSlot) { }
    }

    [global::System.Serializable]
    public partial class FunctionPair
    {
        public string key;
        public string value;
        public int graphPrecisionFlags;
    }

    public enum GenerationMode
    {
        Preview = 0,
        ForReals = 1,
        VFX = 2,
    }

    [global::System.Serializable]
    public partial class GradientInputMaterialSlot : global::UnityEditor.ShaderGraph.GradientMaterialSlot
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Gradient m_Value;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Gradient m_DefaultValue;
        public override global::UnityEditor.ShaderGraph.SlotValueType valueType => default;
        public override global::UnityEditor.ShaderGraph.ConcreteSlotValueType concreteValueType => default;
        public override bool isDefaultValue => true;
        public override void AddDefaultProperty(global::UnityEditor.ShaderGraph.PropertyCollector properties, global::UnityEditor.ShaderGraph.GenerationMode generationMode) { }
        public override void CopyValuesFrom(global::UnityEditor.ShaderGraph.MaterialSlot foundSlot) { }
    }

    [global::System.Serializable]
    public partial class GradientMaterialSlot : global::UnityEditor.ShaderGraph.MaterialSlot
    {
        public override global::UnityEditor.ShaderGraph.SlotValueType valueType => default;
        public override global::UnityEditor.ShaderGraph.ConcreteSlotValueType concreteValueType => default;
        public override bool isDefaultValue => true;
        public override void AddDefaultProperty(global::UnityEditor.ShaderGraph.PropertyCollector properties, global::UnityEditor.ShaderGraph.GenerationMode generationMode) { }
        public override void CopyValuesFrom(global::UnityEditor.ShaderGraph.MaterialSlot foundSlot) { }
    }

    [global::System.Serializable]
    public partial class GradientShaderProperty : global::UnityEditor.ShaderGraph.Internal.AbstractShaderProperty<global::UnityEngine.Gradient>
    {
        public override global::UnityEditor.ShaderGraph.Internal.PropertyType propertyType => default;
    }

    [global::System.Serializable]
    public partial class GraphCompilationResult
    {
        public string[] codeSnippets;
        public int[] sharedCodeIndices;
        public global::UnityEditor.ShaderGraph.IntArray[] outputCodeIndices;
    }

    [global::System.Serializable]
    public partial class GraphInputData
    {
        public string referenceName;
        public bool isKeyword;
        public global::UnityEditor.ShaderGraph.Internal.PropertyType propertyType;
        public global::UnityEditor.ShaderGraph.KeywordType keywordType;
        public bool isCompoundProperty;
        public global::System.Collections.Generic.List<global::UnityEditor.ShaderGraph.SubPropertyData> subProperties;
    }

    public partial interface IControl
    {
        global::UnityEditor.ShaderGraph.Internal.ShaderGraphRequirements GetRequirements();
    }

    public partial interface IGeneratesBodyCode
    {
        void GenerateNodeCode(global::UnityEditor.ShaderGraph.ShaderStringBuilder sb, global::UnityEditor.ShaderGraph.GenerationMode generationMode);
    }

    public partial interface IGeneratesFunction
    {
        void GenerateNodeFunction(global::UnityEditor.ShaderGraph.FunctionRegistry registry, global::UnityEditor.ShaderGraph.GenerationMode generationMode);
    }

    [global::UnityEditor.ShaderGraph.GenerationAPI]
    public partial interface IHasMetadata
    {
        string identifier { get; }
        global::UnityEngine.ScriptableObject GetMetadataObject(global::UnityEditor.ShaderGraph.GraphDataReadOnly graph);
    }

    public partial interface IMayRequireNDCPosition
    {
        bool RequiresNDCPosition(global::UnityEditor.ShaderGraph.ShaderStageCapability stageCapability = (global::UnityEditor.ShaderGraph.ShaderStageCapability)3);
    }

    public partial interface IMayRequireScreenPosition
    {
        bool RequiresScreenPosition(global::UnityEditor.ShaderGraph.ShaderStageCapability stageCapability = (global::UnityEditor.ShaderGraph.ShaderStageCapability)3);
    }

    public partial interface IMaySupportVFX
    {
        bool CanSupportVFX();
        bool SupportsVFX();
    }

    public partial interface IRequiresData<T> where T : global::UnityEditor.ShaderGraph.Serialization.JsonObject
    {
        T data { get; set; }
    }

    [global::System.Serializable]
    public partial class IncludeDescriptor
    {
        [global::UnityEngine.SerializeField]
        private string _guid;
        [global::UnityEngine.SerializeField]
        private string _path;
        [global::UnityEngine.SerializeField]
        private global::UnityEditor.ShaderGraph.IncludeLocation _location;
        [global::UnityEngine.SerializeField]
        private bool _shouldIncludeWithPragmas;
    }

    [global::System.Serializable]
    [global::UnityEditor.ShaderGraph.GenerationAPI]
    public enum IncludeLocation
    {
        Pregraph = 0,
        Graph = 1,
        Postgraph = 2,
    }

    [global::System.Serializable]
    public partial class InspectorPreviewData
    {
        public global::UnityEditor.ShaderGraph.SerializableMesh serializedMesh;
        public bool preventRotation;
    }

    [global::UnityEditor.ShaderGraph.GenerationAPI]
    public enum InstancingOptions
    {
        RenderingLayer = 0,
        NoLightProbe = 1,
        NoLodFade = 2,
    }

    [global::System.Serializable]
    public partial class IntArray
    {
        public int[] array;
    }

    [global::UnityEditor.ShaderGraph.GenerationAPI]
    public enum KeywordDefinition
    {
        ShaderFeature = 0,
        MultiCompile = 1,
        Predefined = 2,
    }

    [global::System.Serializable]
    public partial class KeywordNode : global::UnityEditor.ShaderGraph.AbstractMaterialNode
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEditor.ShaderGraph.Serialization.JsonRef<global::UnityEditor.ShaderGraph.ShaderKeyword> m_Keyword;
    }

    [global::UnityEditor.ShaderGraph.GenerationAPI]
    public enum KeywordScope
    {
        Local = 0,
        Global = 1,
    }

    [global::UnityEditor.ShaderGraph.GenerationAPI]
    public enum KeywordShaderStage
    {
        Default = 0,
        Vertex = 1,
        Fragment = 2,
        Geometry = 4,
        Hull = 8,
        Domain = 16,
        RayTracing = 32,
        FragmentAndRaytracing = 34,
        VertexFragmentAndRaytracing = 35,
        All = 63,
    }

    [global::UnityEditor.ShaderGraph.GenerationAPI]
    public enum KeywordType
    {
        Boolean = 0,
        Enum = 1,
    }

    [global::System.Serializable]
    public partial class LegacyUnknownTypeNode : global::UnityEditor.ShaderGraph.AbstractMaterialNode
    {
        public string serializedType;
        public string serializedData;
    }

    [global::System.Serializable]
    public partial class Matrix2MaterialSlot : global::UnityEditor.ShaderGraph.MaterialSlot
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Matrix4x4 m_Value;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Matrix4x4 m_DefaultValue;
        public override global::UnityEditor.ShaderGraph.SlotValueType valueType => default;
        public override global::UnityEditor.ShaderGraph.ConcreteSlotValueType concreteValueType => default;
        public override bool isDefaultValue => true;
        public override void AddDefaultProperty(global::UnityEditor.ShaderGraph.PropertyCollector properties, global::UnityEditor.ShaderGraph.GenerationMode generationMode) { }
        public override void CopyValuesFrom(global::UnityEditor.ShaderGraph.MaterialSlot foundSlot) { }
    }

    [global::System.Serializable]
    public partial class Matrix2ShaderProperty : global::UnityEditor.ShaderGraph.MatrixShaderProperty
    {
    }

    [global::System.Serializable]
    public partial class Matrix3MaterialSlot : global::UnityEditor.ShaderGraph.MaterialSlot
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Matrix4x4 m_Value;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Matrix4x4 m_DefaultValue;
        public override global::UnityEditor.ShaderGraph.SlotValueType valueType => default;
        public override global::UnityEditor.ShaderGraph.ConcreteSlotValueType concreteValueType => default;
        public override bool isDefaultValue => true;
        public override void AddDefaultProperty(global::UnityEditor.ShaderGraph.PropertyCollector properties, global::UnityEditor.ShaderGraph.GenerationMode generationMode) { }
        public override void CopyValuesFrom(global::UnityEditor.ShaderGraph.MaterialSlot foundSlot) { }
    }

    [global::System.Serializable]
    public partial class Matrix3ShaderProperty : global::UnityEditor.ShaderGraph.MatrixShaderProperty
    {
    }

    [global::System.Serializable]
    public partial class Matrix4MaterialSlot : global::UnityEditor.ShaderGraph.MaterialSlot
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Matrix4x4 m_Value;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Matrix4x4 m_DefaultValue;
        public override global::UnityEditor.ShaderGraph.SlotValueType valueType => default;
        public override global::UnityEditor.ShaderGraph.ConcreteSlotValueType concreteValueType => default;
        public override bool isDefaultValue => true;
        public override void AddDefaultProperty(global::UnityEditor.ShaderGraph.PropertyCollector properties, global::UnityEditor.ShaderGraph.GenerationMode generationMode) { }
        public override void CopyValuesFrom(global::UnityEditor.ShaderGraph.MaterialSlot foundSlot) { }
    }

    [global::System.Serializable]
    public partial class Matrix4ShaderProperty : global::UnityEditor.ShaderGraph.MatrixShaderProperty
    {
    }

    [global::System.Serializable]
    public partial class MatrixShaderProperty : global::UnityEditor.ShaderGraph.Internal.AbstractShaderProperty<global::UnityEngine.Matrix4x4>
    {
        public override global::UnityEditor.ShaderGraph.Internal.PropertyType propertyType => global::UnityEditor.ShaderGraph.Internal.PropertyType.Matrix4;
    }

    [global::System.Serializable]
    public partial struct MinimalCategoryData
    {
        public string categoryName;
        public global::System.Collections.Generic.List<global::UnityEditor.ShaderGraph.GraphInputData> propertyDatas;
    }

    [global::System.Serializable]
    public partial class MinimalGraphData
    {
        [global::UnityEngine.SerializeField]
        private global::System.Collections.Generic.List<global::UnityEditor.Graphing.SerializationHelper.JSONSerializedElement> m_SerializableNodes;
    }

    [global::UnityEditor.ShaderGraph.GenerationAPI]
    public enum NormalDropOffSpace
    {
        Tangent = 0,
        Object = 1,
        World = 2,
    }

    [global::System.Serializable]
    public partial class NormalMaterialSlot : global::UnityEditor.ShaderGraph.SpaceMaterialSlot
    {
    }

    [global::UnityEditor.ShaderGraph.GenerationAPI]
    public partial struct PassDescriptor
    {
        public global::UnityEditor.ShaderGraph.AdditionalCommandCollection additionalCommands;
        public bool analyticDerivativesApplyEmulate;
        public bool analyticDerivativesEnabled;
        public global::UnityEditor.ShaderGraph.CustomInterpSubGen.Collection customInterpolators;
        public global::UnityEditor.ShaderGraph.DefineCollection defines;
        public string displayName;
        public global::UnityEditor.ShaderGraph.DependencyCollection fieldDependencies;
        public global::UnityEditor.ShaderGraph.IncludeCollection includes;
        public global::UnityEditor.ShaderGraph.KeywordCollection keywords;
        public string lightMode;
        public string passTemplatePath;
        public global::UnityEditor.ShaderGraph.PragmaCollection pragmas;
        public string referenceName;
        public global::UnityEditor.ShaderGraph.RenderStateCollection renderStates;
        public global::UnityEditor.ShaderGraph.FieldCollection requiredFields;
        public string[] sharedTemplateDirectories;
        public global::UnityEditor.ShaderGraph.StructCollection structs;
        public bool useInPreview;
        public global::UnityEditor.ShaderGraph.BlockFieldDescriptor[] validPixelBlocks;
        public global::UnityEditor.ShaderGraph.BlockFieldDescriptor[] validVertexBlocks;
        public bool virtualTextureFeedback;
        public bool Equals(global::UnityEditor.ShaderGraph.PassDescriptor other) { return default; }
    }

    [global::UnityEditor.ShaderGraph.GenerationAPI]
    public enum Platform
    {
        D3D11 = 0,
        GLCore = 1,
        GLES3 = 2,
        Metal = 3,
        Vulkan = 4,
        D3D9 = 5,
        XboxOne = 6,
        GameCoreXboxOne = 7,
        GameCoreXboxSeries = 8,
        Playstation = 9,
        Switch = 10,
        PS5 = 11,
        Switch2 = 12,
    }

    [global::System.Serializable]
    public partial class PositionMaterialSlot : global::UnityEditor.ShaderGraph.SpaceMaterialSlot
    {
    }

    [global::UnityEditor.ShaderGraph.GenerationAPI]
    public partial struct PragmaDescriptor
    {
        public string value;
    }

    public enum PreviewMode
    {
        Inherit = 0,
        Preview2D = 1,
        Preview3D = 2,
    }

    [global::System.Serializable]
    public partial class PropertyConnectionStateMaterialSlot : global::UnityEditor.ShaderGraph.MaterialSlot
    {
        public override global::UnityEditor.ShaderGraph.SlotValueType valueType => default;
        public override global::UnityEditor.ShaderGraph.ConcreteSlotValueType concreteValueType => default;
        public override bool isDefaultValue => true;
        public override void AddDefaultProperty(global::UnityEditor.ShaderGraph.PropertyCollector properties, global::UnityEditor.ShaderGraph.GenerationMode generationMode) { }
        public override void CopyValuesFrom(global::UnityEditor.ShaderGraph.MaterialSlot foundSlot) { }
    }

    [global::System.Serializable]
    public partial class PropertyNode : global::UnityEditor.ShaderGraph.AbstractMaterialNode
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEditor.ShaderGraph.Serialization.JsonRef<global::UnityEditor.ShaderGraph.Internal.AbstractShaderProperty> m_Property;
    }

    public partial class RedirectNode : global::UnityEditor.Experimental.GraphView.Node
    {
        public RedirectNode() { }
    }

    [global::UnityEditor.ShaderGraph.GenerationAPI]
    public enum RenderQueue
    {
        Background = 0,
        Geometry = 1,
        Transparent = 2,
        Overlay = 3,
        AlphaTest = 4,
    }

    [global::UnityEditor.ShaderGraph.GenerationAPI]
    public partial struct RenderStateDescriptor
    {
        public global::UnityEditor.ShaderGraph.RenderStateType type;
        public string value;
    }

    [global::UnityEditor.ShaderGraph.GenerationAPI]
    public enum RenderType
    {
        Opaque = 0,
        Transparent = 1,
        TransparentCutout = 2,
        Background = 3,
        Overlay = 4,
    }

    internal partial class SampleVirtualTextureNode : global::UnityEditor.ShaderGraph.AbstractMaterialNode
    {
    }

    [global::System.Serializable]
    public partial class SamplerStateMaterialSlot : global::UnityEditor.ShaderGraph.MaterialSlot
    {
        [global::UnityEngine.SerializeField]
        private bool m_BareResource;
        public override global::UnityEditor.ShaderGraph.SlotValueType valueType => default;
        public override global::UnityEditor.ShaderGraph.ConcreteSlotValueType concreteValueType => default;
        public override bool isDefaultValue => true;
        public override void AddDefaultProperty(global::UnityEditor.ShaderGraph.PropertyCollector properties, global::UnityEditor.ShaderGraph.GenerationMode generationMode) { }
        public override void CopyValuesFrom(global::UnityEditor.ShaderGraph.MaterialSlot foundSlot) { }
    }

    public enum ScreenSpaceType
    {
        Default = 0,
        Raw = 1,
        Center = 2,
        Tiled = 3,
        Pixel = 4,
    }

    public partial class SearchWindowAdapter : global::UnityEditor.Searcher.SearcherAdapter
    {
        public override bool HasDetailsPanel => default;
        public SearchWindowAdapter(string title) : base(title) { }
        public override global::UnityEditor.Searcher.SearcherItem OnSearchResultsFilter(global::System.Collections.Generic.IEnumerable<global::UnityEditor.Searcher.SearcherItem> searchResults, string searchQuery) { return default; }
    }

    [global::System.Serializable]
    public partial struct SerializableGuid : global::UnityEngine.ISerializationCallbackReceiver
    {
        [global::UnityEngine.SerializeField]
        private string m_GuidSerialized;
        public void OnBeforeSerialize() { }
        public void OnAfterDeserialize() { }
    }

    [global::System.Serializable]
    public partial class SerializableMesh : global::UnityEngine.ISerializationCallbackReceiver
    {
        [global::System.Serializable]
        public partial class MeshHelper
        {
            public global::UnityEngine.Mesh mesh;
        }
        [global::UnityEngine.SerializeField]
        private string m_SerializedMesh;
        [global::UnityEngine.SerializeField]
        private string m_Guid;
        public virtual void OnBeforeSerialize() { }
        public virtual void OnAfterDeserialize() { }
    }

    [global::System.Serializable]
    public partial class ShaderDropdown : global::UnityEditor.ShaderGraph.Internal.ShaderInput
    {
        [global::UnityEngine.SerializeField]
        private global::System.Collections.Generic.List<global::UnityEditor.ShaderGraph.DropdownEntry> m_Entries;
        [global::UnityEngine.SerializeField]
        private int m_Value;
    }

    [global::System.Serializable]
    public partial class ShaderKeyword : global::UnityEditor.ShaderGraph.Internal.ShaderInput
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEditor.ShaderGraph.KeywordType m_KeywordType;
        [global::UnityEngine.SerializeField]
        private global::UnityEditor.ShaderGraph.KeywordDefinition m_KeywordDefinition;
        [global::UnityEngine.SerializeField]
        private global::UnityEditor.ShaderGraph.KeywordScope m_KeywordScope;
        [global::UnityEngine.SerializeField]
        private global::UnityEditor.ShaderGraph.KeywordShaderStage m_KeywordStages;
        [global::UnityEngine.SerializeField]
        private global::System.Collections.Generic.List<global::UnityEditor.ShaderGraph.KeywordEntry> m_Entries;
        [global::UnityEngine.SerializeField]
        private int m_Value;
        [global::UnityEngine.SerializeField]
        private bool m_IsEditable;
    }

    [global::UnityEditor.ShaderGraph.GenerationAPI]
    public enum ShaderModel
    {
        Target20 = 0,
        Target25 = 1,
        Target30 = 2,
        Target35 = 3,
        Target40 = 4,
        Target45 = 5,
        Target46 = 6,
        Target50 = 7,
    }

    public enum ShaderStage
    {
        Vertex = 1,
        Fragment = 2,
    }

    [global::System.Flags]
    public enum ShaderStageCapability
    {
        None = 0,
        Vertex = 1,
        Fragment = 2,
        All = 3,
    }

    [global::UnityEditor.ShaderGraph.GenerationAPI]
    public enum ShaderValueType
    {
        Boolean = 0,
        Float = 1,
        Float2 = 2,
        Float3 = 3,
        Float4 = 4,
        Matrix2 = 5,
        Matrix3 = 6,
        Matrix4 = 7,
        Integer = 8,
        Uint = 9,
        Uint4 = 10,
    }

    [global::System.Serializable]
    public partial class SlotCapability
    {
        public string slotName;
        public global::UnityEditor.ShaderGraph.ShaderStageCapability capabilities;
    }

    [global::System.Serializable]
    public partial class SlotDependencyPair
    {
        public string inputSlotName;
        public string outputSlotName;
    }

    [global::System.Serializable]
    public partial class SpaceMaterialSlot : global::UnityEditor.ShaderGraph.Vector3MaterialSlot
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEditor.ShaderGraph.Internal.CoordinateSpace m_Space;
    }

    [global::System.Serializable]
    public partial class StickyNoteData : global::UnityEditor.ShaderGraph.Serialization.JsonObject
    {
        [global::UnityEngine.SerializeField]
        private string m_Title;
        [global::UnityEngine.SerializeField]
        private string m_Content;
        [global::UnityEngine.SerializeField]
        private int m_TextSize;
        [global::UnityEngine.SerializeField]
        private int m_Theme;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rect m_Position;
        [global::UnityEngine.SerializeField]
        private global::UnityEditor.ShaderGraph.Serialization.JsonRef<global::UnityEditor.ShaderGraph.GroupData> m_Group;
    }

    [global::UnityEditor.ShaderGraph.GenerationAPI]
    public partial struct StructDescriptor
    {
        public global::UnityEditor.ShaderGraph.FieldDescriptor[] fields;
        public string name;
        public bool packFields;
        public bool populateWithCustomInterpolators;
    }

    [global::UnityEditor.ShaderGraph.GenerationAPI]
    public enum StructFieldOptions
    {
        Static = 0,
        Optional = 1,
        Generated = 2,
    }

    public partial class SubGraphNode : global::UnityEditor.ShaderGraph.AbstractMaterialNode
    {
        [global::System.Serializable]
        public partial class AssetReference
        {
            public long fileID;
            public string guid;
            public int type;
        }
        [global::System.Serializable]
        public partial class MinimalSubGraphNode
        {
            [global::UnityEngine.SerializeField]
            private string m_SerializedSubGraph;
        }
        [global::System.Serializable]
        public partial class SubGraphAssetReference
        {
            public global::UnityEditor.ShaderGraph.SubGraphNode.AssetReference subGraph;
        }
        [global::System.Serializable]
        public partial class SubGraphHelper
        {
            public global::UnityEditor.ShaderGraph.SubGraphAsset subGraph;
        }
    }

    internal partial class SubGraphOutputNode : global::UnityEditor.ShaderGraph.AbstractMaterialNode
    {
    }

    [global::System.Serializable]
    public partial class SubPropertyData
    {
        public string referenceName;
        public global::UnityEditor.ShaderGraph.Internal.PropertyType propertyType;
    }

    [global::UnityEditor.ShaderGraph.GenerationAPI]
    public partial struct SubShaderDescriptor
    {
        public string CanUseSpriteAtlas;
        public string IgnoreProjector;
        public string PreviewType;
        public string additionalShaderID;
        public string customTags;
        public string disableBatchingTag;
        public bool generatesPreview;
        public global::UnityEditor.ShaderGraph.PassCollection passes;
        public string pipelineTag;
        public string renderQueue;
        public string renderType;
        public string shaderCustomEditor;
        public global::System.Collections.Generic.List<global::UnityEditor.ShaderGraph.ShaderCustomEditor> shaderCustomEditors;
        public global::System.Collections.Generic.List<global::UnityEditor.ShaderGraph.ShaderDependency> shaderDependencies;
        public string shaderFallback;
        public global::System.Collections.Generic.List<string> usePassList;
    }

    [global::System.Serializable]
    public partial class TangentMaterialSlot : global::UnityEditor.ShaderGraph.SpaceMaterialSlot
    {
    }

    [global::System.Serializable]
    public partial class Texture2DArrayInputMaterialSlot : global::UnityEditor.ShaderGraph.Texture2DArrayMaterialSlot
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEditor.ShaderGraph.Internal.SerializableTextureArray m_TextureArray;
        public override global::UnityEditor.ShaderGraph.SlotValueType valueType => default;
        public override global::UnityEditor.ShaderGraph.ConcreteSlotValueType concreteValueType => default;
        public override bool isDefaultValue => true;
        public override void AddDefaultProperty(global::UnityEditor.ShaderGraph.PropertyCollector properties, global::UnityEditor.ShaderGraph.GenerationMode generationMode) { }
        public override void CopyValuesFrom(global::UnityEditor.ShaderGraph.MaterialSlot foundSlot) { }
    }

    [global::System.Serializable]
    public partial class Texture2DArrayMaterialSlot : global::UnityEditor.ShaderGraph.MaterialSlot
    {
        [global::UnityEngine.SerializeField]
        private bool m_BareResource;
        public override global::UnityEditor.ShaderGraph.SlotValueType valueType => default;
        public override global::UnityEditor.ShaderGraph.ConcreteSlotValueType concreteValueType => default;
        public override bool isDefaultValue => true;
        public override void AddDefaultProperty(global::UnityEditor.ShaderGraph.PropertyCollector properties, global::UnityEditor.ShaderGraph.GenerationMode generationMode) { }
        public override void CopyValuesFrom(global::UnityEditor.ShaderGraph.MaterialSlot foundSlot) { }
    }

    [global::System.Serializable]
    public partial class Texture2DInputMaterialSlot : global::UnityEditor.ShaderGraph.Texture2DMaterialSlot
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEditor.ShaderGraph.Internal.SerializableTexture m_Texture;
        [global::UnityEngine.SerializeField]
        private global::UnityEditor.ShaderGraph.Internal.Texture2DShaderProperty.DefaultType m_DefaultType;
    }

    [global::System.Serializable]
    public partial class Texture3DInputMaterialSlot : global::UnityEditor.ShaderGraph.Texture3DMaterialSlot
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEditor.ShaderGraph.Internal.SerializableTexture m_Texture;
        public override global::UnityEditor.ShaderGraph.SlotValueType valueType => default;
        public override global::UnityEditor.ShaderGraph.ConcreteSlotValueType concreteValueType => default;
        public override bool isDefaultValue => true;
        public override void AddDefaultProperty(global::UnityEditor.ShaderGraph.PropertyCollector properties, global::UnityEditor.ShaderGraph.GenerationMode generationMode) { }
        public override void CopyValuesFrom(global::UnityEditor.ShaderGraph.MaterialSlot foundSlot) { }
    }

    [global::System.Serializable]
    public partial class Texture3DMaterialSlot : global::UnityEditor.ShaderGraph.MaterialSlot
    {
        [global::UnityEngine.SerializeField]
        private bool m_BareResource;
        public override global::UnityEditor.ShaderGraph.SlotValueType valueType => default;
        public override global::UnityEditor.ShaderGraph.ConcreteSlotValueType concreteValueType => default;
        public override bool isDefaultValue => true;
        public override void AddDefaultProperty(global::UnityEditor.ShaderGraph.PropertyCollector properties, global::UnityEditor.ShaderGraph.GenerationMode generationMode) { }
        public override void CopyValuesFrom(global::UnityEditor.ShaderGraph.MaterialSlot foundSlot) { }
    }

    [global::System.Serializable]
    public partial struct TextureSamplerState
    {
        public enum FilterMode { Linear = 0, Point = 1, Trilinear = 2 }
        public enum WrapMode { Repeat = 0, Clamp = 1, Mirror = 2, MirrorOnce = 3 }
        public enum Anisotropic { None = 0, x2 = 1, x4 = 2, x8 = 3, x16 = 4 }
        [global::UnityEngine.SerializeField]
        private global::UnityEditor.ShaderGraph.TextureSamplerState.FilterMode m_filter;
        [global::UnityEngine.SerializeField]
        private global::UnityEditor.ShaderGraph.TextureSamplerState.WrapMode m_wrap;
        [global::UnityEngine.SerializeField]
        private global::UnityEditor.ShaderGraph.TextureSamplerState.Anisotropic m_anisotropic;
    }

    [global::System.Serializable]
    public partial class UVMaterialSlot : global::UnityEditor.ShaderGraph.Vector2MaterialSlot
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEditor.ShaderGraph.Internal.UVChannel m_Channel;
    }

    [global::System.Serializable]
    public partial class VertexColorMaterialSlot : global::UnityEditor.ShaderGraph.Vector4MaterialSlot
    {
        public override global::UnityEditor.ShaderGraph.SlotValueType valueType => default;
        public override global::UnityEditor.ShaderGraph.ConcreteSlotValueType concreteValueType => default;
        public override bool isDefaultValue => true;
        public override void AddDefaultProperty(global::UnityEditor.ShaderGraph.PropertyCollector properties, global::UnityEditor.ShaderGraph.GenerationMode generationMode) { }
        public override void CopyValuesFrom(global::UnityEditor.ShaderGraph.MaterialSlot foundSlot) { }
    }

    [global::System.Serializable]
    public partial class ViewDirectionMaterialSlot : global::UnityEditor.ShaderGraph.SpaceMaterialSlot
    {
    }

    [global::System.Serializable]
    public partial class VirtualTextureInputMaterialSlot : global::UnityEditor.ShaderGraph.VirtualTextureMaterialSlot
    {
        public override global::UnityEditor.ShaderGraph.SlotValueType valueType => default;
        public override global::UnityEditor.ShaderGraph.ConcreteSlotValueType concreteValueType => default;
        public override bool isDefaultValue => true;
        public override void AddDefaultProperty(global::UnityEditor.ShaderGraph.PropertyCollector properties, global::UnityEditor.ShaderGraph.GenerationMode generationMode) { }
        public override void CopyValuesFrom(global::UnityEditor.ShaderGraph.MaterialSlot foundSlot) { }
    }

    [global::System.Serializable]
    public partial class VirtualTextureMaterialSlot : global::UnityEditor.ShaderGraph.MaterialSlot
    {
        public override global::UnityEditor.ShaderGraph.SlotValueType valueType => default;
        public override global::UnityEditor.ShaderGraph.ConcreteSlotValueType concreteValueType => default;
        public override bool isDefaultValue => true;
        public override void AddDefaultProperty(global::UnityEditor.ShaderGraph.PropertyCollector properties, global::UnityEditor.ShaderGraph.GenerationMode generationMode) { }
        public override void CopyValuesFrom(global::UnityEditor.ShaderGraph.MaterialSlot foundSlot) { }
    }

    [global::System.Serializable]
    public partial class VirtualTextureShaderProperty : global::UnityEditor.ShaderGraph.Internal.AbstractShaderProperty<global::UnityEditor.ShaderGraph.Internal.SerializableVirtualTexture>
    {
        public override global::UnityEditor.ShaderGraph.Internal.PropertyType propertyType => default;
    }

    [global::UnityEditor.ShaderGraph.GenerationAPI]
    public enum ZTest
    {
        Less = 0,
        Greater = 1,
        LEqual = 2,
        GEqual = 3,
        Equal = 4,
        NotEqual = 5,
        Always = 6,
    }

    [global::UnityEditor.ShaderGraph.GenerationAPI]
    public enum ZWrite
    {
        On = 0,
        Off = 1,
    }

}
