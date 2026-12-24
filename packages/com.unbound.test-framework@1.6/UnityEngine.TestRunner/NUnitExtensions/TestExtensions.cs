// MIT License - Copyright (c) 2026 Unbound Contributors

using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;
using UnityEngine.TestTools;

namespace UnityEngine.TestRunner.NUnitExtensions
{
    internal static class TestExtensions
    {
        internal const string ChildIndexProperty = "childIndex";
        internal const string RepeatIterationProperty = "repeatIteration";
        internal const string RetryIterationProperty = "retryIteration";
        internal const string PlatformProperty = "platform";

        public static List<string> GetAllCategoriesFromTest(this ITest test)
        {
            var categories = new List<string>();
            if (test == null)
                return categories;

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var current = test;
            while (current != null)
            {
                if (current.Properties != null && current.Properties.ContainsKey(PropertyNames.Category))
                {
                    var list = current.Properties[PropertyNames.Category];
                    for (int i = 0; i < list.Count; i++)
                    {
                        var cat = list[i] as string;
                        if (!string.IsNullOrEmpty(cat) && seen.Add(cat))
                            categories.Add(cat);
                    }
                }
                current = current.Parent;
            }
            return categories;
        }

        public static void ParseForNameDuplicates(this ITest test)
        {
            if (test == null || !test.HasChildren)
                return;

            var children = test.Tests;
            int count = children.Count;
            if (count > 1)
            {
                var groups = new Dictionary<string, List<ITest>>(count, StringComparer.Ordinal);
                for (int i = 0; i < count; i++)
                {
                    var child = children[i];
                    var key = child.FullName ?? string.Empty;
                    if (!groups.TryGetValue(key, out var list))
                    {
                        list = new List<ITest>(1);
                        groups[key] = list;
                    }
                    list.Add(child);
                }

                foreach (var kv in groups)
                {
                    var list = kv.Value;
                    if (list.Count > 1)
                    {
                        for (int i = 0; i < list.Count; i++)
                        {
                            list[i].Properties.Set(ChildIndexProperty, i);
                        }
                    }
                }
            }

            for (int i = 0; i < count; i++)
            {
                children[i].ParseForNameDuplicates();
            }
        }

        public static int GetChildIndex(this ITest test)
        {
            if (test?.Properties != null && test.Properties.ContainsKey(ChildIndexProperty))
            {
                var val = test.Properties.Get(ChildIndexProperty);
                if (val is int idx)
                    return idx;
            }
            return -1;
        }

        public static bool HasChildIndex(this ITest test)
        {
            return test?.Properties != null && test.Properties.ContainsKey(ChildIndexProperty);
        }

        public static string GetFullName(this ITest test)
        {
            if (test == null)
                return string.Empty;

            if (test.HasChildIndex())
                return $"{test.FullName}[{test.GetChildIndex()}]";

            return test.FullName ?? string.Empty;
        }

        public static string GetFullNameWithoutDllPath(this ITest test)
        {
            if (test == null)
                return string.Empty;

            if (test is TestAssembly)
                return Path.GetFileName(test.FullName ?? test.Name ?? string.Empty);

            return test.FullName ?? string.Empty;
        }

        public static string GetUniqueName(this ITest test)
        {
            if (test == null)
                return string.Empty;

            string assemblyName = FindAssemblyName(test);
            string fullName = test.GetFullName();

            if (!string.IsNullOrEmpty(assemblyName))
            {
                if (test is TestAssembly)
                    return $"[{assemblyName}]";
                return $"[{assemblyName}][{fullName}]";
            }

            return fullName;
        }

        public static string GetParentId(this ITest test)
        {
            return test?.Parent?.Id;
        }

        public static string GetParentFullName(this ITest test)
        {
            return test?.Parent?.FullName;
        }

        public static string GetParentUniqueName(this ITest test)
        {
            return test?.Parent != null ? test.Parent.GetUniqueName() : null;
        }

        public static string GetSkipReason(this ITest test)
        {
            if (test?.Properties == null || !test.Properties.ContainsKey(PropertyNames.SkipReason))
                return null;
            return test.Properties.Get(PropertyNames.SkipReason) as string;
        }

        public static int GetRepeatIteration(this ITest test)
        {
            if (test?.Properties != null && test.Properties.ContainsKey(RepeatIterationProperty))
            {
                var val = test.Properties.Get(RepeatIterationProperty);
                if (val is int iter)
                    return iter;
            }
            return 0;
        }

        public static int GetRetryIteration(this ITest test)
        {
            if (test?.Properties != null && test.Properties.ContainsKey(RetryIterationProperty))
            {
                var val = test.Properties.Get(RetryIterationProperty);
                if (val is int iter)
                    return iter;
            }
            return 0;
        }

        public static void ApplyPlatformToPropertyBag(this ITest test, TestPlatform testPlatform)
        {
            if (test?.Properties == null)
                return;

            test.Properties.Set(PlatformProperty, testPlatform.ToString());
        }

        private static string FindAssemblyName(ITest test)
        {
            var cur = test;
            while (cur != null)
            {
                if (cur is TestAssembly)
                    return Path.GetFileName(cur.Name ?? cur.FullName ?? string.Empty);
                cur = cur.Parent;
            }
            return null;
        }
    }
}
