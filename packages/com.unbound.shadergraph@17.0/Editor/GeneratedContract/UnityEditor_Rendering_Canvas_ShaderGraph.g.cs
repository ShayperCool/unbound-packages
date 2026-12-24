// Clean-room Unbound Shader Graph contract types.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace UnityEditor.Rendering.Canvas.ShaderGraph
{
    public partial class CanvasShaderGUI : global::UnityEditor.ShaderGUI
    {
        [global::System.Flags]
        protected enum Expandable
        {
            SurfaceOptions = 1,
            SurfaceInputs = 2,
        }
        protected partial class Styles
        {
            public static readonly global::UnityEngine.GUIContent SurfaceInputs = new global::UnityEngine.GUIContent("SurfaceInputs");
            public static readonly global::UnityEngine.GUIContent SurfaceOptions = new global::UnityEngine.GUIContent("SurfaceOptions");
            public Styles() { }
        }
        public bool m_FirstTimeApply;
        public CanvasShaderGUI() { }
        public override void AssignNewShaderToMaterial(global::UnityEngine.Material material, global::UnityEngine.Shader oldShader, global::UnityEngine.Shader newShader) { }
        protected virtual void DrawSurfaceInputs(global::UnityEngine.Material material) { }
        public override void OnGUI(global::UnityEditor.MaterialEditor materialEditor, global::UnityEditor.MaterialProperty[] properties) { }
        public virtual void OnOpenGUI(global::UnityEngine.Material material, global::UnityEditor.MaterialEditor materialEditor, global::UnityEditor.MaterialProperty[] properties) { }
        public static void SetupSurface(global::UnityEngine.Material material) { }
        public override void ValidateMaterial(global::UnityEngine.Material material) { }
    }

}
