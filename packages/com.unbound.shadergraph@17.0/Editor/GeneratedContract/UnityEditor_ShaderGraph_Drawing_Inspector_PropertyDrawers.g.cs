// Clean-room Unbound Shader Graph contract types.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace UnityEditor.ShaderGraph.Drawing.Inspector.PropertyDrawers
{
    [global::UnityEditor.ShaderGraph.Drawing.SGPropertyDrawer(typeof(global::UnityEditor.ShaderGraph.AbstractMaterialNode))]
    public partial class AbstractMaterialNodePropertyDrawer : global::UnityEditor.ShaderGraph.Drawing.IPropertyDrawer, global::UnityEditor.ShaderGraph.Drawing.Inspector.PropertyDrawers.IGetNodePropertyDrawerPropertyData
    {
        public global::System.Action inspectorUpdateDelegate { get; set; }
        public AbstractMaterialNodePropertyDrawer() { }
        public global::UnityEngine.UIElements.VisualElement DrawProperty(global::System.Reflection.PropertyInfo propertyInfo, object actualObject, global::UnityEditor.ShaderGraph.Drawing.InspectableAttribute attribute) { return default; }
        public void GetPropertyData(global::System.Action setNodesAsDirtyCallback, global::System.Action updateNodeViewsCallback) { }
        void UnityEditor.ShaderGraph.Drawing.IPropertyDrawer.DisposePropertyDrawer() { }
    }

    [global::UnityEditor.ShaderGraph.Drawing.SGPropertyDrawer(typeof(global::UnityEditor.ShaderGraph.CustomFunctionNode))]
    public partial class CustomFunctionNodePropertyDrawer : global::UnityEditor.ShaderGraph.Drawing.IPropertyDrawer, global::UnityEditor.ShaderGraph.Drawing.Inspector.PropertyDrawers.IGetNodePropertyDrawerPropertyData
    {
        public global::System.Action inspectorUpdateDelegate { get; set; }
        public CustomFunctionNodePropertyDrawer() { }
        public global::UnityEngine.UIElements.VisualElement DrawProperty(global::System.Reflection.PropertyInfo propertyInfo, object actualObject, global::UnityEditor.ShaderGraph.Drawing.InspectableAttribute attribute) { return default; }
        void UnityEditor.ShaderGraph.Drawing.IPropertyDrawer.DisposePropertyDrawer() { }
        void UnityEditor.ShaderGraph.Drawing.Inspector.PropertyDrawers.IGetNodePropertyDrawerPropertyData.GetPropertyData(global::System.Action setNodesAsDirtyCallback, global::System.Action updateNodeViewsCallback) { }
    }

    [global::UnityEditor.ShaderGraph.Drawing.SGPropertyDrawer(typeof(global::UnityEditor.ShaderGraph.GraphData))]
    public partial class GraphDataPropertyDrawer : global::UnityEditor.ShaderGraph.Drawing.IPropertyDrawer
    {
        public delegate void ChangeGraphDefaultPrecisionCallback(global::UnityEditor.ShaderGraph.Internal.GraphPrecision newDefaultGraphPrecision);
        public delegate void PostTargetSettingsChangedCallback();
        public global::System.Action inspectorUpdateDelegate { get; set; }
        public GraphDataPropertyDrawer() { }
        public global::UnityEngine.UIElements.VisualElement DrawProperty(global::System.Reflection.PropertyInfo propertyInfo, object actualObject, global::UnityEditor.ShaderGraph.Drawing.InspectableAttribute attribute) { return default; }
        public void GetPropertyData(global::UnityEditor.ShaderGraph.Drawing.Inspector.PropertyDrawers.GraphDataPropertyDrawer.PostTargetSettingsChangedCallback postChangeValueCallback, global::UnityEditor.ShaderGraph.Drawing.Inspector.PropertyDrawers.GraphDataPropertyDrawer.ChangeGraphDefaultPrecisionCallback changeGraphDefaultPrecisionCallback) { }
        void UnityEditor.ShaderGraph.Drawing.IPropertyDrawer.DisposePropertyDrawer() { }
    }

    [global::UnityEditor.ShaderGraph.Drawing.SGPropertyDrawer(typeof(global::UnityEditor.ShaderGraph.SampleVirtualTextureNode))]
    public partial class SampleVirtualTextureNodePropertyDrawer : global::UnityEditor.ShaderGraph.Drawing.IPropertyDrawer
    {
        public global::System.Action inspectorUpdateDelegate { get; set; }
        public SampleVirtualTextureNodePropertyDrawer() { }
        public global::UnityEngine.UIElements.VisualElement DrawProperty(global::System.Reflection.PropertyInfo propertyInfo, object actualObject, global::UnityEditor.ShaderGraph.Drawing.InspectableAttribute attribute) { return default; }
        void UnityEditor.ShaderGraph.Drawing.IPropertyDrawer.DisposePropertyDrawer() { }
    }

    [global::UnityEditor.ShaderGraph.Drawing.SGPropertyDrawer(typeof(global::UnityEditor.ShaderGraph.SubGraphOutputNode))]
    public partial class SubGraphOutputNodePropertyDrawer : global::UnityEditor.ShaderGraph.Drawing.IPropertyDrawer, global::UnityEditor.ShaderGraph.Drawing.Inspector.PropertyDrawers.IGetNodePropertyDrawerPropertyData
    {
        public global::System.Action inspectorUpdateDelegate { get; set; }
        public SubGraphOutputNodePropertyDrawer() { }
        public global::UnityEngine.UIElements.VisualElement DrawProperty(global::System.Reflection.PropertyInfo propertyInfo, object actualObject, global::UnityEditor.ShaderGraph.Drawing.InspectableAttribute attribute) { return default; }
        public void GetPropertyData(global::System.Action setNodesAsDirtyCallback, global::System.Action updateNodeViewsCallback) { }
        void UnityEditor.ShaderGraph.Drawing.IPropertyDrawer.DisposePropertyDrawer() { }
    }

}
