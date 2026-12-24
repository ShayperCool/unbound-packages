using System;
using Unity.Services.Core.Environments;
using Unity.Services.Core.Internal;
using UnityEngine;

namespace Unity.Services.Core.Components
{
    [AddComponentMenu("Services/Services Initialization")]
    public class ServicesInitialization : ServicesBehaviour
    {
        [Header("Automation")]
        [SerializeField]
        [Tooltip("This will attempt to initialize the services in Start().")]
        public bool InitializeOnStart;

        [SerializeField]
        [Visibility("InitializeOnStart", true)]
        [Tooltip("Use this to set a custom environment in the initialization options. Defaults to the environment defined in the project settings or production.")]
        public bool UseCustomEnvironment;

        [SerializeField]
        [Visibility("UseCustomEnvironment", true)]
        [Tooltip("Choose the environment name to pass in the initialization options. You can configure environments in the unity dashboard.")]
        public string EnvironmentName = "production";

        [Header("Events")]
        [SerializeField]
        public ServicesInitializationEvents Events = new ServicesInitializationEvents();

        private Action<Exception> _onFailedCallback;

        protected override void OnServicesReady()
        {
            if (Services == null)
            {
                return;
            }

            _onFailedCallback = HandleInitializeFailed;
            Services.InitializeFailed += _onFailedCallback;

            if (InitializeOnStart && Services.State == ServicesInitializationState.Uninitialized)
            {
                var options = new InitializationOptions();
                if (UseCustomEnvironment && !string.IsNullOrEmpty(EnvironmentName))
                {
                    options.SetEnvironmentName(EnvironmentName);
                }

                StartInitializationAsync(options);
            }
        }

        private async void StartInitializationAsync(InitializationOptions options)
        {
            try
            {
                await Services.InitializeAsync(options);
            }
            catch (Exception)
            {
                // InitializeFailed event has already notified listeners.
            }
        }

        private void HandleInitializeFailed(Exception ex)
        {
            if (IsComponentDestroyed)
            {
                return;
            }

            Events?.InitializeFailed?.Invoke(ex);
        }

        protected override void OnServicesInitialized()
        {
            Events?.Initialized?.Invoke();
        }

        protected override void Cleanup()
        {
            if (Services != null && _onFailedCallback != null)
            {
                Services.InitializeFailed -= _onFailedCallback;
                _onFailedCallback = null;
            }
        }
    }
}
