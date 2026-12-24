using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Core.Internal;

namespace Unity.Services.Core.Scheduler.Internal
{
    public interface IActionScheduler : IServiceComponent
    {
        long ScheduleAction(Action action, double delaySeconds = 0);
        void CancelAction(long actionId);
    }
}

namespace Unity.Services.Core.Telemetry.Internal
{
    public interface IDiagnostics
    {
        void SendDiagnostic(string name, string message, IDictionary<string, string> tags = null);
    }

    public interface IDiagnosticsFactory : IServiceComponent
    {
        IReadOnlyDictionary<string, string> CommonTags { get; }
        IDiagnostics Create(string packageName);
    }

    public interface IMetrics
    {
        void SendGaugeMetric(string name, double value = 0, IDictionary<string, string> tags = null);
        void SendHistogramMetric(string name, double time, IDictionary<string, string> tags = null);
        void SendSumMetric(string name, double value = 1, IDictionary<string, string> tags = null);
    }

    public interface IMetricsFactory : IServiceComponent
    {
        IReadOnlyDictionary<string, string> CommonTags { get; }
        IMetrics Create(string packageName);
    }
}

namespace Unity.Services.Core.Threading.Internal
{
    public interface IUnityThreadUtils : IServiceComponent
    {
        bool IsRunningOnUnityThread { get; }
        Task PostAsync(Action action);
        Task PostAsync(Action<object> action, object state);
        Task<T> PostAsync<T>(Func<T> action);
        Task<T> PostAsync<T>(Func<object, T> action, object state);
        void Send(Action action);
        void Send(Action<object> action, object state);
        T Send<T>(Func<T> action);
        T Send<T>(Func<object, T> action, object state);
    }
}
