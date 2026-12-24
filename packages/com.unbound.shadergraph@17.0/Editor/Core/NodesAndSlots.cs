using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor.Graphing;
using UnityEditor.ShaderGraph;
using UnityEditor.ShaderGraph.Drawing.Colors;
using UnityEditor.ShaderGraph.Internal;
using UnityEditor.ShaderGraph.Serialization;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnityEditor.Graphing
{
    [Serializable]
    public struct DrawState
    {
        [SerializeField] private bool m_Expanded;
        [SerializeField] private Rect m_Position;

        public bool expanded { get => m_Expanded; set => m_Expanded = value; }
        public Rect position { get => m_Position; set => m_Position = value; }
    }

    [Serializable]
    public struct SlotReference : IEquatable<SlotReference>
    {
        [SerializeField] private JsonRef<AbstractMaterialNode> m_Node;
        [SerializeField] private int m_SlotId;

        public SlotReference(AbstractMaterialNode node, int slotId)
        {
            m_Node = node;
            m_SlotId = slotId;
        }

        public AbstractMaterialNode node => m_Node.value;
        public int slotId => m_SlotId;

        public bool Equals(SlotReference other) => ReferenceEquals(node, other.node) && m_SlotId == other.m_SlotId;
        public override bool Equals(object obj) => obj is SlotReference other && Equals(other);
        public override int GetHashCode() => ((node != null ? node.GetHashCode() : 0) * 397) ^ m_SlotId;
    }

    [Serializable]
    public class Edge : IEdge
    {
        [SerializeField] private SlotReference m_OutputSlot;
        [SerializeField] private SlotReference m_InputSlot;

        public Edge() { }

        public Edge(SlotReference outputSlot, SlotReference inputSlot)
        {
            m_OutputSlot = outputSlot;
            m_InputSlot = inputSlot;
        }

        public SlotReference outputSlot => m_OutputSlot;
        public SlotReference inputSlot => m_InputSlot;
    }
}

namespace UnityEditor.ShaderGraph
{
    [Serializable]
    public abstract class MaterialSlot : JsonObject, IDisposable
    {
        [SerializeField] private int m_Id;
        [SerializeField] private string m_DisplayName = string.Empty;
        [SerializeField] private SlotType m_SlotType;
        [SerializeField] private bool m_Hidden;
        [SerializeField] private string m_ShaderOutputName = string.Empty;
        [SerializeField] private ShaderStageCapability m_StageCapability = ShaderStageCapability.All;

        [NonSerialized] private AbstractMaterialNode m_Owner;
        [NonSerialized] private bool m_HasError;

        protected MaterialSlot() { }

        protected MaterialSlot(
            int slotId,
            string displayName,
            string shaderOutputName,
            SlotType slotType,
            ShaderStageCapability stageCapability = ShaderStageCapability.All,
            bool hidden = false)
        {
            m_Id = slotId;
            m_DisplayName = displayName ?? string.Empty;
            m_ShaderOutputName = shaderOutputName ?? string.Empty;
            m_SlotType = slotType;
            m_StageCapability = stageCapability;
            m_Hidden = hidden;
        }

        public int id => m_Id;
        public virtual string displayName { get => m_DisplayName; set => m_DisplayName = value; }
        public string shaderOutputName => m_ShaderOutputName;
        public SlotType slotType => m_SlotType;
        public bool hidden { get => m_Hidden; set => m_Hidden = value; }
        public ShaderStageCapability stageCapability { get => m_StageCapability; set => m_StageCapability = value; }
        public AbstractMaterialNode owner { get => m_Owner; set => m_Owner = value; }
        public bool hasError { get => m_HasError; set => m_HasError = value; }
        public bool isInputSlot => m_SlotType == SlotType.Input;
        public bool isOutputSlot => m_SlotType == SlotType.Output;
        public SlotReference slotReference => new SlotReference(m_Owner, m_Id);
        public bool isConnected => m_Owner != null && m_Owner.IsSlotConnected(m_Id);

        public abstract SlotValueType valueType { get; }
        public abstract ConcreteSlotValueType concreteValueType { get; }
        public abstract bool isDefaultValue { get; }

        public string RawDisplayName() => m_DisplayName;
        public bool IsUsingDefaultValue() => !isConnected && isDefaultValue;
        public bool IsConnectionTestable() => true;

        public bool IsCompatibleWith(MaterialSlot otherSlot)
        {
            if (otherSlot == null || otherSlot.slotType == m_SlotType || ReferenceEquals(otherSlot.owner, m_Owner))
                return false;
            return true;
        }

        public bool IsCompatibleStageWith(MaterialSlot otherSlot)
        {
            if (otherSlot == null)
                return false;
            return (m_StageCapability & otherSlot.m_StageCapability) != 0;
        }

        public abstract void AddDefaultProperty(PropertyCollector properties, GenerationMode generationMode);
        public abstract void CopyValuesFrom(MaterialSlot foundSlot);

        public virtual void CopyDefaultValue(MaterialSlot other) { }

        public virtual void AppendHLSLParameterDeclaration(ShaderStringBuilder sb, string paramName)
        {
            if (sb == null) return;
            sb.Append($"{ConcreteTypeToHlsl(concreteValueType)} {paramName}");
        }

        protected virtual string ConcreteSlotValueAsVariable() => "0";

        public virtual string GetDefaultValue(GenerationMode generationMode) => ConcreteSlotValueAsVariable();

        public string GetDefaultValue(GenerationMode generationMode, ConcretePrecision concretePrecision) => GetDefaultValue(generationMode);

        public virtual void GetPreviewProperties(List<PreviewProperty> properties, string name) { }
        public virtual VisualElement InstantiateControl() => null;
        public VisualElement InstantiateCustomControl() => InstantiateControl();

        public void Dispose() { }

        public bool Equals(MaterialSlot other) => other != null && ReferenceEquals(m_Owner, other.m_Owner) && m_Id == other.m_Id;
        public override bool Equals(object obj) => obj is MaterialSlot other && Equals(other);
        public override int GetHashCode() => ((m_Owner != null ? m_Owner.GetHashCode() : 0) * 397) ^ m_Id;

        public static MaterialSlot CreateMaterialSlot(
            SlotValueType type,
            int slotId,
            string displayName,
            string shaderOutputName,
            SlotType slotType,
            Vector4 defaultValue,
            ShaderStageCapability shaderStageCapability = ShaderStageCapability.All,
            bool hidden = false)
        {
            switch (type)
            {
                case SlotValueType.Vector1:
                    return new Vector1MaterialSlot(slotId, displayName, shaderOutputName, slotType, defaultValue.x, shaderStageCapability, hidden: hidden);
                case SlotValueType.Vector2:
                    return new Vector2MaterialSlot(slotId, displayName, shaderOutputName, slotType, new Vector2(defaultValue.x, defaultValue.y), shaderStageCapability, hidden: hidden);
                case SlotValueType.Vector3:
                    return new Vector3MaterialSlot(slotId, displayName, shaderOutputName, slotType, new Vector3(defaultValue.x, defaultValue.y, defaultValue.z), shaderStageCapability, hidden: hidden);
                case SlotValueType.Vector4:
                    return new Vector4MaterialSlot(slotId, displayName, shaderOutputName, slotType, defaultValue, shaderStageCapability, hidden: hidden);
                case SlotValueType.Texture2D:
                    return new Texture2DMaterialSlot(slotId, displayName, shaderOutputName, slotType, shaderStageCapability, hidden);
                default:
                    return new Vector4MaterialSlot(slotId, displayName, shaderOutputName, slotType, defaultValue, shaderStageCapability, hidden: hidden);
            }
        }

        internal static string ConcreteTypeToHlsl(ConcreteSlotValueType t)
        {
            switch (t)
            {
                case ConcreteSlotValueType.Boolean: return "bool";
                case ConcreteSlotValueType.Vector1: return "float";
                case ConcreteSlotValueType.Vector2: return "float2";
                case ConcreteSlotValueType.Vector3: return "float3";
                case ConcreteSlotValueType.Vector4: return "float4";
                case ConcreteSlotValueType.Matrix2: return "float2x2";
                case ConcreteSlotValueType.Matrix3: return "float3x3";
                case ConcreteSlotValueType.Matrix4: return "float4x4";
                case ConcreteSlotValueType.Texture2D: return "UnityTexture2D";
                case ConcreteSlotValueType.Texture2DArray: return "UnityTexture2DArray";
                case ConcreteSlotValueType.Texture3D: return "UnityTexture3D";
                case ConcreteSlotValueType.Cubemap: return "UnityTextureCube";
                case ConcreteSlotValueType.SamplerState: return "UnitySamplerState";
                default: return "float4";
            }
        }
    }

    [Serializable]
    public class Vector1MaterialSlot : MaterialSlot, IMaterialSlotHasValue<float>
    {
        [SerializeField] private float m_Value;
        [SerializeField] private float m_DefaultValue;
        [SerializeField] private string[] m_Labels;

        public Vector1MaterialSlot() { }

        public Vector1MaterialSlot(
            int slotId,
            string displayName,
            string shaderOutputName,
            SlotType slotType,
            float value,
            ShaderStageCapability stageCapability = ShaderStageCapability.All,
            string label1 = null,
            bool hidden = false)
            : base(slotId, displayName, shaderOutputName, slotType, stageCapability, hidden)
        {
            m_DefaultValue = value;
            m_Value = value;
            m_Labels = label1 != null ? new[] { label1 } : null;
        }

        public float defaultValue => m_DefaultValue;
        public float value { get => m_Value; set => m_Value = value; }
        public override bool isDefaultValue => m_Value == m_DefaultValue;
        public override SlotValueType valueType => SlotValueType.Vector1;
        public override ConcreteSlotValueType concreteValueType => ConcreteSlotValueType.Vector1;

        protected override string ConcreteSlotValueAsVariable() => m_Value.ToString("R", CultureInfo.InvariantCulture);

        public override void AddDefaultProperty(PropertyCollector properties, GenerationMode generationMode)
        {
            if (properties == null || !generationMode.IsPreview()) return;
            properties.AddShaderProperty(new Vector1ShaderProperty { overrideReferenceName = shaderOutputName, value = m_Value });
        }

        public override void CopyDefaultValue(MaterialSlot other)
        {
            if (other is Vector1MaterialSlot s) m_DefaultValue = s.m_DefaultValue;
        }

        public override void CopyValuesFrom(MaterialSlot foundSlot)
        {
            if (foundSlot is Vector1MaterialSlot s) m_Value = s.m_Value;
        }

        public override void GetPreviewProperties(List<PreviewProperty> properties, string name)
        {
            properties?.Add(new PreviewProperty(PropertyType.Float) { name = name, floatValue = m_Value });
        }

        public override VisualElement InstantiateControl() => new VisualElement();
    }

    [Serializable]
    public class Vector2MaterialSlot : MaterialSlot, IMaterialSlotHasValue<Vector2>
    {
        [SerializeField] private Vector2 m_Value;
        [SerializeField] private Vector2 m_DefaultValue;
        [SerializeField] private string[] m_Labels;

        public Vector2MaterialSlot() { }

        public Vector2MaterialSlot(
            int slotId,
            string displayName,
            string shaderOutputName,
            SlotType slotType,
            Vector2 value,
            ShaderStageCapability stageCapability = ShaderStageCapability.All,
            string label1 = null,
            string label2 = null,
            bool hidden = false,
            bool integer = false)
            : base(slotId, displayName, shaderOutputName, slotType, stageCapability, hidden)
        {
            m_DefaultValue = value;
            m_Value = value;
            if (label1 != null || label2 != null)
                m_Labels = new[] { label1 ?? "X", label2 ?? "Y" };
        }

        public Vector2 defaultValue => m_DefaultValue;
        public Vector2 value { get => m_Value; set => m_Value = value; }
        public override bool isDefaultValue => m_Value == m_DefaultValue;
        public override SlotValueType valueType => SlotValueType.Vector2;
        public override ConcreteSlotValueType concreteValueType => ConcreteSlotValueType.Vector2;

        protected override string ConcreteSlotValueAsVariable()
            => string.Format(CultureInfo.InvariantCulture, "float2({0:R}, {1:R})", m_Value.x, m_Value.y);

        public override void AddDefaultProperty(PropertyCollector properties, GenerationMode generationMode)
        {
            if (properties == null || !generationMode.IsPreview()) return;
            properties.AddShaderProperty(new Vector2ShaderProperty { overrideReferenceName = shaderOutputName, value = m_Value });
        }

        public override void CopyDefaultValue(MaterialSlot other)
        {
            if (other is Vector2MaterialSlot s) m_DefaultValue = s.m_DefaultValue;
        }

        public override void CopyValuesFrom(MaterialSlot foundSlot)
        {
            if (foundSlot is Vector2MaterialSlot s) m_Value = s.m_Value;
        }

        public override void GetPreviewProperties(List<PreviewProperty> properties, string name)
        {
            properties?.Add(new PreviewProperty(PropertyType.Vector2) { name = name, vector2Value = m_Value });
        }

        public override VisualElement InstantiateControl() => new VisualElement();
    }

    [Serializable]
    public class Vector3MaterialSlot : MaterialSlot, IMaterialSlotHasValue<Vector3>
    {
        [SerializeField] private Vector3 m_Value;
        [SerializeField] private Vector3 m_DefaultValue;
        [SerializeField] private string[] m_Labels;

        public Vector3MaterialSlot() { }

        public Vector3MaterialSlot(
            int slotId,
            string displayName,
            string shaderOutputName,
            SlotType slotType,
            Vector3 value,
            ShaderStageCapability stageCapability = ShaderStageCapability.All,
            string label1 = null,
            string label2 = null,
            string label3 = null,
            bool hidden = false)
            : base(slotId, displayName, shaderOutputName, slotType, stageCapability, hidden)
        {
            m_DefaultValue = value;
            m_Value = value;
            if (label1 != null || label2 != null || label3 != null)
                m_Labels = new[] { label1 ?? "X", label2 ?? "Y", label3 ?? "Z" };
        }

        public Vector3 defaultValue => m_DefaultValue;
        public Vector3 value { get => m_Value; set => m_Value = value; }
        public override bool isDefaultValue => m_Value == m_DefaultValue;
        public override SlotValueType valueType => SlotValueType.Vector3;
        public override ConcreteSlotValueType concreteValueType => ConcreteSlotValueType.Vector3;

        protected override string ConcreteSlotValueAsVariable()
            => string.Format(CultureInfo.InvariantCulture, "float3({0:R}, {1:R}, {2:R})", m_Value.x, m_Value.y, m_Value.z);

        public override void AddDefaultProperty(PropertyCollector properties, GenerationMode generationMode)
        {
            if (properties == null || !generationMode.IsPreview()) return;
            properties.AddShaderProperty(new Vector3ShaderProperty { overrideReferenceName = shaderOutputName, value = m_Value });
        }

        public override void CopyDefaultValue(MaterialSlot other)
        {
            if (other is Vector3MaterialSlot s) m_DefaultValue = s.m_DefaultValue;
        }

        public override void CopyValuesFrom(MaterialSlot foundSlot)
        {
            if (foundSlot is Vector3MaterialSlot s) m_Value = s.m_Value;
        }

        public override void GetPreviewProperties(List<PreviewProperty> properties, string name)
        {
            properties?.Add(new PreviewProperty(PropertyType.Vector3) { name = name, vector3Value = m_Value });
        }

        public override VisualElement InstantiateControl() => new VisualElement();
    }

    [Serializable]
    public class Vector4MaterialSlot : MaterialSlot, IMaterialSlotHasValue<Vector4>
    {
        [SerializeField] private Vector4 m_Value;
        [SerializeField] private Vector4 m_DefaultValue;
        [SerializeField] private string[] m_Labels;

        public Vector4MaterialSlot() { }

        public Vector4MaterialSlot(
            int slotId,
            string displayName,
            string shaderOutputName,
            SlotType slotType,
            Vector4 value,
            ShaderStageCapability stageCapability = ShaderStageCapability.All,
            string label1 = null,
            string label2 = null,
            string label3 = null,
            string label4 = null,
            bool hidden = false)
            : base(slotId, displayName, shaderOutputName, slotType, stageCapability, hidden)
        {
            m_DefaultValue = value;
            m_Value = value;
            if (label1 != null || label2 != null || label3 != null || label4 != null)
                m_Labels = new[] { label1 ?? "X", label2 ?? "Y", label3 ?? "Z", label4 ?? "W" };
        }

        public Vector4 defaultValue => m_DefaultValue;
        public Vector4 value { get => m_Value; set => m_Value = value; }
        public override bool isDefaultValue => m_Value == m_DefaultValue;
        public override SlotValueType valueType => SlotValueType.Vector4;
        public override ConcreteSlotValueType concreteValueType => ConcreteSlotValueType.Vector4;

        protected override string ConcreteSlotValueAsVariable()
            => string.Format(CultureInfo.InvariantCulture, "float4({0:R}, {1:R}, {2:R}, {3:R})", m_Value.x, m_Value.y, m_Value.z, m_Value.w);

        public override void AddDefaultProperty(PropertyCollector properties, GenerationMode generationMode)
        {
            if (properties == null || !generationMode.IsPreview()) return;
            properties.AddShaderProperty(new Vector4ShaderProperty { overrideReferenceName = shaderOutputName, value = m_Value });
        }

        public override void CopyDefaultValue(MaterialSlot other)
        {
            if (other is Vector4MaterialSlot s) m_DefaultValue = s.m_DefaultValue;
        }

        public override void CopyValuesFrom(MaterialSlot foundSlot)
        {
            if (foundSlot is Vector4MaterialSlot s) m_Value = s.m_Value;
        }

        public override void GetPreviewProperties(List<PreviewProperty> properties, string name)
        {
            properties?.Add(new PreviewProperty(PropertyType.Vector4) { name = name, vector4Value = m_Value });
        }

        public override VisualElement InstantiateControl() => new VisualElement();
    }

    [Serializable]
    public class ColorRGBAMaterialSlot : Vector4MaterialSlot
    {
        public ColorRGBAMaterialSlot() { }

        public ColorRGBAMaterialSlot(
            int slotId,
            string displayName,
            string shaderOutputName,
            SlotType slotType,
            Vector4 value,
            ShaderStageCapability stageCapability = ShaderStageCapability.All,
            bool hidden = false)
            : base(slotId, displayName, shaderOutputName, slotType, value, stageCapability, hidden: hidden)
        {
        }

        protected override string ConcreteSlotValueAsVariable() => base.ConcreteSlotValueAsVariable();

        public override void AddDefaultProperty(PropertyCollector properties, GenerationMode generationMode)
        {
            if (properties == null || !generationMode.IsPreview()) return;
            properties.AddShaderProperty(new ColorShaderProperty { overrideReferenceName = shaderOutputName, value = new Color(value.x, value.y, value.z, value.w) });
        }

        public override void GetPreviewProperties(List<PreviewProperty> properties, string name)
        {
            properties?.Add(new PreviewProperty(PropertyType.Color) { name = name, colorValue = new Color(value.x, value.y, value.z, value.w) });
        }

        public override VisualElement InstantiateControl() => new VisualElement();
    }

    [Serializable]
    public class Texture2DMaterialSlot : MaterialSlot
    {
        [SerializeField] private bool m_BareResource;

        public Texture2DMaterialSlot() { }

        public Texture2DMaterialSlot(
            int slotId,
            string displayName,
            string shaderOutputName,
            SlotType slotType,
            ShaderStageCapability stageCapability = ShaderStageCapability.All,
            bool hidden = false)
            : base(slotId, displayName, shaderOutputName, slotType, stageCapability, hidden)
        {
        }

        public override bool isDefaultValue => true;
        public override SlotValueType valueType => SlotValueType.Texture2D;
        public override ConcreteSlotValueType concreteValueType => ConcreteSlotValueType.Texture2D;

        public override void AddDefaultProperty(PropertyCollector properties, GenerationMode generationMode) { }

        public override void AppendHLSLParameterDeclaration(ShaderStringBuilder sb, string paramName)
        {
            sb?.Append($"UnityTexture2D {paramName}");
        }

        public override void CopyValuesFrom(MaterialSlot foundSlot)
        {
            if (foundSlot is Texture2DMaterialSlot s) m_BareResource = s.m_BareResource;
        }
    }

    [Serializable]
    public class ScreenPositionMaterialSlot : Vector4MaterialSlot, IMayRequireNDCPosition, IMayRequirePixelPosition, IMayRequireScreenPosition
    {
        [SerializeField] private ScreenSpaceType m_ScreenSpaceType = ScreenSpaceType.Default;

        public ScreenPositionMaterialSlot() { }

        public ScreenPositionMaterialSlot(
            int slotId,
            string displayName,
            string shaderOutputName,
            ScreenSpaceType screenSpaceType,
            ShaderStageCapability stageCapability = ShaderStageCapability.All,
            bool hidden = false)
            : base(slotId, displayName, shaderOutputName, SlotType.Input, Vector4.zero, stageCapability, hidden: hidden)
        {
            m_ScreenSpaceType = screenSpaceType;
        }

        public ScreenSpaceType screenSpaceType
        {
            get => m_ScreenSpaceType;
            set => m_ScreenSpaceType = value;
        }

        public override bool isDefaultValue => true;

        public override void CopyValuesFrom(MaterialSlot foundSlot)
        {
            base.CopyValuesFrom(foundSlot);
            if (foundSlot is ScreenPositionMaterialSlot s) m_ScreenSpaceType = s.m_ScreenSpaceType;
        }

        public override string GetDefaultValue(GenerationMode generationMode)
        {
            switch (m_ScreenSpaceType)
            {
                case ScreenSpaceType.Raw: return "IN.ScreenPosition";
                case ScreenSpaceType.Center: return "float4(IN.NDCPosition.xy * 2.0 - 1.0, 0.0, 0.0)";
                case ScreenSpaceType.Tiled: return "float4(frac(IN.NDCPosition.xy), 0.0, 0.0)";
                case ScreenSpaceType.Pixel: return "float4(IN.PixelPosition.xy, 0.0, 0.0)";
                default: return "float4(IN.NDCPosition.xy, 0.0, 0.0)";
            }
        }

        public override VisualElement InstantiateControl() => new VisualElement();

        public bool RequiresScreenPosition(ShaderStageCapability stageCapability)
            => m_ScreenSpaceType == ScreenSpaceType.Raw && (stageCapability & this.stageCapability) != 0;

        public bool RequiresNDCPosition(ShaderStageCapability stageCapability)
            => m_ScreenSpaceType != ScreenSpaceType.Raw && m_ScreenSpaceType != ScreenSpaceType.Pixel && (stageCapability & this.stageCapability) != 0;

        public bool RequiresPixelPosition(ShaderStageCapability stageCapability)
            => m_ScreenSpaceType == ScreenSpaceType.Pixel && (stageCapability & this.stageCapability) != 0;
    }

    [Serializable]
    public abstract class AbstractMaterialNode : JsonObject, IGroupItem, IRectInterface
    {
        public enum ActiveState
        {
            Implicit = 0,
            ExplicitInactive = 1,
            ExplicitActive = 2,
        }

        protected const string k_validationErrorMessage = "Error found during node validation";

        [SerializeField] private JsonRef<GroupData> m_Group;
        [SerializeField] private string m_Name = string.Empty;
        [SerializeField] private DrawState m_DrawState;
        [SerializeField] private List<JsonData<MaterialSlot>> m_Slots = new List<JsonData<MaterialSlot>>();
        public string[] synonyms;
        [SerializeField] private Precision m_Precision = Precision.Inherit;
        [SerializeField] private bool m_PreviewExpanded = true;
        [SerializeField] protected int m_DismissedVersion;
        [SerializeField] internal PreviewMode m_PreviewMode = PreviewMode.Inherit;
        [SerializeField] private CustomColorData m_CustomColors;

        [NonSerialized] private GraphData m_Owner;
        [NonSerialized] private OnNodeModified m_OnModified;
        [NonSerialized] private ActiveState m_ActiveState = ActiveState.Implicit;
        [NonSerialized] private bool m_IsActive = true;
        [NonSerialized] private bool m_IsValid = true;
        [NonSerialized] private ConcretePrecision m_ConcretePrecision = ConcretePrecision.Single;
        [NonSerialized] private GraphPrecision m_GraphPrecision = GraphPrecision.Single;
        [NonSerialized] private Dictionary<string, Color> m_Colors;

        protected AbstractMaterialNode()
        {
            if (m_Slots == null)
                m_Slots = new List<JsonData<MaterialSlot>>();
        }

        Rect IRectInterface.rect
        {
            get => m_DrawState.position;
            set
            {
                var ds = m_DrawState;
                ds.position = value;
                m_DrawState = ds;
            }
        }

        public ActiveState activeState => m_ActiveState;
        public virtual bool allowedInLayerGraph => true;
        public virtual bool allowedInMainGraph => true;
        public virtual bool allowedInSubGraph => true;
        public virtual IEnumerable<int> allowedNodeVersions => Array.Empty<int>();
        public virtual bool canCopyNode => true;
        public virtual bool canCutNode => true;
        public virtual bool canDeleteNode => true;
        public virtual bool canSetPrecision => true;
        public ConcretePrecision concretePrecision { get => m_ConcretePrecision; set => m_ConcretePrecision = value; }
        public int dismissedUpdateVersion { get => m_DismissedVersion; set => m_DismissedVersion = value; }
        public virtual string displayName => string.IsNullOrEmpty(m_Name) ? GetType().Name : m_Name;
        protected virtual string documentationPage => string.Empty;
        public virtual string documentationURL => documentationPage;
        public DrawState drawState { get => m_DrawState; set => m_DrawState = value; }
        public GraphPrecision graphPrecision { get => m_GraphPrecision; set => m_GraphPrecision = value; }
        public GroupData group { get => m_Group.value; set => m_Group = value; }
        public virtual bool hasError { get; protected set; }
        public virtual bool hasPreview => false;
        public virtual bool isActive => m_IsActive;
        public virtual bool isValid { get => m_IsValid; set => m_IsValid = value; }
        public string name { get => m_Name; set => m_Name = value; }
        public GraphData owner { get => m_Owner; set => m_Owner = value; }
        public Precision precision { get => m_Precision; set => m_Precision = value; }
        public bool previewExpanded { get => m_PreviewExpanded; set => m_PreviewExpanded = value; }
        public virtual PreviewMode previewMode => m_PreviewMode;

        public MaterialSlot AddSlot(MaterialSlot slot, bool attemptToModifyExistingInstance = true)
        {
            if (slot == null)
                return null;
            if (m_Slots == null)
                m_Slots = new List<JsonData<MaterialSlot>>();

            slot.owner = this;
            for (int i = 0; i < m_Slots.Count; i++)
            {
                var existing = m_Slots[i].value;
                if (existing != null && existing.id == slot.id)
                {
                    if (attemptToModifyExistingInstance && existing.GetType() == slot.GetType())
                    {
                        existing.displayName = slot.displayName;
                        existing.stageCapability = slot.stageCapability;
                        existing.hidden = slot.hidden;
                        existing.CopyDefaultValue(slot);
                        return existing;
                    }
                    slot.CopyValuesFrom(existing);
                    m_Slots[i] = slot;
                    OnSlotsChanged();
                    return slot;
                }
            }

            m_Slots.Add(slot);
            OnSlotsChanged();
            return slot;
        }

        public void RemoveSlot(int slotId)
        {
            if (m_Slots == null)
                return;
            for (int i = m_Slots.Count - 1; i >= 0; i--)
            {
                var s = m_Slots[i].value;
                if (s != null && s.id == slotId)
                {
                    m_Slots.RemoveAt(i);
                    OnSlotsChanged();
                    return;
                }
            }
        }

        public void RemoveSlotsNameNotMatching(IEnumerable<int> slotIds, bool supressWarnings = false)
        {
            if (m_Slots == null)
                return;
            var keep = slotIds != null ? new HashSet<int>(slotIds) : new HashSet<int>();
            bool changed = false;
            for (int i = m_Slots.Count - 1; i >= 0; i--)
            {
                var s = m_Slots[i].value;
                if (s == null || !keep.Contains(s.id))
                {
                    m_Slots.RemoveAt(i);
                    changed = true;
                }
            }
            if (changed)
                OnSlotsChanged();
        }

        public T FindSlot<T>(int slotId) where T : MaterialSlot
        {
            if (m_Slots == null)
                return null;
            for (int i = 0; i < m_Slots.Count; i++)
            {
                if (m_Slots[i].value is T typed && typed.id == slotId)
                    return typed;
            }
            return null;
        }

        public T FindInputSlot<T>(int slotId) where T : MaterialSlot
        {
            var slot = FindSlot<T>(slotId);
            return slot != null && slot.isInputSlot ? slot : null;
        }

        public T FindOutputSlot<T>(int slotId) where T : MaterialSlot
        {
            var slot = FindSlot<T>(slotId);
            return slot != null && slot.isOutputSlot ? slot : null;
        }

        public void GetSlots<T>(List<T> foundSlots) where T : MaterialSlot
        {
            if (foundSlots == null || m_Slots == null)
                return;
            for (int i = 0; i < m_Slots.Count; i++)
            {
                if (m_Slots[i].value is T typed)
                    foundSlots.Add(typed);
            }
        }

        public void GetInputSlots<T>(List<T> foundSlots) where T : MaterialSlot
        {
            if (foundSlots == null || m_Slots == null)
                return;
            for (int i = 0; i < m_Slots.Count; i++)
            {
                if (m_Slots[i].value is T typed && typed.isInputSlot)
                    foundSlots.Add(typed);
            }
        }

        public virtual void GetInputSlots<T>(MaterialSlot startingSlot, List<T> foundSlots) where T : MaterialSlot => GetInputSlots(foundSlots);

        public void GetOutputSlots<T>(List<T> foundSlots) where T : MaterialSlot
        {
            if (foundSlots == null || m_Slots == null)
                return;
            for (int i = 0; i < m_Slots.Count; i++)
            {
                if (m_Slots[i].value is T typed && typed.isOutputSlot)
                    foundSlots.Add(typed);
            }
        }

        public virtual void GetOutputSlots<T>(MaterialSlot startingSlot, List<T> foundSlots) where T : MaterialSlot => GetOutputSlots(foundSlots);

        public virtual IEnumerable<MaterialSlot> GetInputsWithNoConnection()
        {
            var result = new List<MaterialSlot>();
            if (m_Slots != null)
            {
                for (int i = 0; i < m_Slots.Count; i++)
                {
                    var s = m_Slots[i].value;
                    if (s != null && s.isInputSlot && !s.isConnected)
                        result.Add(s);
                }
            }
            return result;
        }

        public SlotReference GetSlotReference(int slotId) => new SlotReference(this, slotId);

        public bool IsSlotConnected(int slotId)
        {
            if (m_Owner == null)
                return false;
            var edges = m_Owner.GetEdges(GetSlotReference(slotId));
            if (edges == null)
                return false;
            foreach (var _ in edges)
                return true;
            return false;
        }

        public AbstractMaterialNode GetInputNodeFromSlot(int inputSlotId)
        {
            if (m_Owner == null)
                return null;
            foreach (var e in m_Owner.GetEdges(GetSlotReference(inputSlotId)))
                return e.outputSlot.node;
            return null;
        }

        public AbstractShaderProperty GetSlotProperty(int inputSlotId) => null;

        public virtual string GetVariableNameForNode()
        {
            string cleanName = string.IsNullOrEmpty(m_Name) ? GetType().Name : m_Name;
            string id = string.IsNullOrEmpty(objectId) ? "0" : objectId;
            return $"_{cleanName}_{id}";
        }

        public virtual string GetVariableNameForSlot(int slotId)
        {
            var slot = FindSlot<MaterialSlot>(slotId);
            string slotName = slot != null && !string.IsNullOrEmpty(slot.shaderOutputName) ? slot.shaderOutputName : $"Slot{slotId}";
            return $"{GetVariableNameForNode()}_{slotName}";
        }

        public string GetConnnectionStateVariableNameForSlot(int slotId) => $"{GetVariableNameForSlot(slotId)}_Connected";

        public string GetSlotValue(int inputSlotId, GenerationMode generationMode)
            => GetSlotValue(inputSlotId, generationMode, m_ConcretePrecision);

        public string GetSlotValue(int inputSlotId, GenerationMode generationMode, ConcretePrecision concretePrecision)
        {
            var slot = FindSlot<MaterialSlot>(inputSlotId);
            if (slot == null)
                return "0";

            if (m_Owner != null)
            {
                foreach (var edge in m_Owner.GetEdges(GetSlotReference(inputSlotId)))
                {
                    var srcNode = edge.outputSlot.node;
                    if (srcNode != null)
                        return srcNode.GetOutputForSlot(edge.outputSlot, slot.concreteValueType, generationMode);
                }
            }

            return slot.GetDefaultValue(generationMode, concretePrecision);
        }

        protected internal virtual string GetOutputForSlot(SlotReference fromSocketRef, ConcreteSlotValueType valueType, GenerationMode generationMode)
            => GetVariableNameForSlot(fromSocketRef.slotId);

        public void RegisterCallback(OnNodeModified callback) => m_OnModified += callback;
        public void UnregisterCallback(OnNodeModified callback) => m_OnModified -= callback;
        public void Dirty(ModificationScope scope) => m_OnModified?.Invoke(this, scope);

        public void SetActive(bool value, bool updateConnections = true) => m_IsActive = value;
        public void SetOverrideActiveState(ActiveState overrideState, bool updateConnections = true)
        {
            m_ActiveState = overrideState;
            if (overrideState == ActiveState.ExplicitActive) m_IsActive = true;
            else if (overrideState == ActiveState.ExplicitInactive) m_IsActive = false;
        }

        public void SetColor(string provider, Color color)
        {
            if (string.IsNullOrEmpty(provider)) return;
            if (m_Colors == null) m_Colors = new Dictionary<string, Color>(StringComparer.Ordinal);
            m_Colors[provider] = color;
        }

        public void ResetColor(string provider)
        {
            if (!string.IsNullOrEmpty(provider))
                m_Colors?.Remove(provider);
        }

        public bool TryGetColor(string provider, ref Color color)
        {
            if (!string.IsNullOrEmpty(provider) && m_Colors != null && m_Colors.TryGetValue(provider, out var c))
            {
                color = c;
                return true;
            }
            return false;
        }

        public bool SetSlotOrder(List<int> desiredOrderSlotIds)
        {
            if (m_Slots == null || desiredOrderSlotIds == null)
                return false;
            var ordered = new List<JsonData<MaterialSlot>>(m_Slots.Count);
            for (int i = 0; i < desiredOrderSlotIds.Count; i++)
            {
                int id = desiredOrderSlotIds[i];
                for (int j = 0; j < m_Slots.Count; j++)
                {
                    if (m_Slots[j].value != null && m_Slots[j].value.id == id)
                    {
                        ordered.Add(m_Slots[j]);
                        break;
                    }
                }
            }
            for (int j = 0; j < m_Slots.Count; j++)
            {
                if (!ordered.Contains(m_Slots[j]))
                    ordered.Add(m_Slots[j]);
            }
            m_Slots = ordered;
            return true;
        }

        protected virtual void CalculateNodeHasError() { }
        public virtual void CollectPreviewMaterialProperties(List<PreviewProperty> properties) { }
        public virtual void CollectShaderProperties(PropertyCollector properties, GenerationMode generationMode) { }
        public virtual void Concretize() { }
        public virtual void Dispose() { }
        protected void EnqueSlotsForSerialization() { }
        public virtual void EvaluateDynamicMaterialSlots(List<MaterialSlot> inputSlots, List<MaterialSlot> outputSlots) { }
        protected string GetRayTracingError() => string.Empty;
        protected virtual void OnSlotsChanged() { }
        public void SetupSlots() { }
        public virtual void Setup() { }
        public virtual void UpdateNodeAfterDeserialization() { }
        public virtual void UpdatePrecision(List<MaterialSlot> inputSlots) { }
        public virtual void ValidateNode() => CalculateNodeHasError();

        public static ConcreteSlotValueType ConvertDynamicVectorInputTypeToConcrete(IEnumerable<ConcreteSlotValueType> inputTypes)
        {
            ConcreteSlotValueType best = ConcreteSlotValueType.Vector1;
            if (inputTypes != null)
            {
                foreach (var t in inputTypes)
                {
                    if (t == ConcreteSlotValueType.Vector4) return ConcreteSlotValueType.Vector4;
                    if (t == ConcreteSlotValueType.Vector3 && best != ConcreteSlotValueType.Vector4) best = ConcreteSlotValueType.Vector3;
                    else if (t == ConcreteSlotValueType.Vector2 && best == ConcreteSlotValueType.Vector1) best = ConcreteSlotValueType.Vector2;
                }
            }
            return best;
        }

        public static ConcreteSlotValueType ConvertDynamicMatrixInputTypeToConcrete(IEnumerable<ConcreteSlotValueType> inputTypes)
        {
            ConcreteSlotValueType best = ConcreteSlotValueType.Matrix2;
            if (inputTypes != null)
            {
                foreach (var t in inputTypes)
                {
                    if (t == ConcreteSlotValueType.Matrix4) return ConcreteSlotValueType.Matrix4;
                    if (t == ConcreteSlotValueType.Matrix3) best = ConcreteSlotValueType.Matrix3;
                }
            }
            return best;
        }
    }
}
