// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System.Collections.Generic;

namespace Unity.Services.Analytics.Internal
{
    internal interface IBuffer
    {
        int Length { get; }
        int EventCount { get; }
        void PushEvent(Event evt, string sessionId, string userId, long timestampUnixMs);
        void PushParameterlessEvent(string eventName, string sessionId, string userId, long timestampUnixMs);
        void PushStandardEvent(
            string eventName,
            IDictionary<string, object> eventParameters,
            int eventVersion,
            string packageName,
            string sessionId,
            string userId,
            long timestampUnixMs);
        int DrainTo(ref byte[] destination);
        void ClearBuffer();
    }
}
