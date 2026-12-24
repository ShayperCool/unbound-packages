using System;
using System.Reflection;
using UnityEngine.UIElements;

namespace UnityEditor.ShaderGraph
{
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    [GenerationAPI]
    public class SRPFilterAttribute : ContextFilterableAttribute
    {
        public Type[] srpTypes;

        public SRPFilterAttribute(params Type[] srpTypes)
        {
            this.srpTypes = srpTypes ?? Array.Empty<Type>();
        }
    }

    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    [GenerationAPI]
    public class SubTargetFilterAttribute : ContextFilterableAttribute
    {
        public Type[] subTargetTypes;

        public SubTargetFilterAttribute(params Type[] WorksWithSubTargets)
        {
            subTargetTypes = WorksWithSubTargets ?? Array.Empty<Type>();
        }
    }

    [AttributeUsage((AttributeTargets)11204)]
    [GenerationAPI]
    public class TitleAttribute : ContextFilterableAttribute
    {
        public string[] title;

        public TitleAttribute(params string[] title)
        {
            this.title = title ?? Array.Empty<string>();
        }
    }

    [AttributeUsage(AttributeTargets.Struct)]
    public class GenerateBlocksAttribute : Attribute
    {
        public string path { get; }

        public GenerateBlocksAttribute(string path = "")
        {
            this.path = path ?? string.Empty;
        }
    }
}

namespace UnityEditor.ShaderGraph.Drawing
{
    [AttributeUsage(AttributeTargets.Property)]
    public class InspectableAttribute : Attribute
    {
        public string labelName { get; }
        public object defaultValue { get; }
        public string customStyleName { get; }

        public InspectableAttribute(string labelName, object defaultValue, string customStyleName = "")
        {
            this.labelName = labelName;
            this.defaultValue = defaultValue;
            this.customStyleName = customStyleName;
        }
    }

    [AttributeUsage(AttributeTargets.Class)]
    public class SGPropertyDrawerAttribute : Attribute
    {
        public Type propertyType { get; }

        public SGPropertyDrawerAttribute(Type propertyType)
        {
            this.propertyType = propertyType;
        }
    }
}

namespace UnityEditor.ShaderGraph.Drawing.Controls
{
    [AttributeUsage(AttributeTargets.Property)]
    public class EnumControlAttribute : Attribute, IControlAttribute
    {
        private readonly string m_Label;

        public EnumControlAttribute(string label = null)
        {
            m_Label = label;
        }

        public VisualElement InstantiateControl(AbstractMaterialNode node, PropertyInfo propertyInfo)
        {
            return new VisualElement { name = m_Label ?? propertyInfo?.Name ?? string.Empty };
        }
    }
}
