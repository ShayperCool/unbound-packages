// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System.IO;
using UnityEngine;
using UnityEngine.Polybrush;

namespace UnityEditor.Polybrush
{
    [CustomEditor(typeof(TextAsset))]
    internal class AttributeLayoutJsonEditor : Editor
    {
        [SerializeField]
        private AttributeLayoutContainer container;

        [SerializeField]
        private Editor editor;

        [SerializeField]
        private bool modified;

        private bool m_IsPolybrushMetadata;

        void OnEnable()
        {
            m_IsPolybrushMetadata = false;
            modified = false;

            if (target == null)
                return;

            string path = AssetDatabase.GetAssetPath(target);
            if (string.IsNullOrEmpty(path) || !path.EndsWith(".pbs.json", System.StringComparison.OrdinalIgnoreCase))
                return;

            m_IsPolybrushMetadata = true;
            var textAsset = target as TextAsset;
            if (textAsset != null)
            {
                container = CreateInstance<AttributeLayoutContainer>();
                JsonUtility.FromJsonOverwrite(textAsset.text, container);
                editor = CreateEditor(container);
            }
        }

        void OnDisable()
        {
            if (editor != null)
            {
                DestroyImmediate(editor);
                editor = null;
            }
            if (container != null)
            {
                DestroyImmediate(container);
                container = null;
            }
        }

        public override void OnInspectorGUI()
        {
            if (!m_IsPolybrushMetadata || container == null || editor == null)
            {
                base.OnInspectorGUI();
                return;
            }

            bool prevEnabled = GUI.enabled;
            GUI.enabled = true;

            EditorGUI.BeginChangeCheck();
            editor.OnInspectorGUI();
            if (EditorGUI.EndChangeCheck())
                modified = true;

            EditorGUILayout.Space(4f);
            using (new EditorGUI.DisabledScope(!modified))
            {
                if (GUILayout.Button("Save Metadata JSON"))
                {
                    string path = AssetDatabase.GetAssetPath(target);
                    if (!string.IsNullOrEmpty(path))
                    {
                        ShaderMetaDataUtility.WriteMetaData(container, path);
                        modified = false;
                    }
                }
            }

            GUI.enabled = prevEnabled;
        }
    }
}
