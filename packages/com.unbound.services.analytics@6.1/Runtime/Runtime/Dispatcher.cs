// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using UnityEngine;

namespace Unity.Services.Analytics.Internal
{
    internal sealed class Dispatcher : IDisposable
    {
        private readonly IBuffer _buffer;
        private readonly DiskCache _diskCache;
        private readonly WebRequestHelper _webRequestHelper;
        private readonly string _endpointUrl;
        private byte[] _uploadScratch;
        private int _inFlightPayloadBytes;
        private bool _flushInProgress;
        private bool _disposed;

        public Dispatcher(
            IBuffer buffer,
            DiskCache diskCache,
            WebRequestHelper webRequestHelper,
            string endpointUrl)
        {
            _buffer = buffer;
            _diskCache = diskCache;
            _webRequestHelper = webRequestHelper;
            _endpointUrl = endpointUrl;
        }

        public bool FlushInProgress => _flushInProgress || (_webRequestHelper != null && _webRequestHelper.IsBusy);

        public void Flush()
        {
            if (_disposed || _buffer == null)
            {
                return;
            }

            if (FlushInProgress)
            {
                Debug.LogWarning("Analytics flush is already in progress.");
                return;
            }

            if (_buffer.EventCount <= 0)
            {
                return;
            }

            _flushInProgress = true;
            try
            {
                if (string.IsNullOrEmpty(_endpointUrl) || _webRequestHelper == null)
                {
                    // Clean-room offline/local mode: clear buffered events without allocating
                    // upload scratch buffers or contacting proprietary endpoints.
                    _buffer.ClearBuffer();
                    _flushInProgress = false;
                    return;
                }

                int payloadBytes = _buffer.DrainTo(ref _uploadScratch);
                if (payloadBytes <= 0)
                {
                    _flushInProgress = false;
                    return;
                }

                byte[] payloadBuffer = _uploadScratch;
                _inFlightPayloadBytes = payloadBytes;

                bool started = _webRequestHelper.SendJsonPost(
                    _endpointUrl,
                    payloadBuffer,
                    payloadBytes,
                    (success, statusCode) =>
                    {
                        if (_disposed)
                        {
                            return;
                        }

                        if (!success)
                        {
                            _diskCache?.Write(payloadBuffer, payloadBytes);
                        }
                        else
                        {
                            _diskCache?.Clear();
                        }

                        _inFlightPayloadBytes = 0;
                        _flushInProgress = false;
                    });

                if (!started)
                {
                    _diskCache?.Write(payloadBuffer, payloadBytes);
                    _inFlightPayloadBytes = 0;
                    _flushInProgress = false;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Analytics flush encountered an error: {ex.Message}");
                _inFlightPayloadBytes = 0;
                _flushInProgress = false;
            }
        }

        public void PersistForShutdown()
        {
            if (_disposed || string.IsNullOrEmpty(_endpointUrl))
            {
                _buffer?.ClearBuffer();
                return;
            }

            if (_inFlightPayloadBytes > 0 && _uploadScratch != null)
            {
                _diskCache?.Write(_uploadScratch, _inFlightPayloadBytes);
                _inFlightPayloadBytes = 0;
            }
            else if (_buffer != null && _buffer.EventCount > 0)
            {
                int payloadBytes = _buffer.DrainTo(ref _uploadScratch);
                if (payloadBytes > 0 && _uploadScratch != null)
                {
                    _diskCache?.Write(_uploadScratch, payloadBytes);
                }
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            PersistForShutdown();
            _disposed = true;
            _flushInProgress = false;
            _inFlightPayloadBytes = 0;
            _webRequestHelper?.Dispose();
            _uploadScratch = null;
        }
    }
}
