// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using Unity.Services.Analytics.Internal;

namespace Unity.Services.Analytics.Editor
{
    internal sealed class DebugPanelController : IDisposable
    {
        private IBufferDebug _bufferDebug;

        public event Action<string, int> EventObserved;

        public bool IsServiceInitialized => AnalyticsService.CurrentOrNull != null;

        public bool IsCollecting =>
            AnalyticsService.CurrentOrNull is AnalyticsServiceInstance instance && instance.IsCollecting;

        public int BufferedEventCount => _bufferDebug?.BufferedEventCount ?? 0;

        public int BufferedByteCount => _bufferDebug?.BufferedByteCount ?? 0;

        public void Attach()
        {
            Detach();
            if (AnalyticsService.CurrentOrNull is AnalyticsServiceInstance instance)
            {
                _bufferDebug = instance.BufferDebug;
                if (_bufferDebug != null)
                {
                    _bufferDebug.EventRecorded += HandleEventRecorded;
                }
            }
        }

        public void Detach()
        {
            if (_bufferDebug != null)
            {
                _bufferDebug.EventRecorded -= HandleEventRecorded;
                _bufferDebug = null;
            }
        }

        public void Dispose()
        {
            Detach();
        }

        private void HandleEventRecorded(string eventName, int totalCount)
        {
            EventObserved?.Invoke(eventName, totalCount);
        }
    }
}
