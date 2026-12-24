// MIT License - Copyright (c) 2026 Unbound Contributors

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework.Interfaces;
using UnityEngine.TestRunner.NUnitExtensions;

namespace UnityEngine.TestTools.TestRunner.GUI
{
    [Serializable]
    internal class RuntimeTestRunnerFilter
    {
        public TestPlatform testMode;
        public string[] assemblyNames;
        public string[] groupNames;
        public string[] categoryNames;
        public string[] testNames;
        public bool synchronousOnly;

        internal CompiledFilter Compile()
        {
            return new CompiledFilter(this);
        }

        internal sealed class CompiledFilter
        {
            private readonly TestPlatform m_TestMode;
            private readonly HashSet<string> m_AssemblyNames;
            private readonly HashSet<string> m_TestNames;
            private readonly List<Regex> m_IncludeGroups;
            private readonly List<Regex> m_ExcludeGroups;
            private readonly HashSet<string> m_IncludeCategories;
            private readonly HashSet<string> m_ExcludeCategories;
            private readonly bool m_SynchronousOnly;
            private readonly bool m_HasAnyConstraint;

            public CompiledFilter(RuntimeTestRunnerFilter filter)
            {
                if (filter == null)
                    return;

                m_TestMode = filter.testMode;
                if (m_TestMode != 0)
                    m_HasAnyConstraint = true;

                m_SynchronousOnly = filter.synchronousOnly;
                if (m_SynchronousOnly)
                    m_HasAnyConstraint = true;

                if (filter.assemblyNames != null && filter.assemblyNames.Length > 0)
                {
                    m_AssemblyNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    for (int i = 0; i < filter.assemblyNames.Length; i++)
                    {
                        var a = filter.assemblyNames[i]?.Trim();
                        if (!string.IsNullOrEmpty(a))
                        {
                            if (a.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                                a = a.Substring(0, a.Length - 4);
                            m_AssemblyNames.Add(a);
                        }
                    }
                    if (m_AssemblyNames.Count > 0)
                        m_HasAnyConstraint = true;
                }

                if (filter.testNames != null && filter.testNames.Length > 0)
                {
                    m_TestNames = new HashSet<string>(StringComparer.Ordinal);
                    for (int i = 0; i < filter.testNames.Length; i++)
                    {
                        var t = filter.testNames[i]?.Trim();
                        if (!string.IsNullOrEmpty(t))
                            m_TestNames.Add(t);
                    }
                    if (m_TestNames.Count > 0)
                        m_HasAnyConstraint = true;
                }

                if (filter.groupNames != null && filter.groupNames.Length > 0)
                {
                    for (int i = 0; i < filter.groupNames.Length; i++)
                    {
                        var raw = filter.groupNames[i];
                        if (string.IsNullOrEmpty(raw))
                            continue;

                        var parts = raw.Split(';');
                        for (int j = 0; j < parts.Length; j++)
                        {
                            var part = parts[j].Trim();
                            if (string.IsNullOrEmpty(part))
                                continue;

                            bool negated = part.StartsWith("!", StringComparison.Ordinal);
                            string pattern = negated ? part.Substring(1) : part;
                            if (string.IsNullOrEmpty(pattern))
                                continue;

                            Regex rx;
                            try
                            {
                                rx = new Regex(pattern, RegexOptions.Compiled);
                            }
                            catch (ArgumentException)
                            {
                                rx = new Regex(Regex.Escape(pattern), RegexOptions.Compiled);
                            }

                            if (negated)
                            {
                                (m_ExcludeGroups ??= new List<Regex>()).Add(rx);
                            }
                            else
                            {
                                (m_IncludeGroups ??= new List<Regex>()).Add(rx);
                            }
                            m_HasAnyConstraint = true;
                        }
                    }
                }

                if (filter.categoryNames != null && filter.categoryNames.Length > 0)
                {
                    for (int i = 0; i < filter.categoryNames.Length; i++)
                    {
                        var raw = filter.categoryNames[i];
                        if (string.IsNullOrEmpty(raw))
                            continue;

                        var parts = raw.Split(';');
                        for (int j = 0; j < parts.Length; j++)
                        {
                            var part = parts[j].Trim();
                            if (string.IsNullOrEmpty(part))
                                continue;

                            if (part.StartsWith("!", StringComparison.Ordinal))
                            {
                                var cat = part.Substring(1).Trim();
                                if (!string.IsNullOrEmpty(cat))
                                {
                                    (m_ExcludeCategories ??= new HashSet<string>(StringComparer.OrdinalIgnoreCase)).Add(cat);
                                    m_HasAnyConstraint = true;
                                }
                            }
                            else
                            {
                                (m_IncludeCategories ??= new HashSet<string>(StringComparer.OrdinalIgnoreCase)).Add(part);
                                m_HasAnyConstraint = true;
                            }
                        }
                    }
                }
            }

            public bool MatchesLeaf(ITest test, string assemblyNameNoExt, TestPlatform treePlatform = 0)
            {
                if (!m_HasAnyConstraint)
                    return true;

                if (m_TestMode != 0 && treePlatform != 0 && (m_TestMode & treePlatform) == 0)
                    return false;

                if (m_SynchronousOnly && test.Method != null && test.Method.ReturnType.Type == typeof(System.Collections.IEnumerator))
                    return false;

                if (m_AssemblyNames != null && m_AssemblyNames.Count > 0)
                {
                    if (string.IsNullOrEmpty(assemblyNameNoExt) || !m_AssemblyNames.Contains(assemblyNameNoExt))
                        return false;
                }

                if (m_TestNames != null && m_TestNames.Count > 0)
                {
                    string full = test.FullName ?? string.Empty;
                    string unique = test.GetUniqueName();
                    if (!m_TestNames.Contains(full) && !m_TestNames.Contains(unique))
                        return false;
                }

                if (m_IncludeGroups != null || m_ExcludeGroups != null)
                {
                    string full = test.FullName ?? string.Empty;
                    if (m_ExcludeGroups != null)
                    {
                        for (int i = 0; i < m_ExcludeGroups.Count; i++)
                        {
                            if (m_ExcludeGroups[i].IsMatch(full))
                                return false;
                        }
                    }

                    if (m_IncludeGroups != null && m_IncludeGroups.Count > 0)
                    {
                        bool anyMatch = false;
                        for (int i = 0; i < m_IncludeGroups.Count; i++)
                        {
                            if (m_IncludeGroups[i].IsMatch(full))
                            {
                                anyMatch = true;
                                break;
                            }
                        }
                        if (!anyMatch)
                            return false;
                    }
                }

                if (m_IncludeCategories != null || m_ExcludeCategories != null)
                {
                    var cats = test.GetAllCategoriesFromTest();
                    if (m_ExcludeCategories != null)
                    {
                        for (int i = 0; i < cats.Count; i++)
                        {
                            if (m_ExcludeCategories.Contains(cats[i]))
                                return false;
                        }
                    }

                    if (m_IncludeCategories != null && m_IncludeCategories.Count > 0)
                    {
                        bool anyCat = false;
                        for (int i = 0; i < cats.Count; i++)
                        {
                            if (m_IncludeCategories.Contains(cats[i]))
                            {
                                anyCat = true;
                                break;
                            }
                        }
                        if (!anyCat)
                            return false;
                    }
                }

                return true;
            }
        }
    }
}
