using System;
using System.Collections.Generic;

namespace Unity.Services.Core.Editor
{
    [Serializable]
    internal class DefaultCdnEndpointConfiguration
    {
    }

    [Serializable]
    internal class ServiceFlagEndpointConfiguration
    {
    }

    [Serializable]
    internal class EditorGameServiceAnalyticData
    {
        public string action;
        public string component;
        public string package;
    }

    [Serializable]
    internal class PackageConfig
    {
        public string Name;
        public string Version;
        public List<string> InitializerNames;
    }

    [Serializable]
    internal class TokenExchangeRequest
    {
        public string Token;
    }

    [Serializable]
    internal class TokenExchangeRequestError
    {
        public int Status;
        public string Title;
        public string RequestId;
        public string Detail;
    }

    [Serializable]
    internal class TokenExchangeResponse
    {
        public string Token;
    }
}

namespace Unity.Services.Core.Editor.UserRoleRequest
{
    [Serializable]
    internal class Role
    {
    }

    [Serializable]
    internal class User
    {
        public string Id;
        public string GenesisId;
        public string Email;
        public string Name;
        public Role[] Roles;
    }
}
