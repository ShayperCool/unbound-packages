// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using UnityEngine;

namespace Unity.Services.Analytics
{
    internal sealed class AnalyticsContainer : MonoBehaviour
    {
        private const float AutoFlushIntervalSeconds = 60f;
        private const float SessionTimeoutSeconds = 300f;

        private AnalyticsServiceInstance _service;
        private float _flushElapsedSeconds;
        private float _pausedAtRealtime;
        private bool _isPaused;

        internal static AnalyticsContainer CreateContainer(AnalyticsServiceInstance service)
        {
            if (!Application.isPlaying)
            {
                return null;
            }

            var containerObject = new GameObject("AnalyticsContainer")
            {
                hideFlags = HideFlags.HideAndDontSave,
            };
            DontDestroyOnLoad(containerObject);

            var container = containerObject.AddComponent<AnalyticsContainer>();
            container._service = service;
            return container;
        }

        private void Update()
        {
            AnalyticsServiceInstance service = _service;
            if (service == null || !service.IsCollecting)
            {
                return;
            }

            _flushElapsedSeconds += Time.unscaledDeltaTime;
            if (_flushElapsedSeconds >= AutoFlushIntervalSeconds)
            {
                _flushElapsedSeconds = 0f;
                service.Flush();
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            AnalyticsServiceInstance service = _service;
            if (service == null)
            {
                return;
            }

            if (pauseStatus)
            {
                _isPaused = true;
                _pausedAtRealtime = Time.realtimeSinceStartup;
                service.Flush();
            }
            else if (_isPaused)
            {
                _isPaused = false;
                if (Time.realtimeSinceStartup - _pausedAtRealtime >= SessionTimeoutSeconds)
                {
                    service.StartNewSession();
                }
            }
        }

        private void OnApplicationQuit()
        {
            AnalyticsServiceInstance service = _service;
            if (service != null)
            {
                _service = null;
                service.Shutdown();
            }
        }

        private void OnDestroy()
        {
            AnalyticsServiceInstance service = _service;
            if (service != null)
            {
                _service = null;
                service.Dispose();
            }
        }
    }
}
