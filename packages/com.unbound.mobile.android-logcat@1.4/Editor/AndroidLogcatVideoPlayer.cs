// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.IO;
using UnityEngine;
using UnityEngine.Video;

namespace Unity.Android.Logcat
{
    internal class AndroidLogcatVideoPlayer : IDisposable
    {
        private GameObject m_HostObject;
        private VideoPlayer m_VideoPlayer;
        private RenderTexture m_TargetTexture;
        private string m_CurrentUrl = string.Empty;
        private bool m_Disposed;

        internal bool IsPrepared => m_VideoPlayer != null && m_VideoPlayer.isPrepared;
        internal bool IsPlaying => m_VideoPlayer != null && m_VideoPlayer.isPlaying;
        internal double LengthSeconds => m_VideoPlayer != null ? m_VideoPlayer.length : 0.0;
        internal double TimeSeconds
        {
            get => m_VideoPlayer != null ? m_VideoPlayer.time : 0.0;
            set
            {
                if (m_VideoPlayer != null && m_VideoPlayer.isPrepared)
                    m_VideoPlayer.time = Math.Max(0.0, Math.Min(value, m_VideoPlayer.length));
            }
        }

        internal Texture Texture => m_TargetTexture;
        internal string CurrentFilePath => m_CurrentUrl;

        internal event Action FrameReady;

        internal void Load(string filePath)
        {
            if (m_Disposed || string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
                return;

            EnsureVideoPlayer();
            m_CurrentUrl = filePath;
            m_VideoPlayer.Stop();
            m_VideoPlayer.url = new Uri(Path.GetFullPath(filePath)).AbsoluteUri;
            m_VideoPlayer.Prepare();
        }

        internal void Play()
        {
            if (m_VideoPlayer != null && m_VideoPlayer.isPrepared)
                m_VideoPlayer.Play();
        }

        internal void Pause()
        {
            if (m_VideoPlayer != null && m_VideoPlayer.isPlaying)
                m_VideoPlayer.Pause();
        }

        internal void Stop()
        {
            if (m_VideoPlayer != null)
                m_VideoPlayer.Stop();
        }

        private void EnsureVideoPlayer()
        {
            if (m_HostObject != null && m_VideoPlayer != null)
                return;

            m_HostObject = new GameObject("AndroidLogcatVideoPlayerHost")
            {
                hideFlags = HideFlags.HideAndDontSave
            };

            m_VideoPlayer = m_HostObject.AddComponent<VideoPlayer>();
            m_VideoPlayer.playOnAwake = false;
            m_VideoPlayer.isLooping = true;
            m_VideoPlayer.renderMode = VideoRenderMode.RenderTexture;
            m_VideoPlayer.audioOutputMode = VideoAudioOutputMode.None;
            m_VideoPlayer.sendFrameReadyEvents = true;
            m_VideoPlayer.prepareCompleted += OnPrepareCompleted;
            m_VideoPlayer.frameReady += OnFrameReady;
        }

        private void OnPrepareCompleted(VideoPlayer source)
        {
            int width = (int)Math.Max(64u, source.width);
            int height = (int)Math.Max(64u, source.height);

            if (m_TargetTexture == null || m_TargetTexture.width != width || m_TargetTexture.height != height)
            {
                ReleaseTargetTexture();
                m_TargetTexture = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32)
                {
                    hideFlags = HideFlags.HideAndDontSave
                };
                m_TargetTexture.Create();
            }

            source.targetTexture = m_TargetTexture;
            source.Play();
            FrameReady?.Invoke();
        }

        private void OnFrameReady(VideoPlayer source, long frameIdx)
        {
            FrameReady?.Invoke();
        }

        private void ReleaseTargetTexture()
        {
            if (m_TargetTexture != null)
            {
                m_TargetTexture.Release();
                UnityEngine.Object.DestroyImmediate(m_TargetTexture);
                m_TargetTexture = null;
            }
        }

        public void Dispose()
        {
            if (m_Disposed)
                return;

            m_Disposed = true;
            if (m_VideoPlayer != null)
            {
                m_VideoPlayer.prepareCompleted -= OnPrepareCompleted;
                m_VideoPlayer.frameReady -= OnFrameReady;
                m_VideoPlayer.Stop();
                m_VideoPlayer.targetTexture = null;
                m_VideoPlayer = null;
            }

            ReleaseTargetTexture();

            if (m_HostObject != null)
            {
                UnityEngine.Object.DestroyImmediate(m_HostObject);
                m_HostObject = null;
            }
        }
    }
}
