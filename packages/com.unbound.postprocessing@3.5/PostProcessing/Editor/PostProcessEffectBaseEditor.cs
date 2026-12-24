using System;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

namespace UnityEditor.Rendering.PostProcessing
{
    public class PostProcessEffectBaseEditor
    {
        internal PostProcessEffectSettings target { get; private set; }
        internal SerializedObject serializedObject { get; private set; }
        internal SerializedProperty baseProperty;
        internal SerializedProperty activeProperty;
        Editor m_Inspector;

        internal void Init(PostProcessEffectSettings target, Editor inspector)
        {
            this.target = target;
            m_Inspector = inspector;
            serializedObject = new SerializedObject(target);
            activeProperty = serializedObject.FindProperty("active");
            OnEnable();
        }

        public virtual void OnEnable()
        {
        }

        public virtual void OnDisable()
        {
        }

        public virtual void OnInspectorGUI()
        {
        }

        public virtual string GetDisplayTitle()
        {
            return target != null ? ObjectNames.NicifyVariableName(target.GetType().Name) : string.Empty;
        }

        public void Repaint()
        {
            if (m_Inspector != null)
                m_Inspector.Repaint();
        }

        protected void PropertyField(SerializedParameterOverride property)
        {
            var title = EditorUtilities.GetContent(property.displayName);
            PropertyField(property, title);
        }

        protected void PropertyField(SerializedParameterOverride property, GUIContent title)
        {
            if (property == null || property.value == null)
                return;

            var dispAttr = property.GetAttribute<DisplayNameAttribute>();
            string labelText = dispAttr != null ? dispAttr.displayName : title.text;

            var tooltipAttr = property.GetAttribute<TooltipAttribute>();
            if (tooltipAttr != null && string.IsNullOrEmpty(title.tooltip))
                title = EditorUtilities.GetContent(labelText + "|" + tooltipAttr.tooltip);
            else if (dispAttr != null)
                title = EditorUtilities.GetContent(labelText);

            EditorGUILayout.BeginHorizontal();
            if (property.overrideState != null)
                property.overrideState.boolValue = EditorGUILayout.Toggle(property.overrideState.boolValue, GUILayout.Width(16f));

            using (new EditorGUI.DisabledScope(property.overrideState != null && !property.overrideState.boolValue))
            {
                bool handled = false;
                if (property.attributes != null)
                {
                    for (int i = 0; i < property.attributes.Length; i++)
                    {
                        var dec = EditorUtilities.GetDecorator(property.attributes[i].GetType());
                        if (dec != null && dec.OnGUI(property.value, property.overrideState, title, property.attributes[i]))
                        {
                            handled = true;
                            break;
                        }
                    }
                }

                if (!handled)
                    EditorGUILayout.PropertyField(property.value, title, true);
            }

            EditorGUILayout.EndHorizontal();
        }
    }
}
