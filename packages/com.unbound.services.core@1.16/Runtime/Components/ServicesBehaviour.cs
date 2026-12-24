using System;
using Unity.Services.Core.Internal;
using UnityEngine;

namespace Unity.Services.Core.Components
{
    public abstract class ServicesBehaviour : MonoBehaviour
    {
        [SerializeField]
        [Visibility("ShowAdvancedFeatures", true)]
        [Tooltip("Use this to setup a custom services registry. All services in a registry are unique.")]
        public bool UseCustomServices;

        [SerializeField]
        [Visibility("ShowAdvancedFeatures", true)]
        [Tooltip("Unique local identifier for the custom set of services. Used as the key in the registries dictionary.")]
        public string ServicesIdentifier;

        [SerializeField]
        [HideInInspector]
        internal bool ShowAdvancedFeatures;

        private Action _onInitializedCallback;
        private bool _destroyed;

        internal bool IsComponentDestroyed => _destroyed || this == null;

        public IUnityServices Services { get; private set; }

        private void Start()
        {
            if (!UseCustomServices)
            {
                Services = UnityServices.Instance;
            }
            else if (!string.IsNullOrEmpty(ServicesIdentifier))
            {
                if (UnityServices.Services.TryGetValue(ServicesIdentifier, out var existing))
                {
                    Services = existing;
                }
                else
                {
                    Services = UnityServices.CreateServices(ServicesIdentifier);
                }
            }
            else
            {
                Services = UnityServices.CreateServices();
            }

            OnServicesReady();

            if (Services != null)
            {
                if (Services.State == ServicesInitializationState.Initialized)
                {
                    OnServicesInitialized();
                }
                else
                {
                    _onInitializedCallback = HandleServicesInitialized;
                    Services.Initialized += _onInitializedCallback;
                }
            }
        }

        private void HandleServicesInitialized()
        {
            if (IsComponentDestroyed)
            {
                return;
            }

            if (Services != null && _onInitializedCallback != null)
            {
                Services.Initialized -= _onInitializedCallback;
                _onInitializedCallback = null;
            }

            OnServicesInitialized();
        }

        private void OnDestroy()
        {
            _destroyed = true;
            if (Services != null && _onInitializedCallback != null)
            {
                Services.Initialized -= _onInitializedCallback;
                _onInitializedCallback = null;
            }

            Cleanup();
        }

        protected abstract void OnServicesReady();
        protected abstract void OnServicesInitialized();
        protected abstract void Cleanup();
    }
}
