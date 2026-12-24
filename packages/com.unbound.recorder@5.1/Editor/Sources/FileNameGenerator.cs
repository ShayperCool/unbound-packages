// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UnityEditor.Recorder
{
    public static class DefaultWildcard
    {
        public static readonly string Date = GeneratePattern("Date");
        public static readonly string Extension = GeneratePattern("Extension");
        public static readonly string Frame = GeneratePattern("Frame");
        public static readonly string Product = GeneratePattern("Product");
        public static readonly string Project = GeneratePattern("Project");
        public static readonly string Recorder = GeneratePattern("Recorder");
        public static readonly string Resolution = GeneratePattern("Resolution");
        public static readonly string Scene = GeneratePattern("Scene");
        public static readonly string Take = GeneratePattern("Take");
        public static readonly string Time = GeneratePattern("Time");

        public static string GeneratePattern(string tag)
        {
            return "<" + tag + ">";
        }
    }

    [Serializable]
    public class FileNameGenerator
    {
        private readonly struct WildcardEntry
        {
            public readonly string Pattern;
            public readonly Func<RecordingSession, string> Resolver;

            public WildcardEntry(string pattern, Func<RecordingSession, string> resolver)
            {
                Pattern = pattern;
                Resolver = resolver;
            }
        }

        private static readonly char[] s_InvalidFileNameChars = Path.GetInvalidFileNameChars();
        private static readonly StringBuilder s_SharedBuilder = new StringBuilder(256);

        [SerializeField]
        private OutputPath m_Path = new OutputPath();

        [SerializeField]
        private string m_FileName = DefaultWildcard.Recorder;

        [NonSerialized]
        private RecorderSettings m_RecorderSettings;

        [NonSerialized]
        private List<WildcardEntry> m_Wildcards;

        [NonSerialized]
        private bool m_DefaultWildcardsRegistered;

        internal FileNameGenerator()
        {
        }

        internal FileNameGenerator(RecorderSettings recorderSettings)
        {
            m_RecorderSettings = recorderSettings;
        }

        internal void AttachRecorderSettings(RecorderSettings recorderSettings)
        {
            m_RecorderSettings = recorderSettings;
        }

        public OutputPath.Root Root
        {
            get => EnsurePath().RootFolder;
            set => EnsurePath().RootFolder = value;
        }

        public string Leaf
        {
            get => EnsurePath().Leaf;
            set => EnsurePath().Leaf = value;
        }

        public bool ForceAssetsFolder
        {
            get => EnsurePath().ForceAssetsFolder;
            set => EnsurePath().ForceAssetsFolder = value;
        }

        public string FileName
        {
            get => m_FileName ?? string.Empty;
            set => m_FileName = SanitizeFileNameTemplate(value);
        }

        internal OutputPath OutputPath => EnsurePath();

        internal void SetAbsolutePath(string absolutePath)
        {
            EnsurePath().AbsolutePath = absolutePath;
        }

        public void AddWildcard(string tag, Func<RecordingSession, string> resolver)
        {
            if (string.IsNullOrEmpty(tag) || resolver == null)
                return;

            EnsureWildcardsInitialized();
            for (int i = 0; i < m_Wildcards.Count; i++)
            {
                if (string.Equals(m_Wildcards[i].Pattern, tag, StringComparison.Ordinal))
                {
                    m_Wildcards[i] = new WildcardEntry(tag, resolver);
                    return;
                }
            }
            m_Wildcards.Add(new WildcardEntry(tag, resolver));
        }

        public string BuildAbsolutePath(RecordingSession session)
        {
            string dir = BuildDirectoryPath(session);
            string expandedFile = ExpandWildcards(m_FileName ?? string.Empty, session, sanitizeSegment: true);
            string ext = m_RecorderSettings != null ? m_RecorderSettings.Extension : string.Empty;

            s_SharedBuilder.Clear();
            if (!string.IsNullOrEmpty(dir))
            {
                s_SharedBuilder.Append(dir);
                char last = dir[dir.Length - 1];
                if (last != Path.DirectorySeparatorChar && last != Path.AltDirectorySeparatorChar)
                    s_SharedBuilder.Append(Path.DirectorySeparatorChar);
            }
            s_SharedBuilder.Append(expandedFile);
            if (!string.IsNullOrEmpty(ext))
            {
                if (ext[0] != '.')
                    s_SharedBuilder.Append('.');
                s_SharedBuilder.Append(ext);
            }
            return s_SharedBuilder.ToString();
        }

        public void CreateDirectory(RecordingSession session)
        {
            string dir = BuildDirectoryPath(session);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);
        }

        public static string SanitizePath(string fullPath)
        {
            if (string.IsNullOrEmpty(fullPath))
                return string.Empty;

            s_SharedBuilder.Clear();
            bool prevSlash = false;
            for (int i = 0; i < fullPath.Length; i++)
            {
                char ch = fullPath[i];
                if (ch == '\\' || ch == '/')
                {
                    if (!prevSlash)
                    {
                        s_SharedBuilder.Append('/');
                        prevSlash = true;
                    }
                }
                else
                {
                    s_SharedBuilder.Append(ch);
                    prevSlash = false;
                }
            }
            return s_SharedBuilder.ToString();
        }

        internal string BuildDirectoryPath(RecordingSession session)
        {
            var path = EnsurePath();
            string basePath = path.GetBasePath();
            string leaf = path.Leaf;

            if (string.IsNullOrEmpty(leaf))
                return basePath.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);

            string expandedLeaf = ExpandWildcards(leaf, session, sanitizeSegment: false);
            expandedLeaf = SanitizeRelativeDirectory(expandedLeaf);

            if (path.RootFolder == OutputPath.Root.Absolute)
            {
                if (string.IsNullOrEmpty(basePath))
                    return expandedLeaf;
                return string.IsNullOrEmpty(expandedLeaf) ? basePath : Path.Combine(basePath, expandedLeaf);
            }

            return string.IsNullOrEmpty(expandedLeaf) ? basePath : Path.Combine(basePath, expandedLeaf);
        }

        internal string GetUnexpandedPathWithoutExtension()
        {
            string fullDir = EnsurePath().GetFullPath();
            string file = FileName;
            string combined = string.IsNullOrEmpty(fullDir) ? file : Path.Combine(fullDir, file);
            return SanitizePath(combined);
        }

        internal void FromPath(string fullPathWithoutExtension)
        {
            if (string.IsNullOrEmpty(fullPathWithoutExtension))
                return;

            string sanitized = SanitizePath(fullPathWithoutExtension);
            int lastSlash = sanitized.LastIndexOf('/');
            if (lastSlash >= 0)
            {
                string dir = sanitized.Substring(0, lastSlash);
                string file = sanitized.Substring(lastSlash + 1);
                var parsed = OutputPath.FromPath(dir, ForceAssetsFolder);
                m_Path = parsed;
                FileName = file;
            }
            else
            {
                FileName = sanitized;
            }
        }

        private OutputPath EnsurePath()
        {
            if (m_Path == null)
                m_Path = new OutputPath();
            return m_Path;
        }

        private void EnsureWildcardsInitialized()
        {
            if (m_Wildcards == null)
                m_Wildcards = new List<WildcardEntry>(16);

            if (m_DefaultWildcardsRegistered)
                return;

            m_DefaultWildcardsRegistered = true;
            m_Wildcards.Add(new WildcardEntry(DefaultWildcard.Date, ResolveDate));
            m_Wildcards.Add(new WildcardEntry(DefaultWildcard.Extension, ResolveExtension));
            m_Wildcards.Add(new WildcardEntry(DefaultWildcard.Frame, ResolveFrame));
            m_Wildcards.Add(new WildcardEntry(DefaultWildcard.Product, ResolveProduct));
            m_Wildcards.Add(new WildcardEntry(DefaultWildcard.Project, ResolveProject));
            m_Wildcards.Add(new WildcardEntry(DefaultWildcard.Recorder, ResolveRecorder));
            m_Wildcards.Add(new WildcardEntry(DefaultWildcard.Resolution, ResolveResolution));
            m_Wildcards.Add(new WildcardEntry(DefaultWildcard.Scene, ResolveScene));
            m_Wildcards.Add(new WildcardEntry(DefaultWildcard.Take, ResolveTake));
            m_Wildcards.Add(new WildcardEntry(DefaultWildcard.Time, ResolveTime));
        }

        private string ExpandWildcards(string template, RecordingSession session, bool sanitizeSegment)
        {
            if (string.IsNullOrEmpty(template))
                return string.Empty;

            if (template.IndexOf('<') < 0)
                return sanitizeSegment ? SanitizeFileNameSegment(template) : template;

            EnsureWildcardsInitialized();
            var sb = new StringBuilder(template.Length + 32);
            int i = 0;
            int len = template.Length;
            while (i < len)
            {
                if (template[i] == '<')
                {
                    int close = template.IndexOf('>', i + 1);
                    if (close > i + 1)
                    {
                        int tokenLen = close - i + 1;
                        bool matched = false;
                        for (int w = 0; w < m_Wildcards.Count; w++)
                        {
                            string pat = m_Wildcards[w].Pattern;
                            if (pat.Length == tokenLen && string.CompareOrdinal(template, i, pat, 0, tokenLen) == 0)
                            {
                                string resolved = m_Wildcards[w].Resolver(session) ?? string.Empty;
                                sb.Append(sanitizeSegment ? SanitizeFileNameSegment(resolved) : SanitizeWildcardPathValue(resolved));
                                matched = true;
                                break;
                            }
                        }
                        if (matched)
                        {
                            i = close + 1;
                            continue;
                        }
                    }
                }
                char c = template[i++];
                if (sanitizeSegment && IsInvalidFileNameChar(c))
                    sb.Append('_');
                else
                    sb.Append(c);
            }
            return sb.ToString();
        }

        private string ResolveDate(RecordingSession session)
        {
            DateTime dt = session != null ? session.SessionStartDate : DateTime.Now;
            return dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        private string ResolveTime(RecordingSession session)
        {
            DateTime dt = session != null ? session.SessionStartDate : DateTime.Now;
            return dt.ToString("HH'h'mm'm'", CultureInfo.InvariantCulture);
        }

        private string ResolveExtension(RecordingSession session)
        {
            return m_RecorderSettings != null ? (m_RecorderSettings.Extension ?? string.Empty) : string.Empty;
        }

        private string ResolveFrame(RecordingSession session)
        {
            int idx = session != null ? session.frameIndex : 0;
            return idx.ToString("D4", CultureInfo.InvariantCulture);
        }

        private string ResolveTake(RecordingSession session)
        {
            int take = m_RecorderSettings != null ? m_RecorderSettings.Take : 1;
            return take.ToString("D3", CultureInfo.InvariantCulture);
        }

        private string ResolveProduct(RecordingSession session)
        {
            string name = PlayerSettings.productName;
            return string.IsNullOrEmpty(name) ? "Product" : SanitizeFileNameSegment(name);
        }

        private string ResolveProject(RecordingSession session)
        {
            string root = Path.GetDirectoryName(Application.dataPath);
            string name = !string.IsNullOrEmpty(root) ? Path.GetFileName(root) : "Project";
            return string.IsNullOrEmpty(name) ? "Project" : SanitizeFileNameSegment(name);
        }

        private string ResolveRecorder(RecordingSession session)
        {
            string name = m_RecorderSettings != null ? m_RecorderSettings.name : string.Empty;
            return string.IsNullOrEmpty(name) ? "Recorder" : SanitizeFileNameSegment(name);
        }

        private string ResolveScene(RecordingSession session)
        {
            string name = SceneManager.GetActiveScene().name;
            return string.IsNullOrEmpty(name) ? "Untitled" : SanitizeFileNameSegment(name);
        }

        private string ResolveResolution(RecordingSession session)
        {
            if (m_RecorderSettings != null)
            {
                foreach (var input in m_RecorderSettings.InputsSettings)
                {
                    if (input is Input.ImageInputSettings imgInput)
                        return string.Format(CultureInfo.InvariantCulture, "{0}x{1}", imgInput.OutputWidth, imgInput.OutputHeight);
                }
            }
            return "NA";
        }

        private static string SanitizeFileNameTemplate(string value)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;
            return value.Replace('/', '_').Replace('\\', '_');
        }

        private static string SanitizeFileNameSegment(string segment)
        {
            if (string.IsNullOrEmpty(segment))
                return string.Empty;

            bool needsClean = false;
            for (int i = 0; i < segment.Length; i++)
            {
                if (IsInvalidFileNameChar(segment[i]))
                {
                    needsClean = true;
                    break;
                }
            }
            if (!needsClean)
                return segment;

            var chars = segment.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
            {
                if (IsInvalidFileNameChar(chars[i]))
                    chars[i] = '_';
            }
            return new string(chars);
        }

        private static string SanitizeWildcardPathValue(string val)
        {
            if (string.IsNullOrEmpty(val))
                return string.Empty;
            return SanitizeFileNameSegment(val);
        }

        private static string SanitizeRelativeDirectory(string dir)
        {
            if (string.IsNullOrEmpty(dir))
                return string.Empty;

            string normalized = dir.Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar);
            int start = 0;
            while (start < normalized.Length && normalized[start] == Path.DirectorySeparatorChar)
                start++;
            return start > 0 ? normalized.Substring(start) : normalized;
        }

        private static bool IsInvalidFileNameChar(char c)
        {
            if (c == '/' || c == '\\')
                return true;
            for (int i = 0; i < s_InvalidFileNameChars.Length; i++)
            {
                if (s_InvalidFileNameChars[i] == c)
                    return true;
            }
            return false;
        }
    }
}
