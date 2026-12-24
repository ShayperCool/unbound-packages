using System;
using System.Diagnostics;
using UnityEditor.Build.Pipeline.Interfaces;

namespace UnityEditor.Build.Pipeline.Utilities
{
    public class ProgressTracker : IProgressTracker, IDisposable
    {
        private bool m_Disposed;

        public int TaskCount { get; set; }
        protected int CurrentTask { get; set; }
        protected string CurrentTaskTitle { get; set; }
        protected long TimeStamp { get; set; }
        protected long UpdateFrequency { get; set; }

        public uint UpdatesPerSecond
        {
            get => UpdateFrequency > 0 ? (uint)(Stopwatch.Frequency / UpdateFrequency) : 0u;
            set => UpdateFrequency = value > 0 ? Stopwatch.Frequency / value : 0L;
        }

        public float Progress => TaskCount > 0 ? Math.Min(1f, (float)CurrentTask / TaskCount) : 0f;

        public ProgressTracker()
        {
            UpdatesPerSecond = 20;
            TimeStamp = Stopwatch.GetTimestamp();
        }

        public virtual bool UpdateTask(string taskTitle)
        {
            CurrentTaskTitle = taskTitle;
            CurrentTask++;
            TimeStamp = Stopwatch.GetTimestamp();
            return true;
        }

        public virtual bool UpdateInfo(string taskInfo)
        {
            TimeStamp = Stopwatch.GetTimestamp();
            return true;
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (m_Disposed)
                return;
            if (disposing)
            {
                try
                {
                    EditorUtility.ClearProgressBar();
                }
                catch
                {
                    // Safe in headless test mode
                }
            }
            m_Disposed = true;
        }
    }
}
