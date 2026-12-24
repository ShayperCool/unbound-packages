using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Unity.Services.Core
{
    public static class UnityServices
    {
        private static readonly Dictionary<string, IUnityServices> s_Services = new Dictionary<string, IUnityServices>(StringComparer.Ordinal);
        private static string s_ExternalUserId;

        internal static Func<string, IUnityServices> ServicesFactory;
        internal static TaskCompletionSource<object> EnableServicesInitialization;
        internal static event Action<string> ExternalUserIdChanged;

        public static IUnityServices Instance { get; set; }

        public static IReadOnlyDictionary<string, IUnityServices> Services => s_Services;

        public static ServicesInitializationState State => Instance?.State ?? ServicesInitializationState.Uninitialized;

        public static string ExternalUserId
        {
            get => s_ExternalUserId;
            set
            {
                s_ExternalUserId = value;
                ExternalUserIdChanged?.Invoke(value);
            }
        }

        public static event Action Initialized
        {
            add
            {
                if (Instance != null)
                {
                    Instance.Initialized += value;
                }
            }
            remove
            {
                if (Instance != null)
                {
                    Instance.Initialized -= value;
                }
            }
        }

        public static event Action<Exception> InitializeFailed
        {
            add
            {
                if (Instance != null)
                {
                    Instance.InitializeFailed += value;
                }
            }
            remove
            {
                if (Instance != null)
                {
                    Instance.InitializeFailed -= value;
                }
            }
        }

        public static Task InitializeAsync() => InitializeAsync(null);

        public static Task InitializeAsync(InitializationOptions options)
        {
            if (Instance == null)
            {
                return Task.FromException(new ServicesInitializationException("UnityServices.Instance is not initialized."));
            }

            return Instance.InitializeAsync(options);
        }

        public static IUnityServices CreateServices() => CreateServices(Guid.NewGuid().ToString());

        public static IUnityServices CreateServices(string servicesId)
        {
            if (string.IsNullOrEmpty(servicesId))
            {
                throw new ArgumentException("Services identifier cannot be null or empty.", nameof(servicesId));
            }

            if (s_Services.ContainsKey(servicesId))
            {
                throw new ServicesCreationException($"A services instance with identifier '{servicesId}' already exists.");
            }

            var factory = ServicesFactory;
            if (factory == null)
            {
                throw new ServicesCreationException("Services factory is not initialized.");
            }

            var instance = factory(servicesId);
            s_Services[servicesId] = instance;
            return instance;
        }

        internal static void ResetStaticState()
        {
            s_Services.Clear();
            s_ExternalUserId = null;
            ExternalUserIdChanged = null;
            Instance = null;
        }

        internal static void ClearCustomServices()
        {
            s_Services.Clear();
        }
    }
}
