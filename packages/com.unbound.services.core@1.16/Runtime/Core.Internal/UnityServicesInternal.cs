using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Unity.Services.Core.Internal
{
    internal sealed class UnityServicesInternal : IUnityServices
    {
        private readonly CoreRegistry _registry;
        private readonly string _identifier;
        private Task _initializationTask;

        public ServicesInitializationState State { get; private set; } = ServicesInitializationState.Uninitialized;

        public event Action Initialized;
        public event Action<Exception> InitializeFailed;

        internal CoreRegistry Registry => _registry;

        internal UnityServicesInternal(CoreRegistry registry)
        {
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
            _identifier = registry.InstanceId;
        }

        public string GetIdentifier() => _identifier;

        public T GetService<T>() => _registry.GetService<T>();

        public async Task InitializeAsync(InitializationOptions options = null)
        {
            if (State == ServicesInitializationState.Uninitialized)
            {
                var gate = UnityServices.EnableServicesInitialization;
                if (Application.isPlaying && gate != null && !gate.Task.IsCompleted)
                {
                    await gate.Task;
                }
            }

            Task inflight = null;
            if (State == ServicesInitializationState.Uninitialized)
            {
                if (string.IsNullOrEmpty(Application.cloudProjectId))
                {
                    var unlinkedEx = new ServicesInitializationException(
                        "Cannot initialize services because Application.cloudProjectId is empty. Link the project to a Cloud Project ID.",
                        new AggregateException(new InvalidOperationException("Project is not linked to a Cloud Project ID.")));
                    InvokeInitializeFailedSafe(unlinkedEx);
                    throw unlinkedEx;
                }

                var tcs = new TaskCompletionSource<object>();
                inflight = tcs.Task;
                _initializationTask = inflight;
                State = ServicesInitializationState.Initializing;

                var optionsSnapshot = options != null ? new InitializationOptions(options) : new InitializationOptions();
                _ = RunInitializationAsync(optionsSnapshot, tcs);
            }
            else if (State == ServicesInitializationState.Initializing)
            {
                inflight = _initializationTask;
            }

            if (inflight != null)
            {
                try
                {
                    await inflight;
                }
                catch (Exception ex)
                {
                    InvokeInitializeFailedSafe(ex);
                    throw;
                }
            }

            InvokeInitializedSafe();
        }

        private async Task RunInitializationAsync(InitializationOptions options, TaskCompletionSource<object> completion)
        {
            try
            {
                _registry.ResetComponentsAndServices();
                _registry.InitializationOptions = options;

                var plan = CorePackageRegistry.Instance.BuildInitializationPlan();
                _registry.MarkOptionalMissingSlots(plan.UnprovidedOptionalSlots);

                bool isCustomInstance = _identifier != null;
                var packages = plan.OrderedPackages;
                for (int i = 0; i < packages.Length; i++)
                {
                    var pkg = packages[i];
                    if (isCustomInstance)
                    {
                        if (pkg is IInitializablePackageV2 pkgV2)
                        {
                            await pkgV2.InitializeInstanceAsync(_registry);
                        }
                    }
                    else
                    {
                        await pkg.Initialize(_registry);
                    }
                }

                _initializationTask = null;
                State = ServicesInitializationState.Initialized;
                completion.TrySetResult(null);
            }
            catch (Exception ex)
            {
                _registry.ResetComponentsAndServices();
                _initializationTask = null;
                State = ServicesInitializationState.Uninitialized;

                var wrapped = ex is ServicesInitializationException
                    ? ex
                    : new ServicesInitializationException(ex.Message, ex);
                completion.TrySetException(wrapped);
            }
        }

        private void InvokeInitializedSafe()
        {
            var handlers = Initialized;
            if (handlers == null)
            {
                return;
            }

            var list = handlers.GetInvocationList();
            for (int i = 0; i < list.Length; i++)
            {
                try
                {
                    ((Action)list[i]).Invoke();
                }
                catch (Exception ex)
                {
                    Debug.LogError(ex);
                }
            }
        }

        private void InvokeInitializeFailedSafe(Exception error)
        {
            var handlers = InitializeFailed;
            if (handlers == null)
            {
                return;
            }

            var list = handlers.GetInvocationList();
            for (int i = 0; i < list.Length; i++)
            {
                try
                {
                    ((Action<Exception>)list[i]).Invoke(error);
                }
                catch (Exception ex)
                {
                    Debug.LogError(ex);
                }
            }
        }
    }
}
