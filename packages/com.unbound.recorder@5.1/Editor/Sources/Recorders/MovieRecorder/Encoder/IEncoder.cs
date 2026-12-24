// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using Unity.Collections;
using UnityEditor.Media;
using UnityEngine;

namespace UnityEditor.Recorder.Encoder
{
    public interface IEncoder
    {
        public enum VideoInputPath
        {
            GPUBuffer = 0,
            CPUBuffer = 1
        }

        VideoInputPath GetVideoInputPath => VideoInputPath.CPUBuffer;

        void OpenStream(IEncoderSettings settings, RecordingContext ctx);

        void AddVideoFrame(NativeArray<byte> bytes, MediaTime time)
        {
        }

        void AddVideoFrame(RenderTexture frame, MediaTime time)
        {
        }

        void AddAudioFrame(NativeArray<float> bytes)
        {
        }

        void CloseStream();
    }
}
