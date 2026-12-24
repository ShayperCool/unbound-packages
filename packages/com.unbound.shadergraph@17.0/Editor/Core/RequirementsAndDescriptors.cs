using System;
using System.Collections.Generic;
using UnityEditor.ShaderGraph.Internal;
using UnityEditor.ShaderGraph.Serialization;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEditor.ShaderGraph.Internal
{
    [Serializable]
    public partial struct ShaderGraphRequirements
    {
        [SerializeField] private NeededCoordinateSpace m_RequiresNormal;
        [SerializeField] private NeededCoordinateSpace m_RequiresBitangent;
        [SerializeField] private NeededCoordinateSpace m_RequiresTangent;
        [SerializeField] private NeededCoordinateSpace m_RequiresViewDir;
        [SerializeField] private NeededCoordinateSpace m_RequiresPosition;
        [SerializeField] private NeededCoordinateSpace m_RequiresPositionPredisplacement;
        [SerializeField] private bool m_RequiresScreenPosition;
        [SerializeField] private bool m_RequiresNDCPosition;
        [SerializeField] private bool m_RequiresPixelPosition;
        [SerializeField] private bool m_RequiresVertexColor;
        [SerializeField] private bool m_RequiresFaceSign;
        [SerializeField] private List<UVChannel> m_RequiresMeshUVs;
        [SerializeField] private bool m_RequiresDepthTexture;
        [SerializeField] private bool m_RequiresCameraOpaqueTexture;
        [SerializeField] private bool m_RequiresTime;
        [SerializeField] private bool m_RequiresVertexSkinning;
        [SerializeField] private bool m_RequiresVertexID;
        [SerializeField] private bool m_RequiresInstanceID;
        [SerializeField] private List<UVChannel> m_RequiresMeshUVDerivatives;
        [NonSerialized] private List<NeededTransform> m_RequiresTransforms;

        public NeededCoordinateSpace requiresNormal => m_RequiresNormal;
        public NeededCoordinateSpace requiresBitangent => m_RequiresBitangent;
        public NeededCoordinateSpace requiresTangent => m_RequiresTangent;
        public NeededCoordinateSpace requiresViewDir => m_RequiresViewDir;
        public NeededCoordinateSpace requiresPosition => m_RequiresPosition;
        public NeededCoordinateSpace requiresPositionPredisplacement => m_RequiresPositionPredisplacement;
        public bool requiresScreenPosition => m_RequiresScreenPosition;
        public bool requiresNDCPosition => m_RequiresNDCPosition;
        public bool requiresPixelPosition => m_RequiresPixelPosition;
        public bool requiresVertexColor => m_RequiresVertexColor;
        public bool requiresFaceSign => m_RequiresFaceSign;
        public List<UVChannel> requiresMeshUVs => m_RequiresMeshUVs;
        public bool requiresDepthTexture => m_RequiresDepthTexture;
        public bool requiresCameraOpaqueTexture => m_RequiresCameraOpaqueTexture;
        public bool requiresTime => m_RequiresTime;
        public bool requiresVertexSkinning => m_RequiresVertexSkinning;
        public bool requiresVertexID => m_RequiresVertexID;
        public bool requiresInstanceID => m_RequiresInstanceID;
        public List<UVChannel> requiresMeshUVDerivatives => m_RequiresMeshUVDerivatives;
        public List<NeededTransform> requiresTransforms => m_RequiresTransforms;
    }
}

namespace UnityEditor.ShaderGraph.Serialization
{
    [Serializable]
    public partial class JsonObject : ISerializationCallbackReceiver
    {
        public delegate void VersionChange(int newVersion);

        public static readonly string emptyObjectId = string.Empty;

        [SerializeField] protected int m_SGVersion;
        [SerializeField] private string m_Type;
        [SerializeField] private string m_ObjectId;

        protected internal Action onAfterVersionChange;
        protected internal VersionChange onBeforeVersionChange;

        public JsonObject()
        {
            m_SGVersion = latestVersion;
            m_Type = GetType().FullName;
            m_ObjectId = Guid.NewGuid().ToString("N");
        }

        public virtual int latestVersion => 0;

        public string objectId => m_ObjectId;

        internal void OverrideObjectId(string newObjectId) => m_ObjectId = newObjectId;

        public bool objectIdIsEmpty => string.IsNullOrEmpty(m_ObjectId);

        public virtual int sgVersion
        {
            get => m_SGVersion;
            set => m_SGVersion = value;
        }

        public void ChangeVersion(int newVersion)
        {
            if (m_SGVersion == newVersion)
                return;
            onBeforeVersionChange?.Invoke(newVersion);
            m_SGVersion = newVersion;
            onAfterVersionChange?.Invoke();
        }

        public virtual T CastTo<T>() where T : JsonObject => this as T;

        public virtual void Deserailize(string typeInfo, string jsonData)
        {
            if (!string.IsNullOrEmpty(jsonData))
                JsonUtility.FromJsonOverwrite(jsonData, this);
        }

        public virtual string Serialize()
        {
            OnBeforeSerialize();
            return JsonUtility.ToJson(this, true);
        }

        public virtual void OnBeforeSerialize()
        {
            m_Type = GetType().FullName;
            if (string.IsNullOrEmpty(m_ObjectId))
                m_ObjectId = Guid.NewGuid().ToString("N");
        }

        void ISerializationCallbackReceiver.OnBeforeSerialize() => OnBeforeSerialize();

        public virtual void OnBeforeDeserialize() { }
        public virtual void OnAfterDeserialize() { }
        public virtual void OnAfterDeserialize(string json) { }
        public virtual void OnAfterMultiDeserialize(string json) { }
    }
}

namespace UnityEditor.ShaderGraph
{
    [GenerationAPI]
    public partial class FieldDescriptor
    {
        public string tag { get; }
        public string name { get; }
        public string define { get; }
        public string type { get; }
        public string semantic { get; }
        public string preprocessor { get; }
        public StructFieldOptions subscriptOptions { get; }
        public string interpolation { get; }
        public int vectorCount { get; }

        protected FieldDescriptor() { }

        public FieldDescriptor(string tag, string name, string define)
            : this(tag, name, define, string.Empty, string.Empty, string.Empty, StructFieldOptions.Static, string.Empty)
        {
        }

        public FieldDescriptor(
            string tag,
            string name,
            string define,
            string type,
            string semantic = "",
            string preprocessor = "",
            StructFieldOptions subscriptOptions = StructFieldOptions.Static,
            string interpolation = "")
        {
            this.tag = tag;
            this.name = name;
            this.define = define;
            this.type = type;
            this.semantic = semantic;
            this.preprocessor = preprocessor;
            this.subscriptOptions = subscriptOptions;
            this.interpolation = interpolation;
            this.vectorCount = InferVectorCount(type);
        }

        public FieldDescriptor(
            string tag,
            string name,
            string define,
            ShaderValueType type,
            string semantic = "",
            string preprocessor = "",
            StructFieldOptions subscriptOptions = StructFieldOptions.Static,
            string interpolation = "")
            : this(tag, name, define, ShaderValueTypeToHlsl(type), semantic, preprocessor, subscriptOptions, interpolation)
        {
        }

        private static string ShaderValueTypeToHlsl(ShaderValueType t)
        {
            switch (t)
            {
                case ShaderValueType.Boolean: return "bool";
                case ShaderValueType.Float: return "float";
                case ShaderValueType.Float2: return "float2";
                case ShaderValueType.Float3: return "float3";
                case ShaderValueType.Float4: return "float4";
                case ShaderValueType.Matrix2: return "float2x2";
                case ShaderValueType.Matrix3: return "float3x3";
                case ShaderValueType.Matrix4: return "float4x4";
                case ShaderValueType.Integer: return "int";
                case ShaderValueType.Uint: return "uint";
                case ShaderValueType.Uint4: return "uint4";
                default: return "float";
            }
        }

        private static int InferVectorCount(string hlslType)
        {
            if (string.IsNullOrEmpty(hlslType)) return 0;
            char last = hlslType[hlslType.Length - 1];
            if (last >= '1' && last <= '4')
                return last - '0';
            return 1;
        }
    }

    [GenerationAPI]
    public partial class BlockFieldDescriptor : FieldDescriptor
    {
        public string displayName { get; }
        public IControl control { get; }
        public ShaderStage shaderStage { get; }
        public bool isHidden { get; }
        public bool isUnknown { get; }
        public bool isCustom { get; }

        protected BlockFieldDescriptor() { }

        public BlockFieldDescriptor(
            string tag,
            string referenceName,
            string displayName,
            string define,
            IControl control,
            ShaderStage shaderStage,
            bool isHidden = false,
            bool isUnknown = false,
            bool isCustom = false)
            : base(tag, referenceName, define)
        {
            this.displayName = displayName;
            this.control = control;
            this.shaderStage = shaderStage;
            this.isHidden = isHidden;
            this.isUnknown = isUnknown;
            this.isCustom = isCustom;
        }

        public BlockFieldDescriptor(
            string tag,
            string referenceName,
            string define,
            IControl control,
            ShaderStage shaderStage,
            bool isHidden = false,
            bool isUnknown = false,
            bool isCustom = false)
            : this(tag, referenceName, referenceName, define, control, shaderStage, isHidden, isUnknown, isCustom)
        {
        }
    }

    [GenerationAPI]
    public partial class FieldCondition
    {
        public FieldDescriptor field { get; }
        public bool condition { get; }

        public FieldCondition(FieldDescriptor field, bool condition)
        {
            this.field = field;
            this.condition = condition;
        }
    }

    [GenerationAPI]
    public partial struct FieldDependency
    {
        public FieldDescriptor field;
        public FieldDescriptor dependsOn;

        public FieldDependency(FieldDescriptor field, FieldDescriptor dependsOn)
        {
            this.field = field;
            this.dependsOn = dependsOn;
        }
    }

    [Serializable]
    [GenerationAPI]
    public partial struct KeywordEntry
    {
        public int id;
        public string displayName;
        public string referenceName;

        public KeywordEntry(string displayName, string referenceName)
        {
            id = 0;
            this.displayName = displayName;
            this.referenceName = referenceName;
        }
    }

    [GenerationAPI]
    public partial struct KeywordDescriptor
    {
        public string displayName;
        public string referenceName;
        public KeywordType type;
        public KeywordDefinition definition;
        public KeywordScope scope;
        public KeywordShaderStage stages;
        public int value;
        public KeywordEntry[] entries;

        public void AppendKeywordDeclarationStrings(ShaderStringBuilder builder)
        {
            if (builder == null || string.IsNullOrEmpty(referenceName))
                return;

            string directive;
            switch (definition)
            {
                case KeywordDefinition.ShaderFeature:
                    directive = scope == KeywordScope.Local ? "#pragma shader_feature_local" : "#pragma shader_feature";
                    break;
                case KeywordDefinition.MultiCompile:
                    directive = scope == KeywordScope.Local ? "#pragma multi_compile_local" : "#pragma multi_compile";
                    break;
                default:
                    return;
            }

            if (stages == KeywordShaderStage.Vertex) directive += "_vertex";
            else if (stages == KeywordShaderStage.Fragment) directive += "_fragment";

            if (type == KeywordType.Boolean)
            {
                builder.AppendLine($"{directive} _ {referenceName}");
            }
            else if (type == KeywordType.Enum && entries != null && entries.Length > 0)
            {
                var sb = new System.Text.StringBuilder(directive);
                for (int i = 0; i < entries.Length; i++)
                {
                    string entryRef = entries[i].referenceName;
                    if (!string.IsNullOrEmpty(entryRef))
                        sb.Append(' ').Append(referenceName).Append('_').Append(entryRef);
                }
                builder.AppendLine(sb.ToString());
            }
        }
    }

    public partial struct NeededTransform
    {
        public NeededCoordinateSpace from;
        public NeededCoordinateSpace to;

        public NeededTransform(NeededCoordinateSpace from, NeededCoordinateSpace to)
        {
            this.from = from;
            this.to = to;
        }

        public static NeededTransform None => new NeededTransform(NeededCoordinateSpace.None, NeededCoordinateSpace.None);
        public static NeededTransform ObjectToWorld => new NeededTransform(NeededCoordinateSpace.Object, NeededCoordinateSpace.World);
        public static NeededTransform WorldToObject => new NeededTransform(NeededCoordinateSpace.World, NeededCoordinateSpace.Object);
    }

    [Serializable]
    public abstract partial class Target : JsonObject
    {
        public string displayName { get; set; }
        public bool isHidden { get; set; }
        public virtual object saveContext => null;

        public virtual void CollectShaderProperties(PropertyCollector collector, GenerationMode generationMode) { }

        public virtual bool DerivativeModificationCallback(
            out string dstGraphFunctions,
            out string dstGraphPixel,
            out bool[] adjustedUvDerivs,
            string primaryShaderName,
            string passName,
            string propStr,
            string surfaceDescStr,
            string graphFuncStr,
            string graphPixelStr,
            List<string> customFuncs,
            bool applyEmulatedDerivatives)
        {
            dstGraphFunctions = graphFuncStr;
            dstGraphPixel = graphPixelStr;
            adjustedUvDerivs = null;
            return false;
        }

        public abstract void GetActiveBlocks(ref TargetActiveBlockContext context);
        public abstract void GetFields(ref TargetFieldContext context);
        public abstract void GetPropertiesGUI(ref TargetPropertyGUIContext context, Action onChange, Action<string> registerUndo);
        public abstract bool IsActive();
        public virtual bool IsNodeAllowedByTarget(Type nodeType) => true;
        internal virtual bool ignoreCustomInterpolators => true;
        internal virtual int padCustomInterpolatorLimit => 4;
        internal virtual bool prefersSpritePreview => false;
        public virtual void ProcessPreviewMaterial(Material material) { }
        public abstract void Setup(ref TargetSetupContext context);
        public abstract bool WorksWithSRP(RenderPipelineAsset scriptableRenderPipeline);
    }

    [Serializable]
    public abstract partial class SubTarget : JsonObject
    {
        public string displayName { get; set; }
        public bool isHidden { get; set; }
        public virtual object saveContext => null;
        public Target target { get; set; }

        public virtual void CollectShaderProperties(PropertyCollector collector, GenerationMode generationMode) { }
        public abstract void GetActiveBlocks(ref TargetActiveBlockContext context);
        public abstract void GetFields(ref TargetFieldContext context);
        public abstract void GetPropertiesGUI(ref TargetPropertyGUIContext context, Action onChange, Action<string> registerUndo);
        public abstract bool IsActive();
        public virtual bool IsNodeAllowedBySubTarget(Type nodeType) => true;
        internal virtual void OnAfterParentTargetDeserialized() { }
        public virtual void ProcessPreviewMaterial(Material material) { }
        public abstract void Setup(ref TargetSetupContext context);
    }

    [Serializable]
    public abstract partial class SubTarget<T> : SubTarget where T : Target
    {
        public new T target
        {
            get => base.target as T;
            set => base.target = value;
        }
    }

    public readonly partial struct GraphDataReadOnly
    {
        private readonly GraphData m_Graph;

        public GraphDataReadOnly(GraphData graph)
        {
            m_Graph = graph;
        }

        public bool AnyVertexAnimationActive() => m_Graph != null && m_Graph.vertexContext != null;
        public bool IsVFXCompatible() => m_Graph != null && m_Graph.hasVFXCompatibleTarget;
    }

    public partial class ShaderKeyword
    {
        internal KeywordType keywordType
        {
            get => m_KeywordType;
            set => m_KeywordType = value;
        }

        internal KeywordDefinition keywordDefinition
        {
            get => m_KeywordDefinition;
            set => m_KeywordDefinition = value;
        }

        internal KeywordScope keywordScope
        {
            get => m_KeywordScope;
            set => m_KeywordScope = value;
        }

        internal KeywordShaderStage keywordStages
        {
            get => m_KeywordStages;
            set => m_KeywordStages = value;
        }

        internal List<KeywordEntry> entries
        {
            get => m_Entries ?? (m_Entries = new List<KeywordEntry>());
            set => m_Entries = value;
        }

        internal int value
        {
            get => m_Value;
            set => m_Value = value;
        }

        internal bool isEditable
        {
            get => m_IsEditable;
            set => m_IsEditable = value;
        }

        internal bool isBuiltIn => m_KeywordDefinition == KeywordDefinition.Predefined;
    }

    internal static class ShaderValueTypeExtensions
    {
        public static string ToShaderString(this ShaderValueType type, string precisionToken = "float")
        {
            string p = string.IsNullOrEmpty(precisionToken) ? "float" : precisionToken;
            switch (type)
            {
                case ShaderValueType.Boolean: return "bool";
                case ShaderValueType.Float: return p;
                case ShaderValueType.Float2: return p + "2";
                case ShaderValueType.Float3: return p + "3";
                case ShaderValueType.Float4: return p + "4";
                case ShaderValueType.Matrix2: return p + "2x2";
                case ShaderValueType.Matrix3: return p + "3x3";
                case ShaderValueType.Matrix4: return p + "4x4";
                case ShaderValueType.Integer: return "int";
                case ShaderValueType.Uint: return "uint";
                case ShaderValueType.Uint4: return "uint4";
                default: return p;
            }
        }

        public static string ToShaderString(this ShaderValueType type, ConcretePrecision precision)
            => ToShaderString(type, precision == ConcretePrecision.Half ? "half" : "float");
    }

    internal static class TargetExtensions
    {
        internal static bool SupportsVFX(this Target target)
        {
            if (target is VFXTarget)
                return true;
            if (target is IMaySupportVFX vfx)
                return vfx.SupportsVFX();
            return false;
        }
    }

    internal class GenericShaderGraphMaterialGUI : ShaderGUI
    {
        protected MaterialProperty[] properties;

        public override void OnGUI(MaterialEditor materialEditor, MaterialProperty[] properties)
        {
            this.properties = properties;
            base.OnGUI(materialEditor, properties);
        }
    }
}
