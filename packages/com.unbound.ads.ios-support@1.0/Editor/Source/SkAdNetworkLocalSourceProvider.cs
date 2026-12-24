// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using Debug = UnityEngine.Debug;

namespace Unity.Advertisement.IosSupport.Editor
{
    internal class SkAdNetworkLocalSourceProvider
    {
        private const string BaseFileName = "SKAdNetworks";
        private const int PackageListTimeoutMs = 10000;

        private static readonly HashSet<string> s_SkippedTopLevelDirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Library",
            "Temp",
            "obj",
            "Logs",
            ".git"
        };

        public List<ISkAdNetworkSource> DiscoverSources()
        {
            var sources = new List<ISkAdNetworkSource>();
            var seenFiles = new HashSet<string>(StringComparer.Ordinal);
            var visitedDirs = new HashSet<string>(StringComparer.Ordinal);

            string projectRoot = Directory.GetCurrentDirectory();
            if (!string.IsNullOrEmpty(projectRoot) && Directory.Exists(projectRoot))
            {
                ScanDirectory(projectRoot, isProjectRoot: true, visitedDirs, seenFiles, sources);
            }

            List<string> packageRoots = GetResolvedPackageRoots();
            for (int i = 0; i < packageRoots.Count; i++)
            {
                string pkgRoot = packageRoots[i];
                if (!string.IsNullOrEmpty(pkgRoot) && Directory.Exists(pkgRoot))
                {
                    ScanDirectory(pkgRoot, isProjectRoot: false, visitedDirs, seenFiles, sources);
                }
            }

            return sources;
        }

        private static List<string> GetResolvedPackageRoots()
        {
            var roots = new List<string>();
            try
            {
                ListRequest request = Client.List(offlineMode: true, includeIndirectDependencies: true);
                if (request == null)
                {
                    return roots;
                }

                var sw = Stopwatch.StartNew();
                while (!request.IsCompleted && sw.ElapsedMilliseconds < PackageListTimeoutMs)
                {
                    Thread.Sleep(10);
                }

                if (!request.IsCompleted)
                {
                    Debug.LogWarning("[com.unbound.ads.ios-support] Timed out waiting for PackageManager.Client.List(offlineMode: true).");
                    return roots;
                }

                if (request.Status == StatusCode.Success && request.Result != null)
                {
                    foreach (PackageInfo pkg in request.Result)
                    {
                        if (pkg != null && !string.IsNullOrEmpty(pkg.resolvedPath))
                        {
                            roots.Add(pkg.resolvedPath);
                        }
                    }
                }
                else if (request.Error != null)
                {
                    Debug.LogWarning($"[com.unbound.ads.ios-support] PackageManager.Client.List failed: {request.Error.message}");
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[com.unbound.ads.ios-support] Failed to query installed packages for SKAdNetworks discovery: {ex.Message}");
            }

            return roots;
        }

        private static void ScanDirectory(
            string rootDirectory,
            bool isProjectRoot,
            HashSet<string> visitedDirs,
            HashSet<string> seenFiles,
            List<ISkAdNetworkSource> sources)
        {
            var pending = new Stack<(string Path, bool IsRoot)>();
            pending.Push((rootDirectory, isProjectRoot));

            while (pending.Count > 0)
            {
                (string currentDir, bool currentIsRoot) = pending.Pop();
                string fullDir;
                try
                {
                    fullDir = Path.GetFullPath(currentDir);
                }
                catch (Exception)
                {
                    continue;
                }

                if (!visitedDirs.Add(fullDir))
                {
                    continue;
                }

                try
                {
                    string[] files = Directory.GetFiles(fullDir);
                    for (int i = 0; i < files.Length; i++)
                    {
                        string filePath = files[i];
                        string fileName = Path.GetFileName(filePath);
                        if (!IsSkAdNetworkFileName(fileName))
                        {
                            continue;
                        }

                        string canonicalFile = Path.GetFullPath(filePath);
                        if (seenFiles.Add(canonicalFile))
                        {
                            sources.Add(new SkAdNetworkLocalSource(canonicalFile));
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[com.unbound.ads.ios-support] Unable to enumerate files in '{fullDir}': {ex.Message}");
                }

                try
                {
                    string[] subDirs = Directory.GetDirectories(fullDir);
                    for (int i = 0; i < subDirs.Length; i++)
                    {
                        string subDir = subDirs[i];
                        string dirName = Path.GetFileName(subDir);
                        if (string.IsNullOrEmpty(dirName))
                        {
                            continue;
                        }

                        if (currentIsRoot && s_SkippedTopLevelDirs.Contains(dirName))
                        {
                            continue;
                        }

                        if (dirName.Length > 0 && dirName[0] == '.')
                        {
                            continue;
                        }

                        pending.Push((subDir, false));
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[com.unbound.ads.ios-support] Unable to enumerate subdirectories in '{fullDir}': {ex.Message}");
                }
            }
        }

        internal static bool IsSkAdNetworkFileName(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
            {
                return false;
            }

            return string.Equals(fileName, BaseFileName, StringComparison.Ordinal) ||
                   string.Equals(fileName, BaseFileName + "." + SkAdNetworkFileExtension.XML, StringComparison.Ordinal) ||
                   string.Equals(fileName, BaseFileName + "." + SkAdNetworkFileExtension.JSON, StringComparison.Ordinal);
        }
    }
}
