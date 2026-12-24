// MIT License - Copyright (c) 2026 Unbound Contributors
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using Cinemachine.Utility;
using UnityEditor;
using UnityEngine;

namespace Cinemachine.Editor
{
    public class BaseEditor<T> : UnityEditor.Editor where T : class
    {
        protected T Target => target as T;

        private readonly List<string> mAdditionalExcluded = new List<string>();
        private readonly HashSet<string> mExcludedSet = new HashSet<string>();

        protected SerializedProperty FindAndExcludeProperty<TValue>(Expression<Func<T, TValue>> expr)
        {
            SerializedProperty p = FindProperty(expr);
            if (p != null)
                ExcludeProperty(p.name);
            return p;
        }

        protected SerializedProperty FindProperty<TValue>(Expression<Func<T, TValue>> expr)
        {
            return serializedObject.FindProperty(FieldPath(expr));
        }

        protected string FieldPath<TValue>(Expression<Func<T, TValue>> expr)
        {
            return ReflectionHelpers.GetFieldPath(expr);
        }

        protected virtual List<string> GetExcludedPropertiesInInspector()
        {
            var excluded = new List<string> { "m_Script" };
            GetExcludedPropertiesInInspector(excluded);
            return excluded;
        }

        protected virtual void GetExcludedPropertiesInInspector(List<string> excluded)
        {
            if (excluded != null && !excluded.Contains("m_Script"))
                excluded.Add("m_Script");
        }

        protected void ExcludeProperty(string propertyName)
        {
            if (!string.IsNullOrEmpty(propertyName))
            {
                mAdditionalExcluded.Add(propertyName);
                mExcludedSet.Add(propertyName);
            }
        }

        protected bool IsPropertyExcluded(string propertyName)
        {
            return mExcludedSet.Contains(propertyName);
        }

        public override void OnInspectorGUI()
        {
            BeginInspector();
            DrawRemainingPropertiesInInspector();
        }

        protected virtual void BeginInspector()
        {
            mAdditionalExcluded.Clear();
            mExcludedSet.Clear();
            var excluded = GetExcludedPropertiesInInspector();
            if (excluded != null)
            {
                for (int i = 0; i < excluded.Count; ++i)
                    mExcludedSet.Add(excluded[i]);
            }
            serializedObject.Update();
        }

        protected virtual void DrawPropertyInInspector(SerializedProperty p)
        {
            if (p != null && !IsPropertyExcluded(p.name))
            {
                EditorGUI.BeginChangeCheck();
                EditorGUILayout.PropertyField(p, true);
                if (EditorGUI.EndChangeCheck())
                    serializedObject.ApplyModifiedProperties();
                ExcludeProperty(p.name);
            }
        }

        protected void DrawRemainingPropertiesInInspector()
        {
            EditorGUI.BeginChangeCheck();
            SerializedProperty prop = serializedObject.GetIterator();
            bool enterChildren = true;
            while (prop.NextVisible(enterChildren))
            {
                enterChildren = false;
                if (!IsPropertyExcluded(prop.name))
                    EditorGUILayout.PropertyField(prop, true);
            }
            if (EditorGUI.EndChangeCheck())
                serializedObject.ApplyModifiedProperties();
        }
    }
}
