// Clean-room ResourceReloader for [Reload] and [ReloadGroup] fields on SRP resources/features.
using System;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace UnityEngine.Rendering
{
    public static partial class ResourceReloader
    {
        public static void EnsureResources<T, S>(
            bool forceReload,
            ref T resources,
            string resourcePath,
            Func<S, bool> checker,
            S settings)
            where T : RenderPipelineResources
            where S : RenderPipelineGlobalSettings
        {
            if (resources != null && (forceReload || checker == null || checker(settings)))
                ReloadAllNullIn(resources, resourcePath);
        }

        public static bool ReloadAllNullIn(object container, string basePath)
        {
            var (changed, _) = TryReloadAllNullIn(container, basePath);
            return changed;
        }

        public static (bool, bool) TryReloadAllNullIn(object container, string basePath)
        {
            if (container == null)
                return (false, false);

#if UNITY_EDITOR
            bool changed = false;
            bool allFound = true;
            ReloadContainerFields(container, basePath ?? string.Empty, ref changed, ref allFound);
            return (changed, allFound);
#else
            return (false, true);
#endif
        }

#if UNITY_EDITOR
        private static void ReloadContainerFields(object container, string basePath, ref bool changed, ref bool allFound)
        {
            if (container == null)
                return;

            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            for (Type type = container.GetType(); type != null && type != typeof(object); type = type.BaseType)
            {
                var fields = type.GetFields(flags | BindingFlags.DeclaredOnly);
                for (int i = 0; i < fields.Length; i++)
                {
                    var field = fields[i];
                    var reloadAttr = field.GetCustomAttribute<ReloadAttribute>();
                    if (reloadAttr != null)
                    {
                        ReloadField(container, field, reloadAttr, basePath, ref changed, ref allFound);
                        continue;
                    }

                    if (field.GetCustomAttribute<ReloadGroupAttribute>() != null)
                    {
                        object sub = field.GetValue(container);
                        if (sub == null && !field.FieldType.IsAbstract && field.FieldType.GetConstructor(Type.EmptyTypes) != null)
                        {
                            sub = Activator.CreateInstance(field.FieldType);
                            field.SetValue(container, sub);
                            changed = true;
                        }
                        if (sub != null)
                            ReloadContainerFields(sub, basePath, ref changed, ref allFound);
                    }
                }
            }
        }

        private static UnityEngine.Object LoadResource(string relPath, Type assetType, ReloadAttribute.Package package, string basePath)
        {
            if (string.IsNullOrEmpty(relPath))
                return null;

            if (package == ReloadAttribute.Package.Builtin || package == ReloadAttribute.Package.BuiltinExtra)
            {
                var builtin = Resources.GetBuiltinResource(assetType, relPath);
                if (builtin != null)
                    return builtin;
            }

            string normalizedRel = relPath.Replace('\\', '/').TrimStart('/');
            string fullPath = string.IsNullOrEmpty(basePath)
                ? normalizedRel
                : basePath.Replace('\\', '/').TrimEnd('/') + "/" + normalizedRel;

            var loaded = UnityEditor.AssetDatabase.LoadAssetAtPath(fullPath, assetType);
            if (loaded != null)
                return loaded;

            // Also try loading directly by relPath if caller passed a full Packages/... path
            if (normalizedRel.StartsWith("Packages/", StringComparison.OrdinalIgnoreCase) ||
                normalizedRel.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
            {
                return UnityEditor.AssetDatabase.LoadAssetAtPath(normalizedRel, assetType);
            }

            return null;
        }

        private static void ReloadField(object container, FieldInfo field, ReloadAttribute attr, string basePath, ref bool changed, ref bool allFound)
        {
            if (attr.paths == null || attr.paths.Length == 0)
                return;

            Type fieldType = field.FieldType;
            if (fieldType.IsArray)
            {
                Type elemType = fieldType.GetElementType();
                var arr = field.GetValue(container) as Array;
                if (arr == null || arr.Length != attr.paths.Length)
                {
                    arr = Array.CreateInstance(elemType, attr.paths.Length);
                    field.SetValue(container, arr);
                    changed = true;
                }

                for (int i = 0; i < attr.paths.Length; i++)
                {
                    var cur = arr.GetValue(i) as UnityEngine.Object;
                    if (cur == null)
                    {
                        var loaded = LoadResource(attr.paths[i], elemType, attr.package, basePath);
                        if (loaded != null)
                        {
                            arr.SetValue(loaded, i);
                            changed = true;
                        }
                        else
                        {
                            allFound = false;
                        }
                    }
                }
            }
            else if (typeof(UnityEngine.Object).IsAssignableFrom(fieldType))
            {
                var cur = field.GetValue(container) as UnityEngine.Object;
                if (cur == null)
                {
                    var loaded = LoadResource(attr.paths[0], fieldType, attr.package, basePath);
                    if (loaded != null)
                    {
                        field.SetValue(container, loaded);
                        changed = true;
                    }
                    else
                    {
                        allFound = false;
                    }
                }
            }
        }
#endif
    }
}
