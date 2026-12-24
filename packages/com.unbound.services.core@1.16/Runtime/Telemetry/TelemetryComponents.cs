using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Unity.Services.Core.Telemetry.Internal
{
    internal sealed class DisabledDiagnostics : IDiagnostics
    {
        public static readonly DisabledDiagnostics Shared = new DisabledDiagnostics();

        public void SendDiagnostic(string name, string message, IDictionary<string, string> tags = null)
        {
            // Offline-safe no-op sink: never throws and performs zero allocations.
        }
    }

    internal sealed class DisabledDiagnosticsFactory : IDiagnosticsFactory
    {
        private static readonly IReadOnlyDictionary<string, string> s_EmptyTags =
            new ReadOnlyDictionary<string, string>(new Dictionary<string, string>(0));

        public IReadOnlyDictionary<string, string> CommonTags => s_EmptyTags;

        public IDiagnostics Create(string packageName) => DisabledDiagnostics.Shared;
    }

    internal sealed class DisabledMetrics : IMetrics
    {
        public static readonly DisabledMetrics Shared = new DisabledMetrics();

        public void SendGaugeMetric(string name, double value = 0, IDictionary<string, string> tags = null)
        {
        }

        public void SendHistogramMetric(string name, double time, IDictionary<string, string> tags = null)
        {
        }

        public void SendSumMetric(string name, double value = 1, IDictionary<string, string> tags = null)
        {
        }
    }

    internal sealed class DisabledMetricsFactory : IMetricsFactory
    {
        private static readonly IReadOnlyDictionary<string, string> s_EmptyTags =
            new ReadOnlyDictionary<string, string>(new Dictionary<string, string>(0));

        public IReadOnlyDictionary<string, string> CommonTags => s_EmptyTags;

        public IMetrics Create(string packageName) => DisabledMetrics.Shared;
    }
}
