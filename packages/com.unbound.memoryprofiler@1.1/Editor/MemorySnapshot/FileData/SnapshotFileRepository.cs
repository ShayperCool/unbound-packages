// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using System.Collections.Generic;
using System.IO;
using Unity.Profiling.Memory;
using UnityEditor;
using UnityEditor.Networking.PlayerConnection;
using UnityEngine;
using CoreMemoryProfiler = Unity.Profiling.Memory.MemoryProfiler;

namespace Unity.MemoryProfiler.Editor
{
    internal sealed class SnapshotFileModel
    {
        public string FullPath;
        public string FileName;
        public string DisplayName;
        public long SizeBytes;
        public DateTime LastWriteUtc;
        public string ScreenshotPath;
    }

    /// <summary>
    /// Manages snapshot files on disk (scan, watch, import, rename, delete) and orchestrates
    /// Editor and connected Player captures via Unity.Profiling.Memory.MemoryProfiler.
    /// </summary>
    internal sealed class SnapshotFileRepository : IDisposable
    {
        static readonly string[] k_SupportedExtensions = { ".snap", ".memsnap", ".memsnap2", ".memsnap3" };

        readonly List<SnapshotFileModel> m_Files = new List<SnapshotFileModel>();
        FileSystemWatcher m_Watcher;
        bool m_Dirty;
        bool m_Disposed;

        public event Action FilesChanged;
        public IReadOnlyList<SnapshotFileModel> Files => m_Files;
        public bool IsCapturing { get; private set; }

        public SnapshotFileRepository()
        {
            Refresh();
            TryStartWatcher();
        }

        public void Refresh()
        {
            m_Dirty = false;
            m_Files.Clear();

            string dir = PathHelpers.GetResolvedSnapshotStorageDirectory();
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
                return;

            try
            {
                string[] entries = Directory.GetFiles(dir);
                for (int i = 0; i < entries.Length; i++)
                {
                    string path = entries[i];
                    if (!IsSupportedSnapshotExtension(Path.GetExtension(path)))
                        continue;

                    var info = new FileInfo(path);
                    string screenshotCandidate = Path.ChangeExtension(path, ".png");
                    m_Files.Add(new SnapshotFileModel
                    {
                        FullPath = path,
                        FileName = info.Name,
                        DisplayName = Path.GetFileNameWithoutExtension(path),
                        SizeBytes = info.Length,
                        LastWriteUtc = info.LastWriteTimeUtc,
                        ScreenshotPath = File.Exists(screenshotCandidate) ? screenshotCandidate : null
                    });
                }

                m_Files.Sort((a, b) => b.LastWriteUtc.CompareTo(a.LastWriteUtc));
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Memory Profiler failed to enumerate snapshots in '{dir}': {ex.Message}");
            }

            FilesChanged?.Invoke();
        }

        public void PollChanges()
        {
            if (m_Dirty && !m_Disposed)
                Refresh();
        }

        void TryStartWatcher()
        {
            StopWatcher();
            string dir = PathHelpers.GetResolvedSnapshotStorageDirectory();
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
                return;

            try
            {
                m_Watcher = new FileSystemWatcher(dir)
                {
                    IncludeSubdirectories = false,
                    NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size
                };
                m_Watcher.Created += OnFsEvent;
                m_Watcher.Deleted += OnFsEvent;
                m_Watcher.Renamed += OnFsRenamed;
                m_Watcher.Changed += OnFsEvent;
                m_Watcher.EnableRaisingEvents = true;
            }
            catch
            {
                StopWatcher();
            }
        }

        void OnFsEvent(object sender, FileSystemEventArgs e)
        {
            if (IsSupportedSnapshotExtension(Path.GetExtension(e.FullPath)))
                m_Dirty = true;
        }

        void OnFsRenamed(object sender, RenamedEventArgs e)
        {
            if (IsSupportedSnapshotExtension(Path.GetExtension(e.FullPath))
                || IsSupportedSnapshotExtension(Path.GetExtension(e.OldFullPath)))
                m_Dirty = true;
        }

        void StopWatcher()
        {
            if (m_Watcher != null)
            {
                m_Watcher.EnableRaisingEvents = false;
                m_Watcher.Created -= OnFsEvent;
                m_Watcher.Deleted -= OnFsEvent;
                m_Watcher.Renamed -= OnFsRenamed;
                m_Watcher.Changed -= OnFsEvent;
                m_Watcher.Dispose();
                m_Watcher = null;
            }
        }

        public string ImportSnapshot(string sourceFilePath)
        {
            if (string.IsNullOrEmpty(sourceFilePath) || !File.Exists(sourceFilePath))
                return null;

            string dir = EnsureStorageDirectoryExists();
            if (string.IsNullOrEmpty(dir))
                return null;

            string fileName = Path.GetFileName(sourceFilePath);
            string destPath = MakeUniqueFilePath(dir, fileName);
            File.Copy(sourceFilePath, destPath, overwrite: false);

            string srcScreenshot = Path.ChangeExtension(sourceFilePath, ".png");
            if (File.Exists(srcScreenshot))
                File.Copy(srcScreenshot, Path.ChangeExtension(destPath, ".png"), overwrite: true);

            MemoryProfilerSettings.LastImportPath = Path.GetDirectoryName(sourceFilePath) ?? Application.dataPath;
            Refresh();
            return destPath;
        }

        public bool RenameSnapshot(SnapshotFileModel model, string newDisplayName)
        {
            if (model == null || string.IsNullOrWhiteSpace(newDisplayName) || !File.Exists(model.FullPath))
                return false;

            string dir = Path.GetDirectoryName(model.FullPath);
            string ext = Path.GetExtension(model.FullPath);
            string newPath = Path.Combine(dir ?? string.Empty, newDisplayName.Trim() + ext);
            if (string.Equals(model.FullPath, newPath, StringComparison.Ordinal) || File.Exists(newPath))
                return false;

            File.Move(model.FullPath, newPath);
            if (!string.IsNullOrEmpty(model.ScreenshotPath) && File.Exists(model.ScreenshotPath))
                File.Move(model.ScreenshotPath, Path.ChangeExtension(newPath, ".png"));

            Refresh();
            return true;
        }

        public bool DeleteSnapshot(SnapshotFileModel model)
        {
            if (model == null || !File.Exists(model.FullPath))
                return false;

            File.Delete(model.FullPath);
            if (!string.IsNullOrEmpty(model.ScreenshotPath) && File.Exists(model.ScreenshotPath))
                File.Delete(model.ScreenshotPath);

            Refresh();
            return true;
        }

        public void CaptureSnapshot(Action beforeCaptureEditor, Action<string, bool> onCompleted)
        {
            if (IsCapturing)
                return;

            string dir = EnsureStorageDirectoryExists();
            if (string.IsNullOrEmpty(dir))
            {
                onCompleted?.Invoke(null, false);
                return;
            }

            if (MemoryProfilerSettings.CloseSnapshotsWhenCapturingEditor)
                beforeCaptureEditor?.Invoke();

            if (MemoryProfilerSettings.GCCollectWhenCapturingEditor)
                GC.Collect();

            string stamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
            string snapPath = MakeUniqueFilePath(dir, $"Snapshot-{stamp}.snap");
            CaptureFlags flags = MemoryProfilerSettings.SnapshotCaptureFlags;

            IsCapturing = true;
            var sw = System.Diagnostics.Stopwatch.StartNew();

            void Finish(string path, bool success)
            {
                sw.Stop();
                IsCapturing = false;
                MemoryProfilerAnalytics.RecordCapture("Editor", (float)sw.Elapsed.TotalSeconds, success);
                Refresh();
                onCompleted?.Invoke(path, success);
            }

            if (MemoryProfilerSettings.CaptureWithScreenshot)
            {
                CoreMemoryProfiler.TakeSnapshot(snapPath, Finish, OnScreenshotCaptured, flags);
            }
            else
            {
                CoreMemoryProfiler.TakeSnapshot(snapPath, Finish, flags);
            }
        }

        static void OnScreenshotCaptured(string path, bool result, Unity.Profiling.DebugScreenCapture screenCapture)
        {
            if (!result || string.IsNullOrEmpty(path) || screenCapture.Width <= 0 || screenCapture.Height <= 0)
                return;

            try
            {
                var raw = screenCapture.RawImageDataReference;
                if (!raw.IsCreated || raw.Length == 0)
                    return;

                var tex = new Texture2D(screenCapture.Width, screenCapture.Height, screenCapture.ImageFormat, false);
                try
                {
                    tex.LoadRawTextureData(raw);
                    tex.Apply(false, false);
                    byte[] png = tex.EncodeToPNG();
                    if (png != null && png.Length > 0)
                        File.WriteAllBytes(Path.ChangeExtension(path, ".png"), png);
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(tex);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Memory Profiler failed to save snapshot screenshot: {ex.Message}");
            }
        }

        public string GetActiveTargetLabel()
        {
            try
            {
                var conn = EditorConnection.instance;
                if (conn != null && conn.ConnectedPlayers != null && conn.ConnectedPlayers.Count > 0)
                    return $"Connected Player ({conn.ConnectedPlayers[0].name})";
            }
            catch
            {
                // Headless/batchmode fallback
            }
            return "Editor";
        }

        string EnsureStorageDirectoryExists()
        {
            string dir = PathHelpers.GetResolvedSnapshotStorageDirectory();
            if (string.IsNullOrEmpty(dir))
                return null;
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
                TryStartWatcher();
            }
            return dir;
        }

        static string MakeUniqueFilePath(string dir, string fileName)
        {
            string baseName = Path.GetFileNameWithoutExtension(fileName);
            string ext = Path.GetExtension(fileName);
            string candidate = Path.Combine(dir, fileName);
            int suffix = 1;
            while (File.Exists(candidate))
            {
                candidate = Path.Combine(dir, $"{baseName}_{suffix}{ext}");
                suffix++;
            }
            return candidate;
        }

        static bool IsSupportedSnapshotExtension(string ext)
        {
            if (string.IsNullOrEmpty(ext))
                return false;
            for (int i = 0; i < k_SupportedExtensions.Length; i++)
            {
                if (string.Equals(ext, k_SupportedExtensions[i], StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        public void Dispose()
        {
            if (m_Disposed)
                return;
            m_Disposed = true;
            StopWatcher();
            FilesChanged = null;
            m_Files.Clear();
        }
    }
}
