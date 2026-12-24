using System;
using System.Collections;
using System.Collections.Generic;
using UnityEditor.ShaderGraph;
using UnityEditor.ShaderGraph.Internal;
using UnityEngine;
using UnityEngine.UIElements;

#if !UNBOUND_HAS_UNITY_SEARCHER
namespace UnityEditor.Searcher
{
    public class SearcherItem
    {
        public string Name { get; set; }
        public string Help { get; set; }
        public object UserData { get; set; }
        public List<SearcherItem> Children { get; } = new List<SearcherItem>();

        public SearcherItem(string name, string help = "", List<SearcherItem> children = null)
        {
            Name = name;
            Help = help;
            if (children != null)
                Children.AddRange(children);
        }
    }

    public class SearcherAdapter
    {
        public string Title { get; }
        public virtual bool HasDetailsPanel => true;

        public SearcherAdapter(string title)
        {
            Title = title;
        }

        public virtual SearcherItem OnSearchResultsFilter(IEnumerable<SearcherItem> searchResults, string searchQuery)
        {
            if (searchResults == null)
                return null;
            foreach (var item in searchResults)
                return item;
            return null;
        }
    }
}
#endif

namespace UnityEditor.Graphing
{
    public interface IEdge
    {
        SlotReference outputSlot { get; }
        SlotReference inputSlot { get; }
    }

    public interface ICanChangeShaderGUI
    {
        bool OverrideEnabled { get; set; }
        string ShaderGUIOverride { get; set; }
    }

    public delegate void OnNodeModified(AbstractMaterialNode node, ModificationScope scope);
}

namespace UnityEditor.Graphing.Util
{
    public class MessageManager
    {
        private readonly Dictionary<object, List<ShaderMessage>> m_Messages = new Dictionary<object, List<ShaderMessage>>();

        public bool nodeMessagesChanged { get; set; }

        public void AddOrAppendError(object creator, string nodeId, ShaderMessage message)
        {
            if (creator == null)
                return;
            if (!m_Messages.TryGetValue(creator, out var list))
            {
                list = new List<ShaderMessage>();
                m_Messages[creator] = list;
            }
            list.Add(message);
            nodeMessagesChanged = true;
        }

        public void ClearAllFromProvider(object messageProvider)
        {
            if (messageProvider != null && m_Messages.Remove(messageProvider))
                nodeMessagesChanged = true;
        }

        public void ClearNodesFromProvider(object messageProvider, IEnumerable<AbstractMaterialNode> nodes)
        {
            ClearAllFromProvider(messageProvider);
        }
    }

    internal static class UIUtilities
    {
        public static int GetHashCode(string text)
        {
            if (string.IsNullOrEmpty(text))
                return 0;
            unchecked
            {
                int hash = 23;
                for (int i = 0; i < text.Length; i++)
                    hash = hash * 31 + text[i];
                return hash;
            }
        }

        public static int GetHashCode(object obj)
        {
            if (obj is string s)
                return GetHashCode(s);
            return obj != null ? obj.GetHashCode() : 0;
        }
    }
}

namespace UnityEditor.Rendering.Fullscreen.ShaderGraph
{
    public enum FullscreenMode
    {
        Fullscreen = 0,
        CustomRenderTexture = 1,
    }

    public enum FullscreenBlendMode
    {
        Disabled = 0,
        Alpha = 1,
        Premultiply = 2,
        Additive = 3,
        Multiply = 4,
        Custom = 5,
    }

    public enum FullscreenDepthWriteMode
    {
        Disabled = 0,
        LinearEye = 1,
        Linear01 = 2,
        Raw = 3,
    }
}

namespace UnityEditor.ShaderGraph.Internal
{
    public enum Precision
    {
        Inherit = 0,
        Single = 1,
        Half = 2,
        Graph = 3,
    }

    public enum HLSLProperty
    {
        Float = 0,
        Vector = 1,
        Color = 2,
        Matrix = 3,
        Texture2D = 4,
        Texture2DArray = 5,
        Texture3D = 6,
        Cubemap = 7,
        Boolean = 8,
        SamplerState = 9,
        VirtualTexture = 10,
    }

    public enum LayerTextureType
    {
        Default = 0,
        Normal = 1,
    }
}

namespace UnityEditor.ShaderGraph.Drawing.Controls
{
    public interface IControlAttribute
    {
        VisualElement InstantiateControl(AbstractMaterialNode node, System.Reflection.PropertyInfo propertyInfo);
    }
}

namespace UnityEditor.ShaderGraph.Drawing.Inspector.PropertyDrawers
{
    public interface IGetNodePropertyDrawerPropertyData
    {
        void GetPropertyData(Action setNodesAsDirtyCallback, Action updateNodeViewsCallback);
    }
}

namespace UnityEditor.ShaderGraph
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method, AllowMultiple = true)]
    public class ContextFilterableAttribute : Attribute
    {
    }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = true)]
    public sealed class FormerNameAttribute : Attribute
    {
        public string fullName { get; }
        public FormerNameAttribute(string fullName)
        {
            this.fullName = fullName;
        }
    }

    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public sealed class BlackboardInputInfo : Attribute
    {
        public int priority { get; }
        public string name { get; }
        public BlackboardInputInfo(int priority, string name = null)
        {
            this.priority = priority;
            this.name = name;
        }
    }

    public enum BlendOp
    {
        Add = 0,
        Sub = 1,
        RevSub = 2,
        Min = 3,
        Max = 4,
    }

    public enum Colorspace
    {
        RGB = 0,
        Linear = 1,
        HSV = 2,
    }

    public enum DielectricMaterialType
    {
        Common = 0,
        RustedMetal = 1,
        Water = 2,
        Ice = 3,
        Glass = 4,
        Custom = 5,
    }

    public enum FunctionSource
    {
        File = 0,
        String = 1,
    }

    public enum RenderStateType
    {
        Custom = 0,
        Cull = 1,
        ZTest = 2,
        ZWrite = 3,
        Blend = 4,
        ColorMask = 5,
        AlphaToMask = 6,
        Stencil = 7,
        ZClip = 8,
        Conservative = 9,
        Offset = 10,
    }

    public enum SlotValueType
    {
        SamplerState = 0,
        DynamicMatrix = 1,
        Matrix4 = 2,
        Matrix3 = 3,
        Matrix2 = 4,
        Texture2D = 5,
        Texture2DArray = 6,
        Texture3D = 7,
        Cubemap = 8,
        Gradient = 9,
        DynamicVector = 10,
        Vector4 = 11,
        Vector3 = 12,
        Vector2 = 13,
        Vector1 = 14,
        Dynamic = 15,
        Boolean = 16,
        VirtualTexture = 17,
        PropertyConnectionState = 18,
    }

    public enum ConcreteSlotValueType
    {
        SamplerState = 0,
        Matrix4 = 1,
        Matrix3 = 2,
        Matrix2 = 3,
        Texture2D = 4,
        Texture2DArray = 5,
        Texture3D = 6,
        Cubemap = 7,
        Gradient = 8,
        Vector4 = 9,
        Vector3 = 10,
        Vector2 = 11,
        Vector1 = 12,
        Boolean = 13,
        VirtualTexture = 14,
        PropertyConnectionState = 15,
    }

    public interface IConditional
    {
        FieldCondition[] fieldConditions { get; }
    }

    public interface IGroupItem
    {
        GroupData group { get; set; }
    }

    public interface IRectInterface
    {
        Rect rect { get; set; }
    }

    public interface IMayRequirePixelPosition
    {
        bool RequiresPixelPosition(ShaderStageCapability stageCapability = ShaderStageCapability.All);
    }

    public interface IMaterialSlotHasValue<T>
    {
        T defaultValue { get; }
        T value { get; }
    }

    public struct ConditionalField
    {
        public FieldDescriptor field;
        public bool condition;
        public ConditionalField(FieldDescriptor field, bool condition)
        {
            this.field = field;
            this.condition = condition;
        }
    }

    public struct StencilDescriptor
    {
        public string Ref;
        public string ReadMask;
        public string WriteMask;
        public string Comp;
        public string Pass;
        public string Fail;
        public string ZFail;
        public string CompFront;
        public string PassFront;
        public string FailFront;
        public string ZFailFront;
        public string CompBack;
        public string PassBack;
        public string FailBack;
        public string ZFailBack;
    }

    public struct ShaderCustomEditor
    {
        public string shaderGUI;
        public string renderPipelineAssetType;
    }

    public struct ShaderDependency
    {
        public string dependencyName;
        public string shaderName;
    }

    public struct PreviewProperty
    {
        public PropertyType propType;
        public string name;
        public float floatValue;
        public Vector2 vector2Value;
        public Vector3 vector3Value;
        public Vector4 vector4Value;
        public Color colorValue;
        public Texture textureValue;
        public Cubemap cubemapValue;
        public Texture3D texture3DValue;
        public Texture2DArray texture2DArrayValue;
        public Matrix4x4 matrixValue;
        public bool booleanValue;
        public Gradient gradientValue;

        public PreviewProperty(PropertyType type)
        {
            this = default;
            propType = type;
        }
    }

    public struct ParentGroupChange
    {
        public IGroupItem groupItem;
        public GroupData oldGroup;
        public GroupData newGroup;
    }

    public class KeywordCollector
    {
        public List<ShaderKeyword> keywords { get; } = new List<ShaderKeyword>();
        public List<List<KeyValuePair<ShaderKeyword, int>>> permutations { get; } = new List<List<KeyValuePair<ShaderKeyword, int>>>();

        public void Add(ShaderKeyword keyword, GenerationMode generationMode)
        {
            if (keyword != null && !keywords.Contains(keyword))
                keywords.Add(keyword);
        }
    }

    public struct KernelDescriptor
    {
        public string displayName;
        public string referenceName;
        public string passTemplatePath;
        public string[] sharedTemplateDirectories;
    }

    public class KernelCollection : IEnumerable<KernelDescriptor>
    {
        private readonly List<KernelDescriptor> m_Items = new List<KernelDescriptor>();
        public void Add(KernelDescriptor descriptor) => m_Items.Add(descriptor);
        public IEnumerator<KernelDescriptor> GetEnumerator() => m_Items.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => m_Items.GetEnumerator();
    }

    public class AdditionalCommandCollection : IEnumerable<AdditionalCommandDescriptor>
    {
        private readonly List<AdditionalCommandDescriptor> m_Items = new List<AdditionalCommandDescriptor>();
        public void Add(AdditionalCommandDescriptor descriptor) => m_Items.Add(descriptor);
        public IEnumerator<AdditionalCommandDescriptor> GetEnumerator() => m_Items.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => m_Items.GetEnumerator();
    }

    public struct AdditionalCommandDescriptor
    {
        public string token;
        public string content;
        public AdditionalCommandDescriptor(string token, string content)
        {
            this.token = token;
            this.content = content;
        }
    }

    [Serializable]
    public class BlockNode : AbstractMaterialNode
    {
        public enum CustomBlockType
        {
            None = 0,
            CustomInterpolator = 1,
        }

        [SerializeField] public string m_SerializedDescriptor;
        public BlockFieldDescriptor descriptor { get; set; }
    }

    [Serializable]
    public class CategoryData : Serialization.JsonObject
    {
        [SerializeField] private string m_Name;
        [SerializeField] private List<Serialization.JsonRef<ShaderInput>> m_ChildObjectList = new List<Serialization.JsonRef<ShaderInput>>();

        public string name
        {
            get => m_Name;
            set => m_Name = value;
        }
    }
}

namespace UnityEditor.ShaderGraph.Serialization
{
    public struct RefValueEnumerable<T> : IEnumerable<T> where T : JsonObject
    {
        private readonly List<JsonRef<T>> m_List;
        public RefValueEnumerable(List<JsonRef<T>> list) => m_List = list;
        public Enumerator GetEnumerator() => new Enumerator(m_List);
        IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public struct Enumerator : IEnumerator<T>
        {
            private readonly List<JsonRef<T>> m_List;
            private int m_Index;
            public Enumerator(List<JsonRef<T>> list) { m_List = list; m_Index = -1; }
            public T Current => m_List != null && m_Index >= 0 && m_Index < m_List.Count ? m_List[m_Index].value : null;
            object IEnumerator.Current => Current;
            public bool MoveNext() => m_List != null && ++m_Index < m_List.Count;
            public void Reset() => m_Index = -1;
            public void Dispose() { }
        }
    }
}
