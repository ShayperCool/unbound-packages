// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;

namespace Unity.PerformanceTesting.Editor
{
    internal class PerformanceTestBuildAssemblyFilter : IFilterBuildAssemblies
    {
        private const string PerformanceTestingAssemblyName = "Unity.PerformanceTesting";

        public int callbackOrder => 0;

        public string[] OnFilterAssemblies(BuildOptions buildOptions, string[] assemblies)
        {
            if (assemblies == null || (buildOptions & BuildOptions.IncludeTestAssemblies) != 0)
                return assemblies;

            var filtered = new List<string>(assemblies.Length);
            for (int i = 0; i < assemblies.Length; i++)
            {
                string path = assemblies[i];
                string fileName = Path.GetFileNameWithoutExtension(path);
                if (!string.Equals(fileName, PerformanceTestingAssemblyName, StringComparison.OrdinalIgnoreCase))
                    filtered.Add(path);
            }

            return filtered.ToArray();
        }
    }
}
