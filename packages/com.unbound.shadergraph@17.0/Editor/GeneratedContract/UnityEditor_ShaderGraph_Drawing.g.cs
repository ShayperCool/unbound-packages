// Clean-room Unbound Shader Graph contract types.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace UnityEditor.ShaderGraph.Drawing
{
    [global::System.Serializable]
    public partial class FloatingWindowsLayout
    {
        public global::UnityEditor.ShaderGraph.Drawing.WindowDockingLayout previewLayout;
    }

    [global::System.Serializable]
    public enum HlslSourceType
    {
        File = 0,
        String = 1,
    }

    public partial interface IPropertyDrawer
    {
        global::System.Action inspectorUpdateDelegate { get; set; }
        void DisposePropertyDrawer();
        global::UnityEngine.UIElements.VisualElement DrawProperty(global::System.Reflection.PropertyInfo propertyInfo, object actualObject, global::UnityEditor.ShaderGraph.Drawing.InspectableAttribute attribute);
    }

    public partial class IdentifierField : global::UnityEngine.UIElements.TextValueField<string>
    {
        private sealed class IdentifierInput : TextValueInput { protected override string allowedCharacters => string.Empty; public override void ApplyInputDeviceDelta(global::UnityEngine.Vector3 delta, global::UnityEngine.UIElements.DeltaSpeed speed, string startValue) { } protected override string ValueToString(string v) => v ?? string.Empty; protected override string StringToValue(string str) => str ?? string.Empty; }
        [global::System.Obsolete("UxmlFactory is deprecated and will be removed. Use UxmlElementAttribute instead.", false)]
        public partial class UxmlFactory : global::UnityEngine.UIElements.UxmlFactory<global::UnityEditor.ShaderGraph.Drawing.IdentifierField, global::UnityEditor.ShaderGraph.Drawing.IdentifierField.UxmlTraits>
        {
            public UxmlFactory() { }
        }
        [global::System.Obsolete("UxmlTraits is deprecated and will be removed. Use UxmlElementAttribute instead.", false)]
        public partial class UxmlTraits : global::UnityEngine.UIElements.TextValueFieldTraits<string, global::UnityEngine.UIElements.UxmlStringAttributeDescription>
        {
            public UxmlTraits() { }
        }
        public static readonly string inputUssClassName = "inputUssClassName";
        public static readonly string labelUssClassName = "labelUssClassName";
        public static readonly string ussClassName = "ussClassName";
        public IdentifierField() : base(null, 1000, new IdentifierInput()) { }
        public IdentifierField(string label) : base(label, 1000, new IdentifierInput()) { }
        public override void ApplyInputDeviceDelta(global::UnityEngine.Vector3 delta, global::UnityEngine.UIElements.DeltaSpeed speed, string startValue) { }
        protected override string StringToValue(string str) { return default; }
        protected override string ValueToString(string v) { return default; }
    }

    public static partial class ShaderGraphPropertyDrawers
    {
        public static void DrawShaderGraphGUI(global::UnityEditor.MaterialEditor materialEditor, global::System.Collections.Generic.IEnumerable<global::UnityEditor.MaterialProperty> properties) { }
        public static void DrawShaderGraphGUI(global::UnityEditor.MaterialEditor materialEditor, global::System.Collections.Generic.IEnumerable<global::UnityEditor.MaterialProperty> properties, global::System.Collections.Generic.IEnumerable<global::UnityEditor.ShaderGraph.MinimalCategoryData> categoryDatas) { }
    }

    [global::System.Serializable]
    public partial struct UserViewSettings
    {
        public bool isBlackboardVisible;
        public bool isPreviewVisible;
        public bool isInspectorVisible;
        public string colorProvider;
    }

    [global::System.Serializable]
    public partial struct WindowDockingLayout
    {
        [global::UnityEngine.SerializeField]
        private bool m_DockingLeft;
        [global::UnityEngine.SerializeField]
        private bool m_DockingTop;
        [global::UnityEngine.SerializeField]
        private float m_VerticalOffset;
        [global::UnityEngine.SerializeField]
        private float m_HorizontalOffset;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Vector2 m_Size;
    }

}
