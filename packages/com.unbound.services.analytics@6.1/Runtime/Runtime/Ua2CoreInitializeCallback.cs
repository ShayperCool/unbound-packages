// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System.Threading.Tasks;
using Unity.Services.Analytics;
using Unity.Services.Analytics.Internal;
using Unity.Services.Core.Analytics.Internal;
using Unity.Services.Core.Configuration.Internal;
using Unity.Services.Core.Device.Internal;
using Unity.Services.Core.Environments.Internal;
using Unity.Services.Core.Internal;
using UnityEngine;

internal sealed class Ua2CoreInitializeCallback : IInitializablePackageV2
{
    private static AnalyticsServiceInstance s_DefaultInstance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        AnalyticsServiceInstance previous = s_DefaultInstance;
        s_DefaultInstance = null;
        AnalyticsService.ResetInstance();
        previous?.Dispose();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        CorePackageRegistry registry = CorePackageRegistry.Instance;
        if (registry == null)
        {
            return;
        }

        var initializer = new Ua2CoreInitializeCallback();
        initializer.Register(registry);
    }

    public void Register(CorePackageRegistry registry)
    {
        if (registry == null)
        {
            return;
        }

        registry.Register(this)
            .DependsOn<IProjectConfiguration>()
            .DependsOn<IInstallationId>()
            .DependsOn<ICloudProjectId>()
            .OptionallyDependsOn<IExternalUserId>()
            .OptionallyDependsOn<IEnvironments>()
            .ProvidesComponent<IAnalyticsUserId>()
            .ProvidesComponent<IAnalyticsStandardEventComponent>();
    }

    public Task Initialize(CoreRegistry registry)
    {
        return InitializeCore(registry, isDefaultInstance: true);
    }

    public Task InitializeInstanceAsync(CoreRegistry registry)
    {
        return InitializeCore(registry, isDefaultInstance: ReferenceEquals(registry, CoreRegistry.Instance));
    }

    private static Task InitializeCore(CoreRegistry registry, bool isDefaultInstance)
    {
        if (registry == null)
        {
            return Task.CompletedTask;
        }

        ICloudProjectId cloudProjectIdComponent = registry.GetServiceComponent<ICloudProjectId>();
        string cloudProjectId = cloudProjectIdComponent?.GetCloudProjectId();
        if (string.IsNullOrEmpty(cloudProjectId))
        {
            cloudProjectId = Application.cloudProjectId;
        }

        if (string.IsNullOrEmpty(cloudProjectId))
        {
            return Task.CompletedTask;
        }

        IProjectConfiguration projectConfiguration = registry.GetServiceComponent<IProjectConfiguration>();
        IInstallationId installationId = registry.GetServiceComponent<IInstallationId>();
        IExternalUserId externalUserId = registry.GetServiceComponent<IExternalUserId>();

        var instance = new AnalyticsServiceInstance(projectConfiguration, installationId, externalUserId);

        if (isDefaultInstance)
        {
            AnalyticsServiceInstance previous = s_DefaultInstance;
            s_DefaultInstance = instance;
            AnalyticsService.SetInstance(instance);
            previous?.Dispose();
        }

        registry.RegisterServiceComponent<IAnalyticsUserId>(new AnalyticsUserIdServiceComponent(instance.Identity));
        registry.RegisterServiceComponent<IAnalyticsStandardEventComponent>(new StandardEventServiceComponent(instance));

        return Task.CompletedTask;
    }
}
