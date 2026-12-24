using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine.Rendering.PostProcessing;

namespace UnityEditor.Rendering.PostProcessing
{
    public class DefaultPostProcessEffectEditor : PostProcessEffectBaseEditor
    {
        readonly List<SerializedParameterOverride> m_Properties = new List<SerializedParameterOverride>();

        public override void OnEnable()
        {
            m_Properties.Clear();
            if (target == null || serializedObject == null)
                return;

            var fields = target.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            for (int i = 0; i < fields.Length; i++)
            {
                var field = fields[i];
                if (!field.FieldType.IsSubclassOf(typeof(ParameterOverride)))
                    continue;
                if (field.Name == "enabled")
                    continue;

                var prop = serializedObject.FindProperty(field.Name);
                if (prop == null)
                    continue;

                var attrs = (Attribute[])field.GetCustomAttributes(typeof(Attribute), false);
                m_Properties.Add(new SerializedParameterOverride(prop, attrs));
            }
        }

        public override void OnInspectorGUI()
        {
            for (int i = 0; i < m_Properties.Count; i++)
                PropertyField(m_Properties[i]);
        }
    }
}
