// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.IO;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEditor.Recorder.Input;
using UnityEngine;

namespace UnityEditor.Recorder
{
    /// <summary>
    /// Zero-allocation steady-state RIFF/WAVE 32-bit IEEE float encoder.
    /// </summary>
    public class WAVEncoder : IDisposable
    {
        private const int k_HeaderSize = 44;
        private const ushort k_WaveFormatIeeeFloat = 3;
        private const ushort k_BitsPerSample = 32;

        private FileStream m_Stream;
        private byte[] m_WriteBuffer;
        private readonly byte[] m_HeaderBuffer = new byte[k_HeaderSize];
        private long m_TotalDataBytes;
        private bool m_Stopped;

        public WAVEncoder(string filename)
        {
            if (string.IsNullOrEmpty(filename))
                throw new ArgumentException("WAV output filename cannot be empty.", nameof(filename));

            string dir = Path.GetDirectoryName(filename);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            m_WriteBuffer = new byte[16384];
            m_Stream = new FileStream(filename, FileMode.Create, FileAccess.Write, FileShare.None, 16384);
            // Reserve 44-byte RIFF/WAVE header
            m_Stream.Write(m_HeaderBuffer, 0, k_HeaderSize);
        }

        public unsafe void AddSamples(NativeArray<float> data)
        {
            if (m_Stopped || m_Stream == null || !data.IsCreated)
                return;

            int sampleCount = data.Length;
            if (sampleCount <= 0)
                return;

            int byteCount = sampleCount * sizeof(float);
            if (m_WriteBuffer.Length < byteCount)
                m_WriteBuffer = new byte[byteCount];

            void* src = data.GetUnsafeReadOnlyPtr();
            fixed (byte* dst = m_WriteBuffer)
            {
                Buffer.MemoryCopy(src, dst, m_WriteBuffer.Length, byteCount);
            }

            m_Stream.Write(m_WriteBuffer, 0, byteCount);
            m_TotalDataBytes += byteCount;
        }

        public void Stop()
        {
            if (m_Stopped)
                return;
            m_Stopped = true;

            if (m_Stream == null)
                return;

            try
            {
                long totalFileLength = k_HeaderSize + m_TotalDataBytes;
                ushort channels = AudioInput.GetChannelCount(AudioSettings.speakerMode);
                uint sampleRate = (uint)Mathf.Max(1, AudioSettings.outputSampleRate);
                ushort blockAlign = (ushort)(channels * (k_BitsPerSample / 8));
                uint byteRate = sampleRate * blockAlign;
                uint riffChunkSize = (uint)(totalFileLength - 8);
                uint dataChunkSize = (uint)m_TotalDataBytes;

                // "RIFF"
                m_HeaderBuffer[0] = (byte)'R';
                m_HeaderBuffer[1] = (byte)'I';
                m_HeaderBuffer[2] = (byte)'F';
                m_HeaderBuffer[3] = (byte)'F';
                WriteUInt32LE(m_HeaderBuffer, 4, riffChunkSize);

                // "WAVE"
                m_HeaderBuffer[8] = (byte)'W';
                m_HeaderBuffer[9] = (byte)'A';
                m_HeaderBuffer[10] = (byte)'V';
                m_HeaderBuffer[11] = (byte)'E';

                // "fmt "
                m_HeaderBuffer[12] = (byte)'f';
                m_HeaderBuffer[13] = (byte)'m';
                m_HeaderBuffer[14] = (byte)'t';
                m_HeaderBuffer[15] = (byte)' ';
                WriteUInt32LE(m_HeaderBuffer, 16, 16u);
                WriteUInt16LE(m_HeaderBuffer, 20, k_WaveFormatIeeeFloat);
                WriteUInt16LE(m_HeaderBuffer, 22, channels);
                WriteUInt32LE(m_HeaderBuffer, 24, sampleRate);
                WriteUInt32LE(m_HeaderBuffer, 28, byteRate);
                WriteUInt16LE(m_HeaderBuffer, 32, blockAlign);
                WriteUInt16LE(m_HeaderBuffer, 34, k_BitsPerSample);

                // "data"
                m_HeaderBuffer[36] = (byte)'d';
                m_HeaderBuffer[37] = (byte)'a';
                m_HeaderBuffer[38] = (byte)'t';
                m_HeaderBuffer[39] = (byte)'a';
                WriteUInt32LE(m_HeaderBuffer, 40, dataChunkSize);

                m_Stream.Seek(0, SeekOrigin.Begin);
                m_Stream.Write(m_HeaderBuffer, 0, k_HeaderSize);
                m_Stream.Flush();
            }
            finally
            {
                m_Stream.Dispose();
                m_Stream = null;
            }
        }

        public void Dispose()
        {
            Stop();
        }

        private static void WriteUInt16LE(byte[] buf, int offset, ushort value)
        {
            buf[offset] = (byte)(value & 0xFF);
            buf[offset + 1] = (byte)((value >> 8) & 0xFF);
        }

        private static void WriteUInt32LE(byte[] buf, int offset, uint value)
        {
            buf[offset] = (byte)(value & 0xFF);
            buf[offset + 1] = (byte)((value >> 8) & 0xFF);
            buf[offset + 2] = (byte)((value >> 16) & 0xFF);
            buf[offset + 3] = (byte)((value >> 24) & 0xFF);
        }
    }

    internal class AudioRecorder : GenericRecorder<AudioRecorderSettings>
    {
        private WAVEncoder m_Encoder;

        protected internal override bool BeginRecording(RecordingSession session)
        {
            if (!base.BeginRecording(session))
                return false;

            string path = Settings.FileNameGenerator.BuildAbsolutePath(session);
            m_Encoder = new WAVEncoder(path);
            return true;
        }

        protected internal override void RecordFrame(RecordingSession ctx)
        {
            if (m_Encoder == null || m_Inputs == null || m_Inputs.Count == 0)
                return;

            if (m_Inputs[0] is AudioInput audioInput)
            {
                int count = audioInput.GetBufferSize();
                if (count > 0 && audioInput.MainBuffer.IsCreated)
                    m_Encoder.AddSamples(audioInput.MainBuffer.GetSubArray(0, count));
            }
        }

        protected internal override void EndRecording(RecordingSession session)
        {
            if (m_Encoder != null)
            {
                m_Encoder.Dispose();
                m_Encoder = null;
            }
            base.EndRecording(session);
        }
    }
}
