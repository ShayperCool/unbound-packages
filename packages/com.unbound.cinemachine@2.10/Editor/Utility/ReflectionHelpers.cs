// MIT License - Copyright (c) 2026 Unbound Contributors
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;
using System.Text;

namespace Cinemachine.Utility
{
    [DocumentationSorting(DocumentationSortingAttribute.Level.API)]
    public static class ReflectionHelpers
    {
        public static void CopyFields(
            object src, object dst,
            BindingFlags bindingAttr = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
        {
            if (src != null && dst != null)
            {
                Type type = src.GetType();
                FieldInfo[] fields = type.GetFields(bindingAttr);
                for (int i = 0; i < fields.Length; ++i)
                {
                    if (!fields[i].IsStatic)
                        fields[i].SetValue(dst, fields[i].GetValue(src));
                }
            }
        }

        public static T AccessInternalField<T>(this Type type, object obj, string memberName)
        {
            if (string.IsNullOrEmpty(memberName) || type == null)
                return default;

            BindingFlags bindingFlags = BindingFlags.NonPublic;
            if (obj != null)
                bindingFlags |= BindingFlags.Instance;
            else
                bindingFlags |= BindingFlags.Static;

            FieldInfo field = type.GetField(memberName, bindingFlags);
            if (field != null && field.FieldType == typeof(T))
                return (T)field.GetValue(obj);
            return default;
        }

        public static object GetParentObject(string path, object obj)
        {
            if (string.IsNullOrEmpty(path) || obj == null)
                return obj;
            string[] fields = path.Split('.');
            if (fields.Length == 1)
                return obj;

            FieldInfo info = obj.GetType().GetField(fields[0], BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (info == null)
                return null;
            obj = info.GetValue(obj);
            return GetParentObject(string.Join(".", fields, 1, fields.Length - 1), obj);
        }

        public static string GetFieldPath<TType, TValue>(Expression<Func<TType, TValue>> expr)
        {
            MemberExpression me;
            switch (expr.Body.NodeType)
            {
                case ExpressionType.MemberAccess:
                    me = expr.Body as MemberExpression;
                    break;
                case ExpressionType.Convert:
                case ExpressionType.ConvertChecked:
                    me = (expr.Body as UnaryExpression)?.Operand as MemberExpression;
                    break;
                default:
                    throw new InvalidOperationException("Expression must be a member access expression.");
            }

            var members = new List<string>();
            while (me != null)
            {
                members.Add(me.Member.Name);
                me = me.Expression as MemberExpression;
            }

            var sb = new StringBuilder();
            for (int i = members.Count - 1; i >= 0; --i)
            {
                sb.Append(members[i]);
                if (i > 0)
                    sb.Append('.');
            }
            return sb.ToString();
        }

        public static IEnumerable<Type> GetTypesInAssembly(Assembly assembly, Predicate<Type> predicate)
        {
            if (assembly == null)
                return Array.Empty<Type>();

            Type[] types;
            try
            {
                types = assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException e)
            {
                types = e.Types;
            }

            var list = new List<Type>();
            if (types != null)
            {
                for (int i = 0; i < types.Length; ++i)
                {
                    if (types[i] != null && (predicate == null || predicate(types[i])))
                        list.Add(types[i]);
                }
            }
            return list;
        }

        public static IEnumerable<Type> GetTypesInAllDependentAssemblies(Predicate<Type> predicate)
        {
            var list = new List<Type>();
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; ++i)
            {
                foreach (var t in GetTypesInAssembly(assemblies[i], predicate))
                    list.Add(t);
            }
            return list;
        }

        public static Type GetTypeInAllDependentAssemblies(string typeName)
        {
            foreach (var t in GetTypesInAllDependentAssemblies(t => t.Name == typeName || t.FullName == typeName))
                return t;
            return null;
        }
    }
}
