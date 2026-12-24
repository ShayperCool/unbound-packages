// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using Unity.Collections;
using UnityEngine;

namespace UnityEditor.Recorder.Input
{
    internal class AudioRendererWrapper : ScriptableObject
    {
        private static AudioRendererWrapper s_Instance;

        [SerializeField]
        private int s_StartCount = 0;

        private static AudioRendererWrapper Instance
        {
            get
            {
                if (s_Instance == null)
                {
                    s_Instance = CreateInstance<AudioRendererWrapper>();
                    s_Instance.hideFlags = HideFlags.HideAndDontSave;
                }
                return s_Instance;
            }
        }

        public static bool Start()
        {
            var inst = Instance;
            if (inst.s_StartCount == 0)
            {
                if (!AudioRenderer.Start())
                    return false;
            }
            inst.s_StartCount++;
            return true;
        }

        public static void Stop()
        {
            var inst = Instance;
            if (inst.s_StartCount <= 0)
                return;
            inst.s_StartCount--;
            if (inst.s_StartCount == 0)
                AudioRenderer.Stop();
        }
    }

    public class AudioInput : RecorderInput
    {
        private NativeArray<float> m_Buffer;
        private int m_WrittenSampleCount;
        private bool m_AudioRendererStarted;

        public AudioInput()
        {
        }

        public AudioInputSettings AudioSettings => settings as AudioInputSettings;

        public ushort ChannelCount { get; private set; }

        public int SampleRate { get; private set; }

        public int GetBufferSize()
        {
            return m_WrittenSampleCount;
        }

        public void GetBuffer(ref NativeArray<float> userArray, out int writtenSize)
        {
            writtenSize = m_WrittenSampleCount;
            if (writtenSize <= 0 || !m_Buffer.IsCreated)
                return;

            if (!userArray.IsCreated || userArray.Length < writtenSize)
            {
                if (userArray.IsCreated)
                    userArray.Dispose();
                userArray = new NativeArray<float>(writtenSize, Allocator.Persistent);
            }

            NativeArray<float>.Copy(m_Buffer, 0, userArray, 0, writtenSize);
        }

        internal NativeArray<float> MainBuffer => m_Buffer;

        protected internal override void BeginRecording(RecordingSession session)
        {
            base.BeginRecording(session);
            SampleRate = UnityEngine.AudioSettings.outputSampleRate;
            ChannelCount = GetChannelCount(UnityEngine.AudioSettings.speakerMode);
            m_WrittenSampleCount = 0;
            m_AudioRendererStarted = AudioRendererWrapper.Start();
        }

        protected internal override void NewFrameReady(RecordingSession session)
        {
            base.NewFrameReady(session);
            m_WrittenSampleCount = 0;
            if (!m_AudioRendererStarted)
                return;

            int samplesPerChannel = AudioRenderer.GetSampleCountForCaptureFrame();
            if (samplesPerChannel <= 0)
                return;

            int totalSamples = samplesPerChannel * ChannelCount;
            if (!m_Buffer.IsCreated || m_Buffer.Length < totalSamples)
            {
                if (m_Buffer.IsCreated)
                    m_Buffer.Dispose();
                m_Buffer = new NativeArray<float>(totalSamples, Allocator.Persistent, NativeArrayOptions.ClearMemory);
            }

            var slice = m_Buffer.GetSubArray(0, totalSamples);
            if (AudioRenderer.Render(slice))
                m_WrittenSampleCount = totalSamples;
        }

        protected internal override void FrameDone(RecordingSession session)
        {
            base.FrameDone(session);
            m_WrittenSampleCount = 0;
        }

        protected internal override void EndRecording(RecordingSession session)
        {
            if (m_AudioRendererStarted)
            {
                AudioRendererWrapper.Stop();
                m_AudioRendererStarted = false;
            }
            if (m_Buffer.IsCreated)
                m_Buffer.Dispose();
            m_WrittenSampleCount = 0;
            base.EndRecording(session);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (m_AudioRendererStarted)
                {
                    AudioRendererWrapper.Stop();
                    m_AudioRendererStarted = false;
                }
                if (m_Buffer.IsCreated)
                    m_Buffer.Dispose();
            }
            base.Dispose(disposing);
        }

        internal static ushort GetChannelCount(AudioSpeakerMode mode)
        {
            switch (mode)
            {
                case AudioSpeakerMode.Mono: return 1;
                case AudioSpeakerMode.Stereo: return 2;
                case AudioSpeakerMode.Quad: return 4;
                case AudioSpeakerMode.Surround: return 5;
                case AudioSpeakerMode.Mode5point1: return 6;
                case AudioSpeakerMode.Mode7point1: return 8;
                case AudioSpeakerMode.Prologic: return 2;
                default: return 2;
            }
        }
    }
}
