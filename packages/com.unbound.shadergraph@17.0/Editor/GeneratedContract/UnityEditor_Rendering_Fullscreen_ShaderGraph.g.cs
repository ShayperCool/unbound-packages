// Clean-room Unbound Shader Graph contract types.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace UnityEditor.Rendering.Fullscreen.ShaderGraph
{
    public enum FullscreenCompatibility
    {
        Blit = 0,
        DrawProcedural = 1,
    }

    public partial class FullscreenShaderGUI : global::UnityEditor.ShaderGUI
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
            public static readonly global::UnityEngine.GUIContent alphaBlendOperation = new global::UnityEngine.GUIContent("alphaBlendOperation");
            public static readonly global::UnityEngine.GUIContent blendingMode = new global::UnityEngine.GUIContent("blendingMode");
            public static readonly global::UnityEngine.GUIContent colorBlendOperation = new global::UnityEngine.GUIContent("colorBlendOperation");
            public static readonly global::UnityEngine.GUIContent depthTest = new global::UnityEngine.GUIContent("depthTest");
            public static readonly global::UnityEngine.GUIContent depthWrite = new global::UnityEngine.GUIContent("depthWrite");
            public static readonly global::UnityEngine.GUIContent dstAlphaBlendMode = new global::UnityEngine.GUIContent("dstAlphaBlendMode");
            public static readonly global::UnityEngine.GUIContent dstColorBlendMode = new global::UnityEngine.GUIContent("dstColorBlendMode");
            public static readonly global::UnityEngine.GUIContent srcAlphaBlendMode = new global::UnityEngine.GUIContent("srcAlphaBlendMode");
            public static readonly global::UnityEngine.GUIContent srcColorBlendMode = new global::UnityEngine.GUIContent("srcColorBlendMode");
            public static readonly global::UnityEngine.GUIContent stencil = new global::UnityEngine.GUIContent("stencil");
            public static readonly global::UnityEngine.GUIContent stencilComparison = new global::UnityEngine.GUIContent("stencilComparison");
            public static readonly global::UnityEngine.GUIContent stencilDepthFail = new global::UnityEngine.GUIContent("stencilDepthFail");
            public static readonly global::UnityEngine.GUIContent stencilFail = new global::UnityEngine.GUIContent("stencilFail");
            public static readonly global::UnityEngine.GUIContent stencilPass = new global::UnityEngine.GUIContent("stencilPass");
            public static readonly global::UnityEngine.GUIContent stencilReadMask = new global::UnityEngine.GUIContent("stencilReadMask");
            public static readonly global::UnityEngine.GUIContent stencilRef = new global::UnityEngine.GUIContent("stencilRef");
            public static readonly global::UnityEngine.GUIContent stencilWriteMask = new global::UnityEngine.GUIContent("stencilWriteMask");
            public Styles() { }
        }
        public FullscreenShaderGUI() { }
        public override void AssignNewShaderToMaterial(global::UnityEngine.Material material, global::UnityEngine.Shader oldShader, global::UnityEngine.Shader newShader) { }
        protected virtual void DrawSurfaceInputs(global::UnityEngine.Material material) { }
        protected virtual void DrawSurfaceOptions(global::UnityEngine.Material material) { }
        public override void OnGUI(global::UnityEditor.MaterialEditor materialEditor, global::UnityEditor.MaterialProperty[] properties) { }
        public virtual void OnOpenGUI(global::UnityEngine.Material material, global::UnityEditor.MaterialEditor materialEditor, global::UnityEditor.MaterialProperty[] properties) { }
        public static void SetupSurface(global::UnityEngine.Material material) { }
        public override void ValidateMaterial(global::UnityEngine.Material material) { }
    }

}
