// MIT License - Copyright (c) 2026 Unbound Contributors
using System;
using System.Collections;
using System.Linq.Expressions;
using System.Reflection;
using UnityEditor;

namespace Cinemachine.Editor
{
    public static class SerializedPropertyHelper
    {
        public static string PropertyName(Expression<Func<object>> exp)
        {
            MemberExpression body = exp.Body as MemberExpression;
            if (body == null && exp.Body is UnaryExpression ubody)
                body = ubody.Operand as MemberExpression;
            return body != null ? body.Member.Name : string.Empty;
        }

        public static SerializedProperty FindProperty(this SerializedObject obj, Expression<Func<object>> exp)
        {
            return obj.FindProperty(PropertyName(exp));
        }

        public static SerializedProperty FindPropertyRelative(this SerializedProperty obj, Expression<Func<object>> exp)
        {
            return obj.FindPropertyRelative(PropertyName(exp));
        }

        public static object GetPropertyValue(SerializedProperty property)
        {
            if (property == null || property.serializedObject == null)
                return null;
            string path = property.propertyPath.Replace(".Array.data[", "[");
            object obj = property.serializedObject.targetObject;
            string[] elements = path.Split('.');
            for (int i = 0; i < elements.Length && obj != null; ++i)
            {
                string element = elements[i];
                if (element.Contains("["))
                {
                    int openIdx = element.IndexOf('[');
                    string elementName = element.Substring(0, openIdx);
                    int index = Convert.ToInt32(element.Substring(openIdx + 1, element.Length - openIdx - 2));
                    obj = GetValueImp(obj, elementName, index);
                }
                else
                {
                    obj = GetValueImp(obj, element);
                }
            }
            return obj;
        }

        private static object GetValueImp(object source, string name)
        {
            if (source == null)
                return null;
            Type type = source.GetType();
            while (type != null)
            {
                FieldInfo f = type.GetField(name, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
                if (f != null)
                    return f.GetValue(source);
                PropertyInfo p = type.GetProperty(name, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                if (p != null)
                    return p.GetValue(source, null);
                type = type.BaseType;
            }
            return null;
        }

        private static object GetValueImp(object source, string name, int index)
        {
            if (!(GetValueImp(source, name) is IEnumerable enumerable))
                return null;
            IEnumerator enm = enumerable.GetEnumerator();
            for (int i = 0; i <= index; ++i)
            {
                if (!enm.MoveNext())
                    return null;
            }
            return enm.Current;
        }
    }
}
