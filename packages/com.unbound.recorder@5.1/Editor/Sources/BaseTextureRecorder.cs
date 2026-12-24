// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEditor.Recorder
{
    public abstract class BaseTextureRecorder<T> : GenericRecorder<T> where T : RecorderSettings
    {
        private struct PendingReadback
        {
            public AsyncGPUReadbackRequest Request;
            public NativeArray<byte> Buffer;
            public int FrameIndex;
            public float RecorderTime;
        }

        protected bool UseAsyncGPUReadback = true;

        private readonly Queue<PendingReadback> m_PendingReadbacks = new Queue<PendingReadback>();
        private PooledBufferAsyncGPUReadback m_ReadbackPool;
        private Texture2D m_ReusableReadbackTexture;
        private int m_ActiveReadbackFrameIndex;
        private float m_ActiveReadbackRecorderTime;

        protected abstract TextureFormat ReadbackTextureFormat { get; }

        internal int ActiveReadbackFrameIndex => m_ActiveReadbackFrameIndex;
        internal float ActiveReadbackRecorderTime => m_ActiveReadbackRecorderTime;

        protected internal override bool BeginRecording(RecordingSession session)
        {
            if (!base.BeginRecording(session))
                return false;

            m_PendingReadbacks.Clear();
            m_ReadbackPool = new PooledBufferAsyncGPUReadback();
            return true;
        }

        protected internal override void PrepareNewFrame(RecordingSession ctx)
        {
            base.PrepareNewFrame(ctx);
            ProcessCompletedReadbacks(flushAll: false);
        }

        protected internal override void RecordFrame(RecordingSession session)
        {
            if (m_Inputs == null || m_Inputs.Count == 0)
                return;

            var rtInput = FindRenderTextureInput();
            if (rtInput == null)
                return;

            var rt = rtInput.OutputRenderTexture;
            if (rt == null)
                return;

            bool useAsync = UseAsyncGPUReadback &&
                            SystemInfo.supportsAsyncGPUReadback &&
                            IsAsyncReadbackFormatCompatible(rt, ReadbackTextureFormat);
            if (useAsync)
            {
                var req = m_ReadbackPool.Request(rt, ReadbackTextureFormat, out var buffer);
                m_PendingReadbacks.Enqueue(new PendingReadback
                {
                    Request = req,
                    Buffer = buffer,
                    FrameIndex = session != null ? session.frameIndex : RecordedFramesCount,
                    RecorderTime = session != null ? session.recorderTime : 0.0f
                });
                ProcessCompletedReadbacks(flushAll: false);
            }
            else
            {
                m_ActiveReadbackFrameIndex = session != null ? session.frameIndex : RecordedFramesCount;
                m_ActiveReadbackRecorderTime = session != null ? session.recorderTime : 0.0f;

                EnsureReusableReadbackTexture(rt.width, rt.height, ReadbackTextureFormat);
                using (new RenderTextureActiveGuard(rt))
                {
                    m_ReusableReadbackTexture.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0, false);
                    m_ReusableReadbackTexture.Apply(false, false);
                }

                WriteFrame(m_ReusableReadbackTexture);
            }
        }

        protected internal override void EndRecording(RecordingSession session)
        {
            ProcessCompletedReadbacks(flushAll: true);
            DisposeEncoder();

            if (m_ReusableReadbackTexture != null)
            {
                UnityHelpers.Destroy(m_ReusableReadbackTexture);
                m_ReusableReadbackTexture = null;
            }

            if (m_ReadbackPool != null)
            {
                m_ReadbackPool.Dispose();
                m_ReadbackPool = null;
            }

            base.EndRecording(session);
        }

        protected virtual void WriteFrame(Texture2D t)
        {
        }

        protected virtual void WriteFrame(AsyncGPUReadbackRequest r)
        {
        }

        protected virtual void DisposeEncoder()
        {
        }

        internal BaseRenderTextureInput FindRenderTextureInput()
        {
            if (m_Inputs == null)
                return null;

            for (int i = 0; i < m_Inputs.Count; i++)
            {
                if (m_Inputs[i] is BaseRenderTextureInput rtInput)
                    return rtInput;
            }
            return null;
        }

        private static bool IsAsyncReadbackFormatCompatible(RenderTexture rt, TextureFormat targetFormat)
        {
            if (rt == null)
                return false;

            switch (targetFormat)
            {
                case TextureFormat.RGBA32:
                case TextureFormat.ARGB32:
                    return rt.format == RenderTextureFormat.ARGB32 || rt.format == RenderTextureFormat.Default;
                case TextureFormat.RGBAHalf:
                    return rt.format == RenderTextureFormat.ARGBHalf || rt.format == RenderTextureFormat.DefaultHDR;
                case TextureFormat.RGBAFloat:
                    return rt.format == RenderTextureFormat.ARGBFloat;
                default:
                    // Formats such as RGB24 require channel-stripping conversion via ReadPixels.
                    return false;
            }
        }

        private void EnsureReusableReadbackTexture(int width, int height, TextureFormat format)
        {
            if (m_ReusableReadbackTexture != null &&
                m_ReusableReadbackTexture.width == width &&
                m_ReusableReadbackTexture.height == height &&
                m_ReusableReadbackTexture.format == format)
            {
                return;
            }

            if (m_ReusableReadbackTexture != null)
                UnityHelpers.Destroy(m_ReusableReadbackTexture);

            bool linear = format == TextureFormat.RGBAHalf || format == TextureFormat.RGBAFloat;
            m_ReusableReadbackTexture = new Texture2D(width, height, format, false, linear)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
        }

        private void ProcessCompletedReadbacks(bool flushAll)
        {
            while (m_PendingReadbacks.Count > 0)
            {
                var head = m_PendingReadbacks.Peek();
                if (!head.Request.done)
                {
                    if (!flushAll)
                        break;
                    head.Request.WaitForCompletion();
                }

                m_PendingReadbacks.Dequeue();
                m_ActiveReadbackFrameIndex = head.FrameIndex;
                m_ActiveReadbackRecorderTime = head.RecorderTime;

                try
                {
                    if (!head.Request.hasError)
                        WriteFrame(head.Request);
                    else
                        ConsoleLogMessage("[Recorder] AsyncGPUReadback reported an error for frame " + head.FrameIndex, LogType.Warning);
                }
                finally
                {
                    m_ReadbackPool?.Return(head.Buffer);
                }
            }
        }
    }
}
