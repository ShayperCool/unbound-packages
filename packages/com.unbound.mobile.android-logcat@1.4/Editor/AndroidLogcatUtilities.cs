// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Unity.Android.Logcat
{
    internal static class AndroidLogcatUtilities
    {
        private const string kUnboundPackagePrefix = "Packages/com.unbound.mobile.android-logcat/";
        private const string kLegacyPackagePrefix = "Packages/com.unity.mobile.android-logcat/";

        private static readonly Regex kPidTokenRegex = new Regex(@"\b\d+", RegexOptions.Compiled);
        private static readonly Regex kTopActivityRegex = new Regex(@"(?<pid>\d+):(?<package>\S+)/\S+\s+\(top-\S+\)", RegexOptions.Compiled);
        private static readonly Regex kBuildInfoRegex = new Regex(
            @"Build type '(?<buildType>[^']*)',\s*Scripting Backend '(?<backend>[^']*)',\s*CPU '(?<cpu>[^']*)'",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Dictionary<string, Regex> s_CrashRegexCache =
            new Dictionary<string, Regex>(StringComparer.Ordinal);
        private static readonly object s_RegexCacheLock = new object();

        internal static T LoadPackageAsset<T>(string relativePath, string assetGuid) where T : UnityEngine.Object
        {
            if (!string.IsNullOrEmpty(relativePath))
            {
                var asset = AssetDatabase.LoadAssetAtPath<T>(kUnboundPackagePrefix + relativePath);
                if (asset != null)
                    return asset;

                asset = AssetDatabase.LoadAssetAtPath<T>(kLegacyPackagePrefix + relativePath);
                if (asset != null)
                    return asset;
            }

            if (!string.IsNullOrEmpty(assetGuid))
            {
                var guidPath = AssetDatabase.GUIDToAssetPath(assetGuid);
                if (!string.IsNullOrEmpty(guidPath))
                {
                    var asset = AssetDatabase.LoadAssetAtPath<T>(guidPath);
                    if (asset != null)
                        return asset;
                }
            }

            return null;
        }

        internal static Version ParseVersion(string versionString)
        {
            if (string.IsNullOrWhiteSpace(versionString))
                return new Version(0, 0);

            var trimmed = versionString.Trim();
            if (int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out int majorOnly) && majorOnly >= 0)
                return new Version(majorOnly, 0);

            if (Version.TryParse(trimmed, out var parsed))
                return parsed;

            // Attempt to extract leading numeric dot-separated segments (e.g. "25.2.9519653-beta").
            int end = 0;
            while (end < trimmed.Length && (char.IsDigit(trimmed[end]) || trimmed[end] == '.'))
                end++;

            if (end > 0)
            {
                var numericPrefix = trimmed.Substring(0, end).TrimEnd('.');
                if (int.TryParse(numericPrefix, NumberStyles.Integer, CultureInfo.InvariantCulture, out int m) && m >= 0)
                    return new Version(m, 0);
                if (Version.TryParse(numericPrefix, out var prefixParsed))
                    return prefixParsed;
            }

            AndroidLogcatInternalLog.Log($"Failed to parse version string '{versionString}'.");
            return new Version(0, 0);
        }

        internal static Version ParseVersionLegacy(string versionString)
        {
            if (string.IsNullOrWhiteSpace(versionString))
                return new Version(0, 0);

            var parts = versionString.Trim().Split('.');
            var nums = new int[4];
            int count = 0;
            for (int i = 0; i < parts.Length && count < 4; i++)
            {
                if (int.TryParse(parts[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out int val) && val >= 0)
                    nums[count++] = val;
                else
                    break;
            }

            switch (count)
            {
                case 0: return new Version(0, 0);
                case 1: return new Version(nums[0], 0);
                case 2: return new Version(nums[0], nums[1]);
                case 3: return new Version(nums[0], nums[1], nums[2]);
                default: return new Version(nums[0], nums[1], nums[2], nums[3]);
            }
        }

        internal static int ParsePidInfo(string packageName, string psOutput)
        {
            if (string.IsNullOrEmpty(packageName) || string.IsNullOrEmpty(psOutput))
                return -1;

            var lines = psOutput.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                var trimmed = lines[i].Trim();
                if (!trimmed.EndsWith(packageName, StringComparison.Ordinal))
                    continue;

                // Ensure boundary before packageName (start of line or whitespace).
                int pkgStart = trimmed.Length - packageName.Length;
                if (pkgStart > 0 && !char.IsWhiteSpace(trimmed[pkgStart - 1]))
                    continue;

                var match = kPidTokenRegex.Match(trimmed);
                if (match.Success && int.TryParse(match.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int pid))
                    return pid;
            }

            return -1;
        }

        internal static string ProcessOutputFromPS(string psOutput)
        {
            if (string.IsNullOrEmpty(psOutput))
                return string.Empty;

            var lines = psOutput.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                var line = lines[i].Trim();
                if (string.IsNullOrEmpty(line) || line.IndexOf("NAME", StringComparison.Ordinal) >= 0)
                    continue;

                var tokens = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                if (tokens.Length > 0)
                    return tokens[tokens.Length - 1];
            }

            return string.Empty;
        }

        internal static int ParseTopActivityPackageInfo(string dumpsysOutput, out string packageName)
        {
            packageName = string.Empty;
            if (string.IsNullOrEmpty(dumpsysOutput))
                return -1;

            var lines = dumpsysOutput.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                if (line.IndexOf("top-activity", StringComparison.Ordinal) < 0 &&
                    line.IndexOf("top-sleeping", StringComparison.Ordinal) < 0)
                {
                    continue;
                }

                var match = kTopActivityRegex.Match(line);
                if (!match.Success)
                    continue;

                if (!int.TryParse(match.Groups["pid"].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int pid) || pid <= 0)
                    continue;

                packageName = match.Groups["package"].Value;
                return pid;
            }

            return -1;
        }

        internal static BuildInfo ParseBuildInfo(string message)
        {
            var info = new BuildInfo
            {
                buildType = string.Empty,
                scriptingImplementation = string.Empty,
                cpu = string.Empty
            };

            if (string.IsNullOrEmpty(message))
                return info;

            var match = kBuildInfoRegex.Match(message);
            if (!match.Success)
                return info;

            info.buildType = match.Groups["buildType"].Value.ToLowerInvariant();
            info.scriptingImplementation = match.Groups["backend"].Value.ToLowerInvariant();
            info.cpu = match.Groups["cpu"].Value.ToLowerInvariant();
            return info;
        }

        internal static string GetTemporaryPath(IAndroidLogcatDevice device, string name, string extension)
        {
            var rawId = (device != null && !string.IsNullOrEmpty(device.Id)) ? device.Id : "NoDevice";
            var sanitized = SanitizeFileNameComponent(rawId);
            var fileName = $"{name}_{sanitized}{extension}";
            var fullPath = Path.Combine(Path.GetFullPath("Temp"), fileName);
            return Paths.UnifyDirectorySeparator(fullPath);
        }

        private static string SanitizeFileNameComponent(string input)
        {
            var invalid = Path.GetInvalidFileNameChars();
            var sb = new StringBuilder(input.Length);
            for (int i = 0; i < input.Length; i++)
            {
                char c = input[i];
                bool isBad = c == ':' || c == '/' || c == '\\' || Array.IndexOf(invalid, c) >= 0;
                sb.Append(isBad ? '_' : c);
            }

            return sb.ToString();
        }

        internal static string FixSlashesForIMGUI(string text)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;

            return text.Replace("/", " \u2215");
        }

        internal static bool ParseCrashLine(
            IReadOnlyList<ReordableListItem> regexes,
            string msg,
            out string abi,
            out string address,
            out string libName,
            out string buildId)
        {
            abi = string.Empty;
            address = null;
            libName = null;
            buildId = null;

            if (regexes == null || string.IsNullOrEmpty(msg))
                return false;

            for (int i = 0; i < regexes.Count; i++)
            {
                var item = regexes[i];
                if (item == null || !item.Enabled || string.IsNullOrEmpty(item.Name))
                    continue;

                var regex = GetOrCompileCrashRegex(item.Name);
                if (regex == null)
                    continue;

                var match = regex.Match(msg);
                if (!match.Success)
                    continue;

                var rawAbi = match.Groups["abi"].Success ? match.Groups["abi"].Value : string.Empty;
                abi = NormalizeAbi(rawAbi);
                address = match.Groups["address"].Success ? match.Groups["address"].Value : string.Empty;

                var rawLib = match.Groups["libName"].Success ? match.Groups["libName"].Value : string.Empty;
                libName = rawLib.EndsWith(".so", StringComparison.OrdinalIgnoreCase) ? rawLib : rawLib + ".so";
                buildId = match.Groups["buildId"].Success ? match.Groups["buildId"].Value : string.Empty;
                return true;
            }

            return false;
        }

        private static Regex GetOrCompileCrashRegex(string pattern)
        {
            lock (s_RegexCacheLock)
            {
                if (s_CrashRegexCache.TryGetValue(pattern, out var cached))
                    return cached;

                try
                {
                    var compiled = new Regex(pattern, RegexOptions.Compiled);
                    if (s_CrashRegexCache.Count > 64)
                        s_CrashRegexCache.Clear();
                    s_CrashRegexCache[pattern] = compiled;
                    return compiled;
                }
                catch (Exception ex)
                {
                    AndroidLogcatInternalLog.Log($"Invalid crash-line regex '{pattern}': {ex.Message}");
                    return null;
                }
            }
        }

        internal static string NormalizeAbi(string rawAbi)
        {
            if (string.IsNullOrEmpty(rawAbi))
                return string.Empty;

            switch (rawAbi.ToLowerInvariant())
            {
                case "arm":
                case "armeabi-v7a":
                    return "armeabi-v7a";
                case "arm64":
                case "arm64-v8a":
                    return "arm64-v8a";
                case "x86":
                    return "x86";
                case "x86_64":
                case "x86-64":
                    return "x86-64";
                default:
                    return string.Empty;
            }
        }

        internal static string GetSymbolFile(
            IReadOnlyList<ReordableListItem> symbolPaths,
            string abi,
            string libraryFile,
            IReadOnlyList<string> extensionsToTry)
        {
            if (symbolPaths == null || string.IsNullOrEmpty(libraryFile))
                return string.Empty;

            var baseName = Path.GetFileNameWithoutExtension(libraryFile);

            for (int i = 0; i < symbolPaths.Count; i++)
            {
                var item = symbolPaths[i];
                if (item == null || !item.Enabled || string.IsNullOrEmpty(item.Name))
                    continue;

                var rootDir = item.Name;
                if (!string.IsNullOrEmpty(abi))
                {
                    var abiDir = Path.Combine(rootDir, abi);
                    var foundInAbi = FindSymbolInDirectory(abiDir, libraryFile, baseName, extensionsToTry);
                    if (!string.IsNullOrEmpty(foundInAbi))
                        return foundInAbi;
                }

                var foundInRoot = FindSymbolInDirectory(rootDir, libraryFile, baseName, extensionsToTry);
                if (!string.IsNullOrEmpty(foundInRoot))
                    return foundInRoot;
            }

            return string.Empty;
        }

        private static string FindSymbolInDirectory(
            string directory,
            string libraryFile,
            string baseName,
            IReadOnlyList<string> extensionsToTry)
        {
            if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory))
                return string.Empty;

            var exact = Path.Combine(directory, libraryFile);
            if (File.Exists(exact))
                return Path.GetFullPath(exact);

            if (extensionsToTry != null)
            {
                for (int i = 0; i < extensionsToTry.Count; i++)
                {
                    var ext = extensionsToTry[i];
                    if (string.IsNullOrEmpty(ext))
                        continue;

                    var candidate = Path.Combine(directory, baseName + ext);
                    if (File.Exists(candidate))
                        return Path.GetFullPath(candidate);
                }
            }

            return string.Empty;
        }

        internal static string GetBuildId(AndroidTools tools, string symbolFilePath)
        {
            if (tools == null || string.IsNullOrEmpty(symbolFilePath) || !File.Exists(symbolFilePath))
                return string.Empty;

            var output = tools.RunReadElf(symbolFilePath, out var error);
            if (!string.IsNullOrEmpty(error) || string.IsNullOrEmpty(output))
                return string.Empty;

            return ParseBuildIdFromReadElfOutput(output);
        }

        internal static string ParseBuildIdFromReadElfOutput(string readElfOutput)
        {
            if (string.IsNullOrEmpty(readElfOutput))
                return string.Empty;

            var lines = readElfOutput.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            if (lines.Length < 4)
                return string.Empty;

            var line2Parts = lines[2].Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            var line3Parts = lines[3].Split((char[])null, StringSplitOptions.RemoveEmptyEntries);

            if (line2Parts.Length < 5 || line3Parts.Length < 2)
                return string.Empty;

            var sb = new StringBuilder(40);
            for (int i = 1; i <= 4; i++)
                sb.Append(line2Parts[i]);
            sb.Append(line3Parts[1]);
            return sb.ToString().ToLowerInvariant();
        }
    }
}
