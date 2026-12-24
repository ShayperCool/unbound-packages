#if UNITY_EDITOR
using UnityEngine;

namespace UnityEditor.U2D.Aseprite
{
    internal static class TextContent
    {
        public static readonly GUIContent importMode = EditorGUIUtility.TrTextContent("Import Mode", "Choose between importing as an Animated Sprite or a Sprite Sheet.");
        public static readonly GUIContent layerImportMode = EditorGUIUtility.TrTextContent("Layer Import", "Choose whether layers are merged per frame or imported individually.");
        public static readonly GUIContent includeHiddenLayers = EditorGUIUtility.TrTextContent("Include Hidden Layers", "Include layers hidden in Aseprite.");
        public static readonly GUIContent pivotSpace = EditorGUIUtility.TrTextContent("Pivot Space", "Calculate sprite pivots relative to the Aseprite canvas or each sprite locally.");
        public static readonly GUIContent pivotAlignment = EditorGUIUtility.TrTextContent("Pivot Alignment", "Default alignment used for sprite pivots.");
        public static readonly GUIContent customPivotPosition = EditorGUIUtility.TrTextContent("Custom Pivot", "Custom normalized pivot position.");
        public static readonly GUIContent mosaicPadding = EditorGUIUtility.TrTextContent("Mosaic Padding", "External transparent padding between packed sprites in the atlas.");
        public static readonly GUIContent spritePadding = EditorGUIUtility.TrTextContent("Sprite Padding", "Internal transparent padding added to each sprite.");
        public static readonly GUIContent generateModelPrefab = EditorGUIUtility.TrTextContent("Generate Model Prefab", "Generate a GameObject prefab hierarchy for the Aseprite asset.");
        public static readonly GUIContent generateAnimationClips = EditorGUIUtility.TrTextContent("Generate Animation Clips", "Generate AnimationClip and AnimatorController assets from Aseprite tags and frames.");
        public static readonly GUIContent addSortingGroup = EditorGUIUtility.TrTextContent("Add Sorting Group", "Add a SortingGroup component to the root of multi-layer prefabs.");
        public static readonly GUIContent addShadowCasters = EditorGUIUtility.TrTextContent("Add Shadow Casters", "Add URP 2D Shadow Caster components to the generated prefab.");
        public static readonly GUIContent generatePhysicsShape = EditorGUIUtility.TrTextContent("Generate Physics Shape", "Generate default physics outlines from sprite contours.");
    }
}
#endif
