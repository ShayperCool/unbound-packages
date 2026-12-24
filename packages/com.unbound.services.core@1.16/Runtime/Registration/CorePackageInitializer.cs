using System.Threading.Tasks;
using Unity.Services.Core.Configuration;
using Unity.Services.Core.Configuration.Internal;
using Unity.Services.Core.Device;
using Unity.Services.Core.Device.Internal;
using Unity.Services.Core.Environments;
using Unity.Services.Core.Environments.Internal;
using Unity.Services.Core.Internal;
using Unity.Services.Core.Scheduler.Internal;
using Unity.Services.Core.Telemetry.Internal;
using Unity.Services.Core.Threading.Internal;
using UnityEngine;

namespace Unity.Services.Core.Registration
{
    internal sealed class CorePackageInitializer : IInitializablePackageV2
    {
        private static readonly InstallationId s_SharedInstallationId = new InstallationId();
        private static readonly CloudProjectId s_SharedCloudProjectId = new CloudProjectId();
        private static readonly ExternalUserId s_SharedExternalUserId = new ExternalUserId();
        private static readonly UnityThreadUtilsInternal s_SharedThreadUtils = new UnityThreadUtilsInternal();
        private static readonly DisabledDiagnosticsFactory s_SharedDiagnosticsFactory = new DisabledDiagnosticsFactory();
        private static readonly DisabledMetricsFactory s_SharedMetricsFactory = new DisabledMetricsFactory();
        private static ActionScheduler s_SharedScheduler;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSubsystemRegistration()
        {
            s_SharedScheduler = null;
            s_SharedInstallationId.ResetCache();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void Register()
        {
            var initializer = new CorePackageInitializer();
            initializer.Register(CorePackageRegistry.Instance);
        }

        public void Register(CorePackageRegistry registry)
        {
            if (registry == null)
            {
                return;
            }

            registry.Register(this)
                .ProvidesComponent<IInstallationId>()
                .ProvidesComponent<ICloudProjectId>()
                .ProvidesComponent<IEnvironments>()
                .ProvidesComponent<IProjectConfiguration>()
                .ProvidesComponent<IExternalUserId>()
                .ProvidesComponent<IActionScheduler>()
                .ProvidesComponent<IUnityThreadUtils>()
                .ProvidesComponent<IDiagnosticsFactory>()
                .ProvidesComponent<IMetricsFactory>();
        }

        public Task Initialize(CoreRegistry registry) => InitializeInstanceAsync(registry);

        public Task InitializeInstanceAsync(CoreRegistry registry)
        {
            var projectConfig = ProjectConfiguration.Create(registry.InitializationOptions);
            string envName = projectConfig.GetString(EnvironmentsOptionsExtensions.EnvironmentNameKey, "production");
            if (string.IsNullOrEmpty(envName))
            {
                envName = "production";
            }

            var environments = new Environments.Internal.Environments(envName);
            var scheduler = s_SharedScheduler ??= new ActionScheduler();
            scheduler.JoinPlayerLoopSystem();

            registry.RegisterServiceComponent<IInstallationId>(s_SharedInstallationId);
            registry.RegisterServiceComponent<ICloudProjectId>(s_SharedCloudProjectId);
            registry.RegisterServiceComponent<IProjectConfiguration>(projectConfig);
            registry.RegisterServiceComponent<IEnvironments>(environments);
            registry.RegisterServiceComponent<IExternalUserId>(s_SharedExternalUserId);
            registry.RegisterServiceComponent<IActionScheduler>(scheduler);
            registry.RegisterServiceComponent<IUnityThreadUtils>(s_SharedThreadUtils);
            registry.RegisterServiceComponent<IDiagnosticsFactory>(s_SharedDiagnosticsFactory);
            registry.RegisterServiceComponent<IMetricsFactory>(s_SharedMetricsFactory);

            return Task.CompletedTask;
        }
    }
}
