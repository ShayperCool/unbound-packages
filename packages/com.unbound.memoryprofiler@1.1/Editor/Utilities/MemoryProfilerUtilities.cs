// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Unity.MemoryProfiler.Editor
{
    internal static class PathHelpers
    {
        public static bool IsValidRelativeStoragePath(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
                return false;

            string trimmed = relativePath.Trim();
            if (!(trimmed.StartsWith("./", StringComparison.Ordinal)
                  || trimmed.StartsWith("../", StringComparison.Ordinal)
                  || trimmed.StartsWith(".\\", StringComparison.Ordinal)
                  || trimmed.StartsWith("..\\", StringComparison.Ordinal)
                  || string.Equals(trimmed, ".", StringComparison.Ordinal)))
            {
                return false;
            }

            if (Path.IsPathRooted(trimmed))
                return false;

            return TryResolveRelativeStoragePath(trimmed, out _);
        }

        public static bool TryResolveRelativeStoragePath(string relativePath, out string resolvedFullPath)
        {
            resolvedFullPath = null;
            if (string.IsNullOrWhiteSpace(relativePath))
                return false;

            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string normalized = relativePath.Trim().Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar);

            // Detect upward traversal beyond filesystem root before Path.GetFullPath silently clamps it.
            string pathRoot = Path.GetPathRoot(projectRoot) ?? string.Empty;
            string rootRemainder = projectRoot.Length > pathRoot.Length
                ? projectRoot.Substring(pathRoot.Length)
                : string.Empty;
            string[] rootParts = rootRemainder.TrimEnd(Path.DirectorySeparatorChar).Split(Path.DirectorySeparatorChar);
            int depth = 0;
            for (int i = 0; i < rootParts.Length; i++)
            {
                if (!string.IsNullOrEmpty(rootParts[i]))
                    depth++;
            }

            string[] relParts = normalized.Split(Path.DirectorySeparatorChar);
            for (int i = 0; i < relParts.Length; i++)
            {
                string part = relParts[i];
                if (string.IsNullOrEmpty(part) || part == ".")
                    continue;
                if (part == "..")
                {
                    depth--;
                    if (depth < 0)
                    {
                        Debug.LogError($"Memory Profiler snapshot storage path '{relativePath}' traverses past the filesystem root.");
                        return false;
                    }
                }
                else
                {
                    depth++;
                }
            }

            try
            {
                resolvedFullPath = Path.GetFullPath(Path.Combine(projectRoot, normalized));
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Invalid Memory Profiler snapshot storage path '{relativePath}': {ex.Message}");
                return false;
            }
        }

        public static string GetResolvedSnapshotStorageDirectory()
        {
            string configured = MemoryProfilerSettings.MemorySnapshotStoragePath;
            if (TryResolveRelativeStoragePath(configured, out string full))
                return full;
            if (TryResolveRelativeStoragePath(MemoryProfilerSettings.DefaultMemorySnapshotStoragePath, out string fallback))
                return fallback;
            return null;
        }
    }

    internal static class StringTools
    {
        public static string TruncateTypeName(string fullTypeName, bool truncateNamespaces)
        {
            if (!truncateNamespaces || string.IsNullOrEmpty(fullTypeName))
                return fullTypeName ?? string.Empty;

            int genericIdx = fullTypeName.IndexOf('<');
            int searchEnd = genericIdx >= 0 ? genericIdx : fullTypeName.Length;
            int lastDot = fullTypeName.LastIndexOf('.', searchEnd - 1);
            if (lastDot < 0)
                return fullTypeName;

            return fullTypeName.Substring(lastDot + 1);
        }

        public static bool ContainsIgnoreCase(string source, string query)
        {
            if (string.IsNullOrEmpty(query))
                return true;
            if (string.IsNullOrEmpty(source))
                return false;
            return source.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static string FormatHexAddress(ulong address)
        {
            return "0x" + address.ToString("X16", CultureInfo.InvariantCulture);
        }
    }

    internal static class CallstacksUtility
    {
        public static string FormatCallstackFrame(string symbol, ulong address, bool includeAddress)
        {
            string cleanSymbol = string.IsNullOrEmpty(symbol) ? "<unknown symbol>" : symbol;
            if (!includeAddress || address == 0UL)
                return cleanSymbol;
            return $"[0x{address:X16}] {cleanSymbol}";
        }

        public static bool TryExtractSourceLocation(string frameText, out string filePath, out int lineNumber)
        {
            filePath = null;
            lineNumber = 0;
            if (string.IsNullOrEmpty(frameText))
                return false;

            int atIdx = frameText.LastIndexOf("(at ", StringComparison.Ordinal);
            string segment = atIdx >= 0 ? frameText.Substring(atIdx + 4) : frameText;
            int closeParen = segment.IndexOf(')');
            if (closeParen >= 0)
                segment = segment.Substring(0, closeParen);
            segment = segment.Trim();

            int colon = segment.LastIndexOf(':');
            if (colon <= 0 || colon >= segment.Length - 1)
                return false;

            if (!int.TryParse(segment.Substring(colon + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int line))
                return false;

            string candidatePath = segment.Substring(0, colon).Trim();
            if (string.IsNullOrEmpty(candidatePath))
                return false;

            filePath = candidatePath;
            lineNumber = line;
            return true;
        }

        public static bool TryOpenSourceLocation(string frameText)
        {
            if (!MemoryProfilerSettings.MemoryProfilerClickableCallStacks)
                return false;
            if (!TryExtractSourceLocation(frameText, out string path, out int line))
                return false;

            var asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path);
            if (asset != null)
                return AssetDatabase.OpenAsset(asset, line);

            if (File.Exists(path))
                return UnityEditorInternal.InternalEditorUtility.OpenFileAtLineExternal(path, line);

            return false;
        }
    }

    internal static class EditorAssetFinderUtility
    {
        public static UnityEngine.Object FindUnityObject(int instanceId, string objectName, string typeName)
        {
            if (instanceId != 0)
            {
                var obj = EditorUtility.InstanceIDToObject(instanceId);
                if (obj != null)
                    return obj;
            }

            if (!string.IsNullOrEmpty(objectName))
            {
                string filter = string.IsNullOrEmpty(typeName) ? objectName : $"{objectName} t:{typeName}";
                string[] guids = AssetDatabase.FindAssets(filter);
                for (int i = 0; i < guids.Length; i++)
                {
                    string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
                    var loaded = AssetDatabase.LoadMainAssetAtPath(assetPath);
                    if (loaded != null && string.Equals(loaded.name, objectName, StringComparison.Ordinal))
                        return loaded;
                }
            }

            return null;
        }

        public static bool SelectInEditor(int instanceId, string objectName, string typeName)
        {
            var found = FindUnityObject(instanceId, objectName, typeName);
            if (found == null)
                return false;
            Selection.activeObject = found;
            EditorGUIUtility.PingObject(found);
            return true;
        }
    }

    internal static class ExportUtility
    {
        static readonly char[] k_CsvSpecialChars = { ',', '"', '\n', '\r' };

        public static void ExportAnalysisRowsToCsv(string filePath, IReadOnlyList<AnalysisTableRow> rows)
        {
            if (string.IsNullOrEmpty(filePath) || rows == null)
                return;

            var sb = new StringBuilder(Math.Max(256, rows.Count * 64));
            sb.AppendLine("Category,Name,Type,Count,CommittedBytes,ResidentBytes,Address,InstanceId,Notes");
            for (int i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                AppendCsvCell(sb, r.Category); sb.Append(',');
                AppendCsvCell(sb, r.Name); sb.Append(',');
                AppendCsvCell(sb, r.TypeName); sb.Append(',');
                sb.Append(r.ItemCount).Append(',');
                sb.Append(r.Size.Committed).Append(',');
                sb.Append(r.Size.Resident).Append(',');
                AppendCsvCell(sb, r.Address != 0UL ? StringTools.FormatHexAddress(r.Address) : string.Empty); sb.Append(',');
                sb.Append(r.InstanceId).Append(',');
                AppendCsvCell(sb, r.Notes);
                sb.AppendLine();
            }

            File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
        }

        static void AppendCsvCell(StringBuilder sb, string value)
        {
            if (string.IsNullOrEmpty(value))
                return;
            bool needsQuotes = value.IndexOfAny(k_CsvSpecialChars) >= 0;
            if (!needsQuotes)
            {
                sb.Append(value);
                return;
            }
            sb.Append('"');
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (c == '"')
                    sb.Append("\"\"");
                else
                    sb.Append(c);
            }
            sb.Append('"');
        }
    }
}
