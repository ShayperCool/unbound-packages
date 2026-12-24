// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Unity.Android.Logcat
{
    internal class AndroidLogcatStacktraceWindow : EditorWindow
    {
        internal class ResolveResult
        {
            internal string Result = string.Empty;
            internal string ErrorsAndWarnings = string.Empty;
        }

        private struct ParsedLine
        {
            internal int LineIndex;
            internal string Abi;
            internal string Address;
            internal string Library;
            internal string BuildId;
        }

        private sealed class BatchKey : IEquatable<BatchKey>
        {
            internal readonly string Abi;
            internal readonly string Library;

            internal BatchKey(string abi, string library)
            {
                Abi = abi ?? string.Empty;
                Library = library ?? string.Empty;
            }

            public bool Equals(BatchKey other)
            {
                if (other == null)
                    return false;
                return string.Equals(Abi, other.Abi, StringComparison.Ordinal) &&
                       string.Equals(Library, other.Library, StringComparison.Ordinal);
            }

            public override bool Equals(object obj) => Equals(obj as BatchKey);

            public override int GetHashCode()
            {
                unchecked
                {
                    return ((Abi.GetHashCode()) * 397) ^ Library.GetHashCode();
                }
            }
        }

        private AndroidLogcatRuntimeBase m_Runtime;
        private string m_InputText = string.Empty;
        private string m_ResolvedText = string.Empty;
        private string m_WarningsText = string.Empty;
        private Vector2 m_InputScroll;
        private Vector2 m_OutputScroll;

        internal static void ShowWindow(AndroidLogcatRuntimeBase runtime = null, string initialStacktrace = null)
        {
            var win = GetWindow<AndroidLogcatStacktraceWindow>("Stacktrace Utility");
            win.minSize = new Vector2(540f, 380f);
            win.m_Runtime = runtime ?? AndroidLogcatManager.instance.Runtime;
            if (!string.IsNullOrEmpty(initialStacktrace))
            {
                win.m_InputText = initialStacktrace;
                win.RunResolve();
            }
            win.Show();
        }

        internal static ResolveResult ResolveAddresses(
            IReadOnlyList<string> lines,
            IReadOnlyList<ReordableListItem> regexes,
            IReadOnlyList<ReordableListItem> symbolPaths,
            IReadOnlyList<ReordableListItem> symbolExtensions,
            AndroidTools tools)
        {
            var result = new ResolveResult();
            var warnings = new StringBuilder();

            ValidateRegexes(regexes, warnings);

            if (lines == null || lines.Count == 0)
            {
                result.ErrorsAndWarnings = warnings.ToString().TrimEnd('\r', '\n');
                return result;
            }

            var enabledExtensions = ExtractEnabledExtensions(symbolExtensions);
            var joinedExtensions = string.Join("|", enabledExtensions);

            var outputLines = new string[lines.Count];
            var batches = new Dictionary<BatchKey, List<ParsedLine>>();

            for (int i = 0; i < lines.Count; i++)
            {
                var line = lines[i] ?? string.Empty;
                outputLines[i] = line;

                if (AndroidLogcatUtilities.ParseCrashLine(regexes, line, out var abi, out var address, out var libName, out var buildId))
                {
                    var key = new BatchKey(abi, libName);
                    if (!batches.TryGetValue(key, out var list))
                    {
                        list = new List<ParsedLine>();
                        batches[key] = list;
                    }

                    list.Add(new ParsedLine
                    {
                        LineIndex = i,
                        Abi = abi,
                        Address = address,
                        Library = libName,
                        BuildId = buildId
                    });
                }
            }

            foreach (var kv in batches)
            {
                var key = kv.Key;
                var items = kv.Value;

                var symbolFile = AndroidLogcatUtilities.GetSymbolFile(symbolPaths, key.Abi, key.Library, enabledExtensions);
                if (string.IsNullOrEmpty(symbolFile))
                {
                    var libBase = Path.GetFileNameWithoutExtension(key.Library);
                    var notFoundTag = $"<color=#ff0000ff>({libBase}[{joinedExtensions}] not found)</color>";
                    for (int i = 0; i < items.Count; i++)
                    {
                        var item = items[i];
                        outputLines[item.LineIndex] = InsertAnnotationAfterAddress(outputLines[item.LineIndex], item.Address, notFoundTag);
                    }
                    continue;
                }

                var addresses = new List<string>(items.Count);
                for (int i = 0; i < items.Count; i++)
                    addresses.Add(items[i].Address);

                string addrError = string.Empty;
                var resolvedSymbols = tools != null
                    ? tools.RunAddr2Line(symbolFile, addresses, out addrError)
                    : null;

                if (resolvedSymbols == null || !string.IsNullOrEmpty(addrError))
                {
                    var errText = string.IsNullOrEmpty(addrError) ? "Failed to execute addr2line." : addrError;
                    warnings.AppendLine($"<color=#ff0000ff>Error resolving '{symbolFile}': {errText}</color>");
                    var errTag = $"<color=#ff0000ff>({errText})</color>";
                    for (int i = 0; i < items.Count; i++)
                    {
                        var item = items[i];
                        outputLines[item.LineIndex] = InsertAnnotationAfterAddress(outputLines[item.LineIndex], item.Address, errTag);
                    }
                    continue;
                }

                var actualBuildId = AndroidLogcatUtilities.GetBuildId(tools, symbolFile);
                bool buildIdWarningLogged = false;

                for (int i = 0; i < items.Count; i++)
                {
                    var item = items[i];
                    var symbolText = i < resolvedSymbols.Length ? resolvedSymbols[i].Trim() : "??:0";
                    bool buildIdMismatch =
                        !string.IsNullOrEmpty(item.BuildId) &&
                        !string.IsNullOrEmpty(actualBuildId) &&
                        !string.Equals(item.BuildId, actualBuildId, StringComparison.OrdinalIgnoreCase);

                    string colorTag = buildIdMismatch ? "#ffff00ff" : "#00ff00ff";
                    var annotation = $"<color={colorTag}>({symbolText})</color>";
                    outputLines[item.LineIndex] = InsertAnnotationAfterAddress(outputLines[item.LineIndex], item.Address, annotation);

                    if (buildIdMismatch && !buildIdWarningLogged)
                    {
                        buildIdWarningLogged = true;
                        warnings.AppendLine(
                            $"<color=#ffff00ff>Warning: BuildId mismatch for '{symbolFile}'. Crash BuildId '{item.BuildId}', symbol file BuildId '{actualBuildId}'.</color>");
                    }
                }
            }

            result.Result = string.Join("\n", outputLines);
            result.ErrorsAndWarnings = warnings.ToString().TrimEnd('\r', '\n');
            return result;
        }

        private static void ValidateRegexes(IReadOnlyList<ReordableListItem> regexes, StringBuilder warnings)
        {
            int enabledCount = 0;
            bool hasAddress = false;
            bool hasLibName = false;
            bool hasBuildId = false;

            if (regexes != null)
            {
                for (int i = 0; i < regexes.Count; i++)
                {
                    var item = regexes[i];
                    if (item == null || !item.Enabled || string.IsNullOrEmpty(item.Name))
                        continue;

                    enabledCount++;
                    if (item.Name.IndexOf("<address>", StringComparison.Ordinal) >= 0)
                        hasAddress = true;
                    if (item.Name.IndexOf("<libName>", StringComparison.Ordinal) >= 0)
                        hasLibName = true;
                    if (item.Name.IndexOf("<buildId>", StringComparison.Ordinal) >= 0)
                        hasBuildId = true;
                }
            }

            if (enabledCount == 0)
            {
                warnings.AppendLine("<color=#ffff00ff>Warning: No stacktrace resolve regular expressions are enabled.</color>");
                return;
            }

            if (!hasAddress)
                warnings.AppendLine("<color=#ffff00ff>Warning: Enabled stacktrace regexes are missing the <address> capture group.</color>");
            if (!hasLibName)
                warnings.AppendLine("<color=#ffff00ff>Warning: Enabled stacktrace regexes are missing the <libName> capture group.</color>");
            if (!hasBuildId)
                warnings.AppendLine("<color=#ffff00ff>Warning: Enabled stacktrace regexes are missing the <buildId> capture group.</color>");
        }

        private static List<string> ExtractEnabledExtensions(IReadOnlyList<ReordableListItem> extensions)
        {
            var list = new List<string>();
            if (extensions != null)
            {
                for (int i = 0; i < extensions.Count; i++)
                {
                    var ext = extensions[i];
                    if (ext != null && ext.Enabled && !string.IsNullOrEmpty(ext.Name))
                        list.Add(ext.Name);
                }
            }
            return list;
        }

        private static string InsertAnnotationAfterAddress(string line, string address, string annotation)
        {
            if (string.IsNullOrEmpty(line) || string.IsNullOrEmpty(address))
                return line + " " + annotation;

            int idx = line.IndexOf(address, StringComparison.Ordinal);
            if (idx < 0)
                return line + " " + annotation;

            int insertPos = idx + address.Length;
            return line.Substring(0, insertPos) + " " + annotation + line.Substring(insertPos);
        }

        private void RunResolve()
        {
            var runtime = m_Runtime ?? AndroidLogcatManager.instance.Runtime;
            if (runtime == null || !runtime.IsInitialized)
                return;

            var inputLines = (m_InputText ?? string.Empty).Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
            var res = ResolveAddresses(
                inputLines,
                runtime.Settings.StacktraceResolveRegex,
                runtime.UserSettings.SymbolPaths,
                runtime.Settings.SymbolExtensions,
                runtime.Tools);

            m_ResolvedText = res.Result;
            m_WarningsText = res.ErrorsAndWarnings;
            Repaint();
        }

        private void OnGUI()
        {
            if (!AndroidBridge.AndroidExtensionsInstalled)
            {
                EditorGUILayout.HelpBox("Android Logcat requires Android support to be installed.", MessageType.Info);
                return;
            }

            var runtime = m_Runtime ?? AndroidLogcatManager.instance.Runtime;
            if (runtime == null || !runtime.IsInitialized)
            {
                EditorGUILayout.HelpBox("Android Logcat runtime is not initialized.", MessageType.Warning);
                return;
            }

            GUILayout.BeginHorizontal(EditorStyles.toolbar);
            if (GUILayout.Button("Resolve Stacktraces", EditorStyles.toolbarButton, GUILayout.Width(135f)))
                RunResolve();
            if (GUILayout.Button("Configure Symbol Paths...", EditorStyles.toolbarButton, GUILayout.Width(160f)))
                SettingsService.OpenProjectSettings("Project/Analysis/Android Logcat Settings");
            if (GUILayout.Button("Copy Resolved", EditorStyles.toolbarButton, GUILayout.Width(100f)))
                EditorGUIUtility.systemCopyBuffer = StripColorTags(m_ResolvedText);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            GUILayout.Label("Original Stacktrace", EditorStyles.boldLabel);
            m_InputScroll = EditorGUILayout.BeginScrollView(m_InputScroll, GUILayout.Height(Mathf.Max(100f, position.height * 0.35f)));
            m_InputText = EditorGUILayout.TextArea(m_InputText ?? string.Empty, GUILayout.ExpandHeight(true));
            EditorGUILayout.EndScrollView();

            GUILayout.Label("Resolved Stacktrace", EditorStyles.boldLabel);
            m_OutputScroll = EditorGUILayout.BeginScrollView(m_OutputScroll, GUILayout.ExpandHeight(true));
            EditorGUILayout.SelectableLabel(m_ResolvedText ?? string.Empty, AndroidLogcatStyles.RichTextAreaStyle, GUILayout.ExpandHeight(true));
            EditorGUILayout.EndScrollView();

            if (!string.IsNullOrEmpty(m_WarningsText))
            {
                GUILayout.Label("Warnings / Errors", EditorStyles.boldLabel);
                EditorGUILayout.SelectableLabel(m_WarningsText, AndroidLogcatStyles.RichTextAreaStyle, GUILayout.Height(54f));
            }
        }

        private static string StripColorTags(string text)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;

            return System.Text.RegularExpressions.Regex.Replace(text, @"</?color[^>]*>", string.Empty);
        }
    }
}
