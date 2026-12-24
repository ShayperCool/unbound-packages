// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.IO;

namespace Unity.Android.Logcat
{
    internal static class Paths
    {
        internal static string Combine(params string[] components)
        {
            if (components == null || components.Length == 0)
                return string.Empty;

            string result = string.Empty;
            for (int i = 0; i < components.Length; i++)
            {
                var part = components[i];
                if (string.IsNullOrEmpty(part))
                    continue;

                result = string.IsNullOrEmpty(result) ? part : Path.Combine(result, part);
            }

            return result;
        }

        internal static string[] Split(string path, params char[] separators)
        {
            if (string.IsNullOrEmpty(path))
                return Array.Empty<string>();

            if (separators == null || separators.Length == 0)
                separators = new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar };

            var rawParts = path.Split(separators, StringSplitOptions.RemoveEmptyEntries);
            var list = new List<string>(rawParts.Length);
            for (int i = 0; i < rawParts.Length; i++)
            {
                var trimmed = rawParts[i].Trim();
                if (trimmed.Length > 0)
                    list.Add(trimmed);
            }

            return list.ToArray();
        }

        internal static string CreateTempDirectory(string prefix = "AndroidLogcat_")
        {
            var tempRoot = Path.Combine(Path.GetFullPath("Temp"), prefix + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempRoot);
            return UnifyDirectorySeparator(tempRoot);
        }

        internal static string UnifyDirectorySeparator(string path)
        {
            if (string.IsNullOrEmpty(path))
                return string.Empty;

            return path.Replace('\\', '/');
        }
    }
}
