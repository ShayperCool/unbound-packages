#if UNITY_EDITOR
using UnityEditor.AssetImporters;
using UnityEngine;

namespace UnityEditor.U2D.Aseprite
{
    [CustomEditor(typeof(AsepriteImporter))]
    [CanEditMultipleObjects]
    internal class AsepriteImporterEditor : ScriptedImporterEditor
    {
        private SerializedProperty m_AsepriteImporterSettings;
        private SerializedProperty m_TextureImporterSettings;
        private SerializedProperty m_GeneratePhysicsShape;

        public override void OnEnable()
        {
            base.OnEnable();
            m_AsepriteImporterSettings = serializedObject.FindProperty("m_AsepriteImporterSettings");
            m_TextureImporterSettings = serializedObject.FindProperty("m_TextureImporterSettings");
            m_GeneratePhysicsShape = serializedObject.FindProperty("m_GeneratePhysicsShape");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            if (m_AsepriteImporterSettings != null)
            {
                EditorGUILayout.PropertyField(m_AsepriteImporterSettings.FindPropertyRelative("m_FileImportMode"), TextContent.importMode);
                EditorGUILayout.PropertyField(m_AsepriteImporterSettings.FindPropertyRelative("m_LayerImportMode"), TextContent.layerImportMode);
                EditorGUILayout.PropertyField(m_AsepriteImporterSettings.FindPropertyRelative("m_ImportHiddenLayers"), TextContent.includeHiddenLayers);
                EditorGUILayout.PropertyField(m_AsepriteImporterSettings.FindPropertyRelative("m_DefaultPivotSpace"), TextContent.pivotSpace);
                EditorGUILayout.PropertyField(m_AsepriteImporterSettings.FindPropertyRelative("m_DefaultPivotAlignment"), TextContent.pivotAlignment);
                EditorGUILayout.PropertyField(m_AsepriteImporterSettings.FindPropertyRelative("m_CustomPivotPosition"), TextContent.customPivotPosition);
                EditorGUILayout.PropertyField(m_AsepriteImporterSettings.FindPropertyRelative("m_MosaicPadding"), TextContent.mosaicPadding);
                EditorGUILayout.PropertyField(m_AsepriteImporterSettings.FindPropertyRelative("m_SpritePadding"), TextContent.spritePadding);
                EditorGUILayout.PropertyField(m_AsepriteImporterSettings.FindPropertyRelative("m_GenerateModelPrefab"), TextContent.generateModelPrefab);
                EditorGUILayout.PropertyField(m_AsepriteImporterSettings.FindPropertyRelative("m_GenerateAnimationClips"), TextContent.generateAnimationClips);
                EditorGUILayout.PropertyField(m_AsepriteImporterSettings.FindPropertyRelative("m_AddSortingGroup"), TextContent.addSortingGroup);
#if ENABLE_URP
                EditorGUILayout.PropertyField(m_AsepriteImporterSettings.FindPropertyRelative("m_AddShadowCasters"), TextContent.addShadowCasters);
#endif
            }

            if (m_GeneratePhysicsShape != null)
                EditorGUILayout.PropertyField(m_GeneratePhysicsShape, TextContent.generatePhysicsShape);

            if (m_TextureImporterSettings != null)
            {
                var ppu = m_TextureImporterSettings.FindPropertyRelative("m_SpritePixelsToUnits");
                if (ppu != null)
                    EditorGUILayout.PropertyField(ppu);
            }

            serializedObject.ApplyModifiedProperties();
            ApplyRevertGUI();
        }
    }
}
#endif
