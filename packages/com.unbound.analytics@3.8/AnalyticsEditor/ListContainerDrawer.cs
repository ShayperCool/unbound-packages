// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System.Reflection;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Analytics;

namespace UnityEditor.Analytics
{
    public class ListContainerDrawer : PropertyDrawer
    {
        public class State
        {
            public int lastSelectedIndex;

            public State()
            {
            }
        }

        protected SerializedProperty m_FieldsArray;
        protected int m_LastSelectedIndex;
        protected ReorderableList m_ReorderableList;

        public ListContainerDrawer()
        {
        }

        public static object GetValue(MemberInfo m, object v)
        {
            if (m == null)
                return null;

            if (m is FieldInfo fi)
                return fi.GetValue(v);

            if (m is PropertyInfo pi)
                return pi.GetValue(v, null);

            return null;
        }

        protected virtual string GetListName()
        {
            return string.Empty;
        }

        protected virtual float GetElementHeight()
        {
            return EditorGUIUtility.singleLineHeight;
        }

        protected virtual float GetElementHeight(int index)
        {
            return GetElementHeight();
        }

        protected virtual void DrawHeader(Rect headerRect)
        {
            EditorGUI.LabelField(headerRect, GetListName());
        }

        protected virtual void DrawElement(Rect rect, int index, bool isactive, bool isfocused)
        {
            if (m_FieldsArray == null || index < 0 || index >= m_FieldsArray.arraySize)
                return;

            SerializedProperty elem = m_FieldsArray.GetArrayElementAtIndex(index);
            EditorGUI.PropertyField(rect, elem, GUIContent.none, true);
        }

        public void DrawFooter(Rect footerRect)
        {
            if (m_ReorderableList != null && ReorderableList.defaultBehaviours != null)
                ReorderableList.defaultBehaviours.DrawFooter(footerRect, m_ReorderableList);
        }

        protected virtual void AddElement(ReorderableList list)
        {
            if (m_FieldsArray == null)
                return;
            int idx = m_FieldsArray.arraySize;
            m_FieldsArray.InsertArrayElementAtIndex(idx);
            m_LastSelectedIndex = idx;
        }

        protected virtual void RemoveButton(ReorderableList list)
        {
            if (m_FieldsArray == null || list == null)
                return;
            int idx = list.index;
            if (idx >= 0 && idx < m_FieldsArray.arraySize)
                m_FieldsArray.DeleteArrayElementAtIndex(idx);
        }

        protected virtual void SelectParam(ReorderableList list)
        {
            if (list != null)
                m_LastSelectedIndex = list.index;
        }

        protected void EnsureReorderableList(SerializedProperty property)
        {
            if (property == null)
                return;

            string listName = GetListName();
            m_FieldsArray = !string.IsNullOrEmpty(listName)
                ? property.FindPropertyRelative(listName)
                : null;

            if (m_FieldsArray == null)
                return;

            if (m_ReorderableList == null || m_ReorderableList.serializedProperty != m_FieldsArray)
            {
                m_ReorderableList = new ReorderableList(property.serializedObject, m_FieldsArray, true, true, true, true);
                m_ReorderableList.drawHeaderCallback = DrawHeader;
                m_ReorderableList.drawElementCallback = DrawElement;
                m_ReorderableList.elementHeightCallback = GetElementHeight;
                m_ReorderableList.onAddCallback = AddElement;
                m_ReorderableList.onRemoveCallback = RemoveButton;
                m_ReorderableList.onSelectCallback = SelectParam;
            }
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            EnsureReorderableList(property);
            if (m_ReorderableList != null)
                return m_ReorderableList.GetHeight();
            return EditorGUIUtility.singleLineHeight;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EnsureReorderableList(property);
            if (m_ReorderableList != null)
                m_ReorderableList.DoList(position);
            else
                EditorGUI.PropertyField(position, property, label, true);
        }
    }

    [CustomPropertyDrawer(typeof(AnalyticsEventParamListContainer))]
    public class AnalyticsEventParamListContainerDrawer : ListContainerDrawer
    {
        public AnalyticsEventParamListContainerDrawer()
        {
        }

        protected override string GetListName()
        {
            return "m_Parameters";
        }

        protected override float GetElementHeight()
        {
            return EditorGUIUtility.singleLineHeight + AnalyticsEventTrackerEditor.k_LineMargin;
        }

        protected override float GetElementHeight(int index)
        {
            return GetElementHeight();
        }

        protected override void DrawHeader(Rect headerRect)
        {
            EditorGUI.LabelField(headerRect, "Parameters");
        }

        protected override void DrawElement(Rect rect, int index, bool isactive, bool isfocused)
        {
            base.DrawElement(rect, index, isactive, isfocused);
        }

        protected override void AddElement(ReorderableList list)
        {
            if (m_FieldsArray != null && m_FieldsArray.arraySize >= AnalyticsEventTrackerSettings.paramCountMax)
                return;
            base.AddElement(list);
        }

        protected override void RemoveButton(ReorderableList list)
        {
            base.RemoveButton(list);
        }

        protected override void SelectParam(ReorderableList list)
        {
            base.SelectParam(list);
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            base.OnGUI(position, property, label);
        }
    }

    [CustomPropertyDrawer(typeof(TriggerListContainer))]
    public class TriggerListContainerDrawer : ListContainerDrawer
    {
        public TriggerListContainerDrawer()
        {
        }

        protected override string GetListName()
        {
            return "m_Rules";
        }

        protected override float GetElementHeight()
        {
            return EditorGUIUtility.singleLineHeight + AnalyticsEventTrackerEditor.k_LineMargin;
        }

        protected override void DrawHeader(Rect headerRect)
        {
            EditorGUI.LabelField(headerRect, "Rules");
        }

        protected override void AddElement(ReorderableList list)
        {
            if (m_FieldsArray != null && m_FieldsArray.arraySize >= AnalyticsEventTrackerSettings.triggerRuleCountMax)
                return;
            base.AddElement(list);
        }

        protected override void RemoveButton(ReorderableList list)
        {
            base.RemoveButton(list);
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            base.OnGUI(position, property, label);
        }
    }
}
