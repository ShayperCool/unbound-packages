using System;
using Unity.Services.Core.Internal;
using UnityEngine.Scripting;

namespace Unity.Services.Core.Configuration.Internal
{
    public interface ICloudProjectId : IServiceComponent
    {
        string GetCloudProjectId();
    }

    [RequireImplementors]
    public interface IExternalUserId : IServiceComponent
    {
        string UserId { get; }
        event Action<string> UserIdChanged;
    }

    public interface IProjectConfiguration : IServiceComponent
    {
        bool GetBool(string key, bool defaultValue = false);
        int GetInt(string key, int defaultValue = 0);
        float GetFloat(string key, float defaultValue = 0);
        string GetString(string key, string defaultValue = null);
    }
}
