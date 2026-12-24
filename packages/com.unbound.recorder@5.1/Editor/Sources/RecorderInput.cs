// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;

namespace UnityEditor.Recorder
{
    public class RecorderInput : IDisposable
    {
        public RecorderInputSettings settings { get; set; }

        public RecorderInput()
        {
        }

        protected internal virtual void SessionCreated(RecordingSession session)
        {
        }

        protected internal virtual void BeginRecording(RecordingSession session)
        {
        }

        protected internal virtual void NewFrameStarting(RecordingSession session)
        {
        }

        protected internal virtual void NewFrameReady(RecordingSession session)
        {
        }

        protected internal virtual void FrameDone(RecordingSession session)
        {
        }

        protected internal virtual void EndRecording(RecordingSession session)
        {
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
        }
    }
}
