using Unity.Services.Core.Internal;

namespace Unity.Services.Core.Device.Internal
{
    public interface IInstallationId : IServiceComponent
    {
        string GetOrCreateIdentifier();
    }
}

namespace Unity.Services.Core.Environments.Internal
{
    public interface IEnvironments : IServiceComponent
    {
        string Current { get; }
    }
}

namespace Unity.Services.Core.Networking.Internal
{
    internal struct HttpOptions
    {
        public int RequestTimeoutInSeconds;
        public int RedirectLimit;
    }
}
