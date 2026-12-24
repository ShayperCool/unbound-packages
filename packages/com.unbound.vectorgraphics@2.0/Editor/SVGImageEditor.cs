// Clean-room Unbound VectorGraphics SVGImage Inspector Editor (MIT License)
using UnityEditor;
using UnityEditor.UI;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.UI;

namespace Unity.VectorGraphics
{
    [CustomEditor(typeof(SVGImage), isFallback = true)]
    [CanEditMultipleObjects]
    [MovedFrom("")]
    public class SVGImageEditor : GraphicEditor
    {
        private SerializedProperty m_Sprite;
        private SerializedProperty m_PreserveAspect;

        public SVGImageEditor()
        {
        }

        [MenuItem("GameObject/UI/SVG Image", false, 2002)]
        public static void AddSVGImage(MenuCommand menuCommand)
        {
            var go = new GameObject("SVG Image", typeof(RectTransform), typeof(CanvasRenderer), typeof(SVGImage));
            GameObject parent = menuCommand?.context as GameObject;
            if (parent != null)
            {
                GameObjectUtility.SetParentAndAlign(go, parent);
            }
            Undo.RegisterCreatedObjectUndo(go, "Create SVG Image");
            Selection.activeGameObject = go;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            m_Sprite = serializedObject.FindProperty("m_Sprite");
            m_PreserveAspect = serializedObject.FindProperty("m_PreserveAspect");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.PropertyField(m_Sprite);
            AppearanceControlsGUI();
            RaycastControlsGUI();
            EditorGUILayout.PropertyField(m_PreserveAspect);

            serializedObject.ApplyModifiedProperties();
        }
    }
}
