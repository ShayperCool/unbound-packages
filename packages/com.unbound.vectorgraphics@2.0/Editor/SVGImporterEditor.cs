// Clean-room Unbound VectorGraphics SVGImporter Inspector Editor (MIT License)
using System;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace Unity.VectorGraphics.Editor
{
    [CustomEditor(typeof(SVGImporter))]
    [CanEditMultipleObjects]
    internal class SVGImporterEditor : ScriptedImporterEditor
    {
        [NonSerialized]
        public GUIContent[] m_WrapModeContents =
        {
            new GUIContent("Repeat"),
            new GUIContent("Clamp"),
            new GUIContent("Mirror"),
            new GUIContent("Mirror Once")
        };

        [NonSerialized]
        public int[] m_WrapModeValues =
        {
            (int)TextureWrapMode.Repeat,
            (int)TextureWrapMode.Clamp,
            (int)TextureWrapMode.Mirror,
            (int)TextureWrapMode.MirrorOnce
        };

        [NonSerialized]
        public GUIContent[] m_FilterModeContents =
        {
            new GUIContent("Point (no filter)"),
            new GUIContent("Bilinear"),
            new GUIContent("Trilinear")
        };

        [NonSerialized]
        public int[] m_FilterModeValues =
        {
            (int)FilterMode.Point,
            (int)FilterMode.Bilinear,
            (int)FilterMode.Trilinear
        };

        [NonSerialized]
        public GUIContent[] m_SampleCountContents =
        {
            new GUIContent("1x"),
            new GUIContent("2x"),
            new GUIContent("4x"),
            new GUIContent("8x")
        };

        [NonSerialized]
        public int[] m_SampleCountValues = { 1, 2, 4, 8 };

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.PropertyField(serializedObject.FindProperty("m_SvgType"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("m_SvgPixelsPerUnit"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("m_GradientResolution"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("m_ViewportOptions"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("m_Alignment"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("m_CustomPivot"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("m_AdvancedMode"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("m_PreserveSVGImageAspect"));

            serializedObject.ApplyModifiedProperties();
            ApplyRevertGUI();
        }
    }
}
