// Clean-room Unbound Shader Graph contract types.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace UnityEditor.Rendering.BuiltIn.ShaderGraph
{
    public partial class BuiltInBaseShaderGUI : global::UnityEditor.ShaderGUI
    {
        public enum BlendMode
        {
            Alpha = 0,
            Premultiply = 1,
            Additive = 2,
            Multiply = 3,
        }
        [global::System.Flags]
        protected enum Expandable
        {
            SurfaceOptions = 1,
            SurfaceInputs = 2,
            Advanced = 4,
        }
        public enum QueueControl
        {
            Auto = 0,
            UserOverride = 1,
        }
        public enum RenderFace
        {
            Front = 2,
            Back = 1,
            Both = 0,
        }
        protected partial class Styles
        {
            public static readonly global::UnityEngine.GUIContent AdvancedLabel = new global::UnityEngine.GUIContent("AdvancedLabel");
            public static readonly global::UnityEngine.GUIContent SurfaceInputs = new global::UnityEngine.GUIContent("SurfaceInputs");
            public static readonly global::UnityEngine.GUIContent SurfaceOptions = new global::UnityEngine.GUIContent("SurfaceOptions");
            public static readonly global::UnityEngine.GUIContent alphaClipText = new global::UnityEngine.GUIContent("alphaClipText");
            public static readonly string[] blendModeNames;
            public static readonly global::UnityEngine.GUIContent blendingMode = new global::UnityEngine.GUIContent("blendingMode");
            public static readonly global::UnityEngine.GUIContent cullingText = new global::UnityEngine.GUIContent("cullingText");
            public static readonly global::UnityEngine.GUIContent queueControl = new global::UnityEngine.GUIContent("queueControl");
            public static readonly string[] queueControlNames;
            public static readonly global::UnityEngine.GUIContent queueSlider = new global::UnityEngine.GUIContent("queueSlider");
            public static readonly string[] renderFaceNames;
            public static readonly global::UnityEngine.GUIContent surfaceType = new global::UnityEngine.GUIContent("surfaceType");
            public static readonly string[] surfaceTypeNames;
            public static readonly string[] ztestNames;
            public static readonly global::UnityEngine.GUIContent ztestText = new global::UnityEngine.GUIContent("ztestText");
            public static readonly int[] ztestValues;
            public static readonly string[] zwriteNames;
            public static readonly global::UnityEngine.GUIContent zwriteText = new global::UnityEngine.GUIContent("zwriteText");
            public Styles() { }
        }
        public enum SurfaceType
        {
            Opaque = 0,
            Transparent = 1,
        }
        public bool m_FirstTimeApply;
        public BuiltInBaseShaderGUI() { }
        public override void AssignNewShaderToMaterial(global::UnityEngine.Material material, global::UnityEngine.Shader oldShader, global::UnityEngine.Shader newShader) { }
        public static void DoIntPopup(global::UnityEngine.GUIContent label, global::UnityEditor.MaterialEditor materialEditor, global::UnityEditor.MaterialProperty property, string[] options, int[] optionValues) { }
        public static void DoPopup(global::UnityEngine.GUIContent label, global::UnityEditor.MaterialEditor materialEditor, global::UnityEditor.MaterialProperty property, string[] options) { }
        protected virtual void DrawAdvancedOptions(global::UnityEngine.Material material) { }
        public static void DrawFloatToggleProperty(global::UnityEngine.GUIContent styles, global::UnityEditor.MaterialProperty prop) { }
        protected void DrawQueueOffsetField(global::UnityEditor.MaterialEditor materialEditor, global::UnityEngine.Material material, global::UnityEditor.MaterialProperty[] properties) { }
        protected virtual void DrawSurfaceInputs(global::UnityEngine.Material material) { }
        protected virtual void DrawSurfaceOptions(global::UnityEngine.Material material) { }
        public override void OnGUI(global::UnityEditor.MaterialEditor materialEditor, global::UnityEditor.MaterialProperty[] properties) { }
        public virtual void OnOpenGUI(global::UnityEngine.Material material, global::UnityEditor.MaterialEditor materialEditor, global::UnityEditor.MaterialProperty[] properties) { }
        public static void SetupSurface(global::UnityEngine.Material material) { }
        public override void ValidateMaterial(global::UnityEngine.Material material) { }
    }

    public partial class BuiltInLitGUI : global::UnityEditor.Rendering.BuiltIn.ShaderGraph.BuiltInBaseShaderGUI
    {
        public BuiltInLitGUI() { }
        public static void UpdateMaterial(global::UnityEngine.Material material) { }
    }

    public partial class BuiltInUnlitGUI : global::UnityEditor.Rendering.BuiltIn.ShaderGraph.BuiltInBaseShaderGUI
    {
        public BuiltInUnlitGUI() { }
        public static void UpdateMaterial(global::UnityEngine.Material material) { }
    }

    public enum RenderFace
    {
        Front = 2,
        Back = 1,
        Both = 0,
    }

}
