// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;

namespace Unity.Services.Analytics.Internal
{
    internal interface IBufferDebug
    {
        int BufferedEventCount { get; }
        int BufferedByteCount { get; }
        event Action<string, int> EventRecorded;
    }
}
