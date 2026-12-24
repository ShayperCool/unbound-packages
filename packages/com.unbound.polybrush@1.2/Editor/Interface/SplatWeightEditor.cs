// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using UnityEngine;
using UnityEngine.Polybrush;

namespace UnityEditor.Polybrush
{
    [CustomEditor(typeof(AttributeLayoutContainer))]
    internal class SplatWeightEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            var container = target as AttributeLayoutContainer;
            if (container == null)
                return;

            EditorGUILayout.LabelField("Shader Attribute Layout", PolyGUI.headerStyle);

            EditorGUI.BeginChangeCheck();
            container.shaderPath = EditorGUILayout.TextField("Shader Path", container.shaderPath);

            if (container.attributes != null)
            {
                for (int i = 0; i < container.attributes.Length; i++)
                {
                    var attr = container.attributes[i];
                    if (attr == null)
                        continue;

                    EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                    attr.propertyTarget = EditorGUILayout.TextField("Property", attr.propertyTarget);
                    attr.channel = (MeshChannel)EditorGUILayout.EnumPopup("Channel", attr.channel);
                    attr.index = (ComponentIndex)EditorGUILayout.EnumPopup("Component", attr.index);
                    attr.range = EditorGUILayout.Vector2Field("Range", attr.range);
                    attr.mask = EditorGUILayout.IntField("Mask Group", attr.mask);
                    attr.isBaseTexture = EditorGUILayout.Toggle("Is Base Texture", attr.isBaseTexture);
                    EditorGUILayout.EndVertical();
                }
            }

            if (EditorGUI.EndChangeCheck())
                EditorUtility.SetDirty(container);
        }
    }
}
