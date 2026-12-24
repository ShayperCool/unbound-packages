using System;
using Unity.Services.Core.Internal;
using UnityEngine.Scripting;

namespace Unity.Services.Authentication.Internal
{
    [RequireImplementors]
    public interface IAccessToken : IServiceComponent
    {
        string AccessToken { get; }
    }

    [RequireImplementors]
    public interface IAccessTokenObserver : IServiceComponent
    {
        event Action<string> AccessTokenChanged;
    }

    [RequireImplementors]
    public interface IEnvironmentId : IServiceComponent
    {
        string EnvironmentId { get; }
    }

    [RequireImplementors]
    public interface IPlayerId : IServiceComponent
    {
        string PlayerId { get; }
        event Action<string> PlayerIdChanged;
    }

    [RequireImplementors]
    public interface IPlayerNameComponent : IServiceComponent
    {
        string PlayerName { get; }
        event Action<string> PlayerNameChanged;
    }
}

namespace Unity.Services.Authentication.Server.Internal
{
    using Unity.Services.Authentication.Internal;

    [RequireImplementors]
    public interface IServerAccessToken : IAccessToken, IAccessTokenObserver
    {
    }

    [RequireImplementors]
    public interface IServerEnvironmentId : IEnvironmentId
    {
    }
}
