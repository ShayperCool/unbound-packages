using System;
using System.Threading.Tasks;

namespace Unity.Services.Core
{
    public interface IUnityServices
    {
        ServicesInitializationState State { get; }
        event Action Initialized;
        event Action<Exception> InitializeFailed;

        string GetIdentifier() => null;

        Task InitializeAsync(InitializationOptions options = null);

        T GetService<T>();
    }
}
