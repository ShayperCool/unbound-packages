// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEditor.Recorder
{
    /// <summary>
    /// Pools NativeArray byte buffers for AsyncGPUReadback to avoid per-frame native allocations
    /// while keeping in-flight readback buffers alive across resolution changes.
    /// </summary>
    internal class PooledBufferAsyncGPUReadback : IDisposable
    {
        private readonly Stack<NativeArray<byte>> m_Pool = new Stack<NativeArray<byte>>();
        private readonly List<NativeArray<byte>> m_AllBuffers = new List<NativeArray<byte>>();
        private int m_BufferSize;
        private bool m_Disposed;

        public NativeArray<byte> Rent(int byteSize)
        {
            if (byteSize <= 0)
                return default;

            if (m_BufferSize != byteSize)
            {
                // Dispose only idle pooled buffers; leave in-flight rented buffers intact
                // so Return() can dispose them once their AsyncGPUReadbackRequest finishes.
                DisposeIdlePoolBuffers();
                m_BufferSize = byteSize;
            }

            if (m_Pool.Count > 0)
                return m_Pool.Pop();

            var buffer = new NativeArray<byte>(byteSize, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            m_AllBuffers.Add(buffer);
            return buffer;
        }

        public void Return(NativeArray<byte> buffer)
        {
            if (!buffer.IsCreated)
                return;

            if (m_Disposed || buffer.Length != m_BufferSize)
            {
                RemoveTrackedBuffer(buffer);
                buffer.Dispose();
                return;
            }

            m_Pool.Push(buffer);
        }

        public AsyncGPUReadbackRequest Request(RenderTexture source, TextureFormat format, out NativeArray<byte> rentedBuffer)
        {
            int bytesPerPixel = GetBytesPerPixel(format);
            int byteSize = source.width * source.height * bytesPerPixel;
            rentedBuffer = Rent(byteSize);
            return AsyncGPUReadback.RequestIntoNativeArray(ref rentedBuffer, source, 0, format);
        }

        internal static int GetBytesPerPixel(TextureFormat format)
        {
            switch (format)
            {
                case TextureFormat.RGB24:
                    return 3;
                case TextureFormat.RGBA32:
                case TextureFormat.ARGB32:
                case TextureFormat.BGRA32:
                    return 4;
                case TextureFormat.RGBAHalf:
                    return 8;
                case TextureFormat.RGBAFloat:
                    return 16;
                default:
                    return 4;
            }
        }

        private void DisposeIdlePoolBuffers()
        {
            while (m_Pool.Count > 0)
            {
                var idle = m_Pool.Pop();
                RemoveTrackedBuffer(idle);
                if (idle.IsCreated)
                    idle.Dispose();
            }
        }

        private void RemoveTrackedBuffer(NativeArray<byte> buffer)
        {
            for (int i = m_AllBuffers.Count - 1; i >= 0; i--)
            {
                if (m_AllBuffers[i].Equals(buffer))
                {
                    m_AllBuffers.RemoveAt(i);
                    break;
                }
            }
        }

        private void DisposeAllBuffers()
        {
            m_Pool.Clear();
            for (int i = 0; i < m_AllBuffers.Count; i++)
            {
                if (m_AllBuffers[i].IsCreated)
                    m_AllBuffers[i].Dispose();
            }
            m_AllBuffers.Clear();
        }

        public void Dispose()
        {
            if (m_Disposed)
                return;
            m_Disposed = true;
            DisposeAllBuffers();
        }
    }
}
