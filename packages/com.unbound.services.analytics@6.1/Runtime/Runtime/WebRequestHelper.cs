// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using UnityEngine;
using UnityEngine.Networking;

namespace Unity.Services.Analytics.Internal
{
    internal sealed class WebRequestHelper : IDisposable
    {
        private UnityWebRequest _activeRequest;
        private bool _disposed;

        public bool IsBusy => _activeRequest != null;

        public bool SendJsonPost(string endpointUrl, byte[] payload, int length, Action<bool, long> onComplete)
        {
            if (_disposed || _activeRequest != null || string.IsNullOrEmpty(endpointUrl) || payload == null || length <= 0)
            {
                return false;
            }

            try
            {
                byte[] body = new byte[length];
                Buffer.BlockCopy(payload, 0, body, 0, length);

                var request = new UnityWebRequest(endpointUrl, UnityWebRequest.kHttpVerbPOST);
                request.uploadHandler = new UploadHandlerRaw(body) { contentType = "application/json" };
                request.downloadHandler = new DownloadHandlerBuffer();
                request.timeout = 10;

                _activeRequest = request;
                UnityWebRequestAsyncOperation op = request.SendWebRequest();
                op.completed += _ =>
                {
                    if (_disposed || !ReferenceEquals(_activeRequest, request))
                    {
                        return;
                    }

                    bool ok = false;
                    long code = 0;
                    try
                    {
                        ok = request.result == UnityWebRequest.Result.Success;
                        code = request.responseCode;
                    }
                    catch (Exception)
                    {
                        ok = false;
                        code = 0;
                    }
                    finally
                    {
                        if (ReferenceEquals(_activeRequest, request))
                        {
                            _activeRequest = null;
                        }
                        try
                        {
                            request.Dispose();
                        }
                        catch (Exception)
                        {
                            // Ignore already-disposed request during teardown.
                        }
                    }

                    if (!_disposed)
                    {
                        onComplete?.Invoke(ok, code);
                    }
                };
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Analytics upload request could not be started: {ex.Message}");
                DisposeActiveRequest();
                onComplete?.Invoke(false, 0);
                return false;
            }
        }

        public void Dispose()
        {
            _disposed = true;
            DisposeActiveRequest();
        }

        private void DisposeActiveRequest()
        {
            if (_activeRequest != null)
            {
                try
                {
                    _activeRequest.Abort();
                    _activeRequest.Dispose();
                }
                catch (Exception)
                {
                    // Ignore shutdown disposal errors.
                }
                _activeRequest = null;
            }
        }
    }
}
