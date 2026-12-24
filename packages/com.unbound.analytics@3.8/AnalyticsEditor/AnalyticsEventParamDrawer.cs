// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.Analytics;

namespace UnityEditor.Analytics
{
    [CustomPropertyDrawer(typeof(AnalyticsEventParam))]
    public class AnalyticsEventParamDrawer : PropertyDrawer
    {
        public AnalyticsEventParamDrawer()
        {
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property == null)
                return;

            EditorGUI.BeginProperty(position, label, property);

            SerializedProperty nameProp = property.FindPropertyRelative("m_Name");
            SerializedProperty valProp = property.FindPropertyRelative("m_Value");

            float fieldX = AnalyticsEventTrackerEditor.StandardFieldX(position);
            float labelWidth = Mathf.Max(0f, fieldX - position.x);
            Rect nameRect = new Rect(position.x, position.y, labelWidth, EditorGUIUtility.singleLineHeight);
            Rect valRect = new Rect(fieldX, position.y, AnalyticsEventTrackerEditor.StandardFieldWidth(position), EditorGUIUtility.singleLineHeight);

            if (nameProp != null)
                EditorGUI.PropertyField(nameRect, nameProp, GUIContent.none);
            if (valProp != null)
                EditorGUI.PropertyField(valRect, valProp, GUIContent.none);

            EditorGUI.EndProperty();
        }
    }

    [CustomPropertyDrawer(typeof(StandardEventPayload))]
    public class StandardEventPayloadDrawer : PropertyDrawer
    {
        public StandardEventPayloadDrawer()
        {
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            if (property == null)
                return EditorGUIUtility.singleLineHeight;

            return EditorGUI.GetPropertyHeight(property, label, true);
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property == null)
                return;

            EditorGUI.PropertyField(position, property, label, true);
        }
    }

    [CustomPropertyDrawer(typeof(TrackablePropertyBase), true)]
    public abstract class TrackablePropertyDrawer : PropertyDrawer
    {
        protected string m_EmptyPath = "No Field";
        protected GUIContent m_PathContent = new GUIContent();
        protected Rect m_PathPosition;
        protected SerializedProperty m_PathProperty;
        protected GUIContent m_TargetContent = new GUIContent();
        protected Rect m_TargetPosition;
        protected SerializedProperty m_TargetProperty;

        protected TrackablePropertyDrawer()
        {
        }

        protected abstract void AddMenuItems(
            GenericMenu menu,
            UnityEngine.Object rootTarget,
            object subTarget = null,
            string subMenuPath = null,
            int depth = 0);

        protected GenericMenu DrawPopupMenu()
        {
            var menu = new GenericMenu();
            UnityEngine.Object targetObj = m_TargetProperty != null ? m_TargetProperty.objectReferenceValue : null;
            if (targetObj != null)
                AddMenuItems(menu, targetObj);
            return menu;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property == null)
                return;

            m_TargetProperty = property.FindPropertyRelative("m_Target");
            m_PathProperty = property.FindPropertyRelative("m_Path");

            EditorGUI.BeginProperty(position, label, property);

            float halfWidth = position.width * 0.5f;
            m_TargetPosition = new Rect(position.x, position.y, halfWidth - 2f, EditorGUIUtility.singleLineHeight);
            m_PathPosition = new Rect(position.x + halfWidth + 2f, position.y, halfWidth - 2f, EditorGUIUtility.singleLineHeight);

            if (m_TargetProperty != null)
                EditorGUI.PropertyField(m_TargetPosition, m_TargetProperty, GUIContent.none);

            string currentPath = (m_PathProperty != null && !string.IsNullOrEmpty(m_PathProperty.stringValue))
                ? m_PathProperty.stringValue
                : m_EmptyPath;
            m_PathContent.text = currentPath;

            if (EditorGUI.DropdownButton(m_PathPosition, m_PathContent, FocusType.Keyboard))
            {
                GenericMenu menu = DrawPopupMenu();
                menu.DropDown(m_PathPosition);
            }

            EditorGUI.EndProperty();
        }
    }

    [CustomPropertyDrawer(typeof(TrackableField), true)]
    public class TrackableFieldDrawer : PropertyDrawer
    {
        public TrackableFieldDrawer()
        {
        }

        public GenericMenu FieldSelectMenu(UnityEngine.Object target, string[] validTypes)
        {
            var menu = new GenericMenu();
            if (target == null)
                return menu;

            PropertyInfo[] props = target.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public);
            for (int i = 0; i < props.Length; i++)
            {
                PropertyInfo prop = props[i];
                if (!prop.CanRead || prop.GetIndexParameters().Length > 0)
                    continue;

                if (validTypes != null && validTypes.Length > 0 && !IsTypeAllowed(prop.PropertyType, validTypes))
                    continue;

                string propName = prop.Name;
                menu.AddItem(new GUIContent(propName), false, () => { });
            }

            return menu;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property == null)
                return;

            EditorGUI.BeginProperty(position, label, property);

            SerializedProperty targetProp = property.FindPropertyRelative("m_Target");
            SerializedProperty pathProp = property.FindPropertyRelative("m_Path");

            float halfWidth = position.width * 0.5f;
            Rect targetRect = new Rect(position.x, position.y, halfWidth - 2f, EditorGUIUtility.singleLineHeight);
            Rect pathRect = new Rect(position.x + halfWidth + 2f, position.y, halfWidth - 2f, EditorGUIUtility.singleLineHeight);

            if (targetProp != null)
                EditorGUI.PropertyField(targetRect, targetProp, GUIContent.none);
            if (pathProp != null)
                EditorGUI.PropertyField(pathRect, pathProp, GUIContent.none);

            EditorGUI.EndProperty();
        }

        private static bool IsTypeAllowed(Type propertyType, string[] validTypes)
        {
            if (propertyType == null)
                return false;

            string fullName = propertyType.FullName;
            string aqn = propertyType.AssemblyQualifiedName;
            for (int i = 0; i < validTypes.Length; i++)
            {
                string allowed = validTypes[i];
                if (string.Equals(allowed, fullName, StringComparison.Ordinal) ||
                    string.Equals(allowed, aqn, StringComparison.Ordinal))
                    return true;
            }
            return false;
        }
    }

    public class TrackableTriggerDrawer : PropertyDrawer
    {
        public TrackableTriggerDrawer()
        {
        }
    }
}
