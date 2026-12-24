// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System.Collections.Generic;
using Unity.Services.Core.Analytics.Internal;

namespace Unity.Services.Analytics.Internal
{
    internal sealed class StandardEventServiceComponent : IAnalyticsStandardEventComponent
    {
        private readonly AnalyticsServiceInstance _service;

        public StandardEventServiceComponent(AnalyticsServiceInstance service)
        {
            _service = service;
        }

        public void Record(
            string eventName,
            IDictionary<string, object> eventParameters,
            int eventVersion,
            string packageName)
        {
            _service?.RecordCoreStandardEvent(eventName, eventParameters, eventVersion, packageName);
        }
    }
}
