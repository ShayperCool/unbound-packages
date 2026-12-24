// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Unity.Android.Logcat
{
    internal class AndroidTools
    {
        private static readonly Version kNdkLlvmThreshold = new Version(23, 1);

        private string m_NdkRootPath;
        private Version m_NdkVersion;
        private string m_Addr2LinePath;
        private string m_ReadElfPath;
        private string m_NmPath;

        internal AndroidTools()
            : this(AndroidBridge.AndroidExternalToolsSettings.ndkRootPath)
        {
        }

        internal AndroidTools(string ndkRootPath)
        {
            Initialize(ndkRootPath);
        }

        internal string NDKPath => m_NdkRootPath;
        internal Version NDKVersion => m_NdkVersion;
        internal string Addr2LinePath => m_Addr2LinePath;
        internal string ReadElfPath => m_ReadElfPath;
        internal string NMPath => m_NmPath;

        internal void Initialize(string ndkRootPath)
        {
            m_NdkRootPath = ndkRootPath ?? string.Empty;
            m_NdkVersion = ParseNdkVersion(m_NdkRootPath);

            var exeSuffix = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? ".exe" : string.Empty;
            var hostTag = ResolvePrebuiltHostTag(m_NdkRootPath);
            var binDir = string.IsNullOrEmpty(m_NdkRootPath)
                ? string.Empty
                : Paths.Combine(m_NdkRootPath, "toolchains", "llvm", "prebuilt", hostTag, "bin");

            bool useLlvmTools = m_NdkVersion >= kNdkLlvmThreshold;
            var addr2LineName = (useLlvmTools ? "llvm-addr2line" : "aarch64-linux-android-addr2line") + exeSuffix;
            var readElfName = (useLlvmTools ? "llvm-readelf" : "aarch64-linux-android-readelf") + exeSuffix;
            var nmName = "llvm-nm" + exeSuffix;

            m_Addr2LinePath = string.IsNullOrEmpty(binDir) ? string.Empty : Path.Combine(binDir, addr2LineName);
            m_ReadElfPath = string.IsNullOrEmpty(binDir) ? string.Empty : Path.Combine(binDir, readElfName);
            m_NmPath = string.IsNullOrEmpty(binDir) ? string.Empty : Path.Combine(binDir, nmName);
        }

        internal static Version ParseNdkVersion(string ndkRootPath)
        {
            if (string.IsNullOrEmpty(ndkRootPath))
                return new Version(0, 0);

            var propsFile = Path.Combine(ndkRootPath, "source.properties");
            if (!File.Exists(propsFile))
                return new Version(0, 0);

            try
            {
                var lines = File.ReadAllLines(propsFile);
                for (int i = 0; i < lines.Length; i++)
                {
                    var line = lines[i];
                    if (string.IsNullOrWhiteSpace(line))
                        continue;

                    int eq = line.IndexOf('=');
                    if (eq <= 0)
                        continue;

                    var key = line.Substring(0, eq).Trim();
                    if (!string.Equals(key, "Pkg.Revision", StringComparison.OrdinalIgnoreCase))
                        continue;

                    var val = line.Substring(eq + 1).Trim();
                    return AndroidLogcatUtilities.ParseVersion(val);
                }
            }
            catch (Exception ex)
            {
                AndroidLogcatInternalLog.Log($"Failed to read NDK source.properties from '{propsFile}': {ex.Message}");
            }

            return new Version(0, 0);
        }

        private static string ResolvePrebuiltHostTag(string ndkRootPath)
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                return "windows-x86_64";

            if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            {
                if (!string.IsNullOrEmpty(ndkRootPath))
                {
                    var linuxDir = Paths.Combine(ndkRootPath, "toolchains", "llvm", "prebuilt", "linux-x86_64");
                    if (Directory.Exists(linuxDir))
                        return "linux-x86_64";
                }
                return "linux-x86_64";
            }

            return "darwin-x86_64";
        }

        internal virtual string[] RunAddr2Line(string symbolFilePath, IReadOnlyList<string> addresses, out string error)
        {
            error = string.Empty;
            if (addresses == null || addresses.Count == 0)
                return Array.Empty<string>();

            if (string.IsNullOrEmpty(m_Addr2LinePath) || !File.Exists(m_Addr2LinePath))
            {
                error = $"Addr2Line tool not found at '{m_Addr2LinePath}'. Configure Android NDK path in External Tools.";
                return null;
            }

            var sb = new StringBuilder();
            sb.Append("-C -f -p -e \"").Append(symbolFilePath).Append('"');
            for (int i = 0; i < addresses.Count; i++)
            {
                sb.Append(' ').Append(addresses[i]);
            }

            var shellRes = Shell.RunProcess(m_Addr2LinePath, sb.ToString());
            if (!shellRes.Succeeded)
            {
                error = string.IsNullOrEmpty(shellRes.StdErr)
                    ? $"addr2line failed with exit code {shellRes.ExitCode}."
                    : shellRes.StdErr;
                return null;
            }

            var lines = shellRes.StdOut.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
            return lines;
        }

        internal virtual string RunReadElf(string symbolFilePath, out string error)
        {
            error = string.Empty;
            if (string.IsNullOrEmpty(m_ReadElfPath) || !File.Exists(m_ReadElfPath))
            {
                error = $"ReadElf tool not found at '{m_ReadElfPath}'.";
                return string.Empty;
            }

            var shellRes = Shell.RunProcess(m_ReadElfPath, $"-W -x .note.gnu.build-id \"{symbolFilePath}\"");
            if (!shellRes.Succeeded)
            {
                error = string.IsNullOrEmpty(shellRes.StdErr)
                    ? $"readelf failed with exit code {shellRes.ExitCode}."
                    : shellRes.StdErr;
                return string.Empty;
            }

            return shellRes.StdOut;
        }

        internal virtual string RunNM(string symbolFilePath, out string error)
        {
            error = string.Empty;
            if (string.IsNullOrEmpty(m_NmPath) || !File.Exists(m_NmPath))
            {
                error = $"NM tool not found at '{m_NmPath}'.";
                return string.Empty;
            }

            var shellRes = Shell.RunProcess(m_NmPath, $"\"{symbolFilePath}\"");
            if (!shellRes.Succeeded)
            {
                error = string.IsNullOrEmpty(shellRes.StdErr)
                    ? $"nm failed with exit code {shellRes.ExitCode}."
                    : shellRes.StdErr;
                return string.Empty;
            }

            return shellRes.StdOut;
        }
    }
}
