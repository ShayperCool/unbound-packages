using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor.Build.Pipeline.Interfaces;

namespace UnityEditor.Build.Pipeline.Injector
{
    public enum ContextUsage
    {
        InOut = 0,
        In = 1,
        Out = 2
    }

    [AttributeUsage(AttributeTargets.Field)]
    public class InjectContextAttribute : Attribute
    {
        public ContextUsage Usage { get; set; }
        public bool Optional { get; set; }

        public InjectContextAttribute(ContextUsage usage = ContextUsage.InOut, bool optional = false)
        {
            Usage = usage;
            Optional = optional;
        }
    }

    internal static class ContextInjector
    {
        private readonly struct InjectedField
        {
            public readonly FieldInfo Field;
            public readonly ContextUsage Usage;
            public readonly bool Optional;

            public InjectedField(FieldInfo field, ContextUsage usage, bool optional)
            {
                Field = field;
                Usage = usage;
                Optional = optional;
            }
        }

        private static readonly ConcurrentDictionary<Type, InjectedField[]> s_FieldCache =
            new ConcurrentDictionary<Type, InjectedField[]>();

        private static InjectedField[] GetInjectedFields(Type type)
        {
            return s_FieldCache.GetOrAdd(type, static t =>
            {
                var list = new List<InjectedField>();
                Type cur = t;
                while (cur != null && cur != typeof(object))
                {
                    var fields = cur.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                    for (int i = 0; i < fields.Length; i++)
                    {
                        var field = fields[i];
                        var attr = field.GetCustomAttribute<InjectContextAttribute>(inherit: true);
                        if (attr != null)
                        {
                            bool isBuildContextIn = attr.Usage == ContextUsage.In && typeof(IBuildContext).IsAssignableFrom(field.FieldType);
                            if (!isBuildContextIn && !typeof(IContextObject).IsAssignableFrom(field.FieldType))
                            {
                                throw new InvalidOperationException(
                                    $"Field '{field.Name}' on '{t.FullName}' has [InjectContext] but its type '{field.FieldType.FullName}' does not implement IContextObject.");
                            }
                            list.Add(new InjectedField(field, attr.Usage, attr.Optional));
                        }
                    }
                    cur = cur.BaseType;
                }
                return list.Count == 0 ? Array.Empty<InjectedField>() : list.ToArray();
            });
        }

        public static void Inject(IBuildContext context, object obj)
        {
            if (context == null)
                throw new ArgumentNullException(nameof(context));
            if (obj == null)
                throw new ArgumentNullException(nameof(obj));

            var fields = GetInjectedFields(obj.GetType());
            for (int i = 0; i < fields.Length; i++)
            {
                var entry = fields[i];
                if (entry.Usage == ContextUsage.Out)
                    continue;

                if (typeof(IBuildContext).IsAssignableFrom(entry.Field.FieldType))
                {
                    if (entry.Field.FieldType.IsInstanceOfType(context))
                        entry.Field.SetValue(obj, context);
                    else if (entry.Optional)
                        entry.Field.SetValue(obj, null);
                    else
                        throw new Exception(
                            $"Required build context of type '{entry.Field.FieldType.FullName}' for field '{entry.Field.Name}' on '{obj.GetType().Name}' is not compatible with '{context.GetType().FullName}'.");
                    continue;
                }

                if (context.TryGetContextObject(entry.Field.FieldType, out var value))
                {
                    entry.Field.SetValue(obj, value);
                }
                else if (entry.Optional)
                {
                    entry.Field.SetValue(obj, null);
                }
                else
                {
                    throw new Exception(
                        $"Required context object of type '{entry.Field.FieldType.FullName}' for field '{entry.Field.Name}' on '{obj.GetType().Name}' was not found in BuildContext.");
                }
            }
        }

        public static void Extract(IBuildContext context, object obj)
        {
            if (context == null)
                throw new ArgumentNullException(nameof(context));
            if (obj == null)
                throw new ArgumentNullException(nameof(obj));

            var fields = GetInjectedFields(obj.GetType());
            for (int i = 0; i < fields.Length; i++)
            {
                var entry = fields[i];
                if (entry.Usage == ContextUsage.In)
                    continue;

                var value = (IContextObject)entry.Field.GetValue(obj);
                if (value == null)
                {
                    if (!entry.Optional)
                    {
                        throw new Exception(
                            $"Required output context object of type '{entry.Field.FieldType.FullName}' for field '{entry.Field.Name}' on '{obj.GetType().Name}' was null after task execution.");
                    }
                    continue;
                }

                if (entry.Field.FieldType.IsInterface)
                {
                    context.SetContextObject(entry.Field.FieldType, value);
                    Type[] baseInterfaces = entry.Field.FieldType.GetInterfaces();
                    for (int j = 0; j < baseInterfaces.Length; j++)
                    {
                        Type baseIf = baseInterfaces[j];
                        if (baseIf != typeof(IContextObject) && typeof(IContextObject).IsAssignableFrom(baseIf))
                            context.SetContextObject(baseIf, value);
                    }
                }
                else
                {
                    context.SetContextObject(value);
                }
            }
        }
    }
}
