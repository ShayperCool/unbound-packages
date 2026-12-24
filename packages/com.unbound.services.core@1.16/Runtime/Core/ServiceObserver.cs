using System;

namespace Unity.Services.Core
{
    public class ServiceObserver<T> : IDisposable
    {
        private IUnityServices _registry;
        private Action _onInitializedHandler;
        private bool _disposed;

        public T Service { get; private set; }
        public event Action<T> Initialized;

        public ServiceObserver()
            : this(UnityServices.Instance)
        {
        }

        public ServiceObserver(IUnityServices registry)
        {
            if (registry == null)
            {
                throw new ArgumentNullException(nameof(registry));
            }

            _registry = registry;
            if (registry.State == ServicesInitializationState.Initialized)
            {
                Service = registry.GetService<T>();
            }
            else
            {
                _onInitializedHandler = OnServicesInitialized;
                _registry.Initialized += _onInitializedHandler;
            }
        }

        private void OnServicesInitialized()
        {
            if (_disposed || _registry == null)
            {
                return;
            }

            if (_onInitializedHandler != null)
            {
                _registry.Initialized -= _onInitializedHandler;
                _onInitializedHandler = null;
            }

            Service = _registry.GetService<T>();
            Initialized?.Invoke(Service);
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            if (_registry != null && _onInitializedHandler != null)
            {
                _registry.Initialized -= _onInitializedHandler;
            }

            _onInitializedHandler = null;
            _registry = null;
            Initialized = null;
        }
    }
}
