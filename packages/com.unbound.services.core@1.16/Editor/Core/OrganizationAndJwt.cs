using System;
using System.Runtime.Serialization;
using UnityEditor;

namespace Unity.Services.Core.Editor
{
    [Serializable]
    public class InvalidJwtException : Exception
    {
        public int ErrorCode { get; }
        public string Token { get; }

        internal InvalidJwtException(string message, int errorCode = 0, string token = null)
            : base(message)
        {
            ErrorCode = errorCode;
            Token = token;
        }

        protected InvalidJwtException(SerializationInfo info, StreamingContext context)
            : base(info, context)
        {
        }
    }
}

namespace Unity.Services.Core.Editor.OrganizationHandler
{
    public interface IOrganizationHandler
    {
        string Key { get; }
    }

    internal sealed class DefaultOrganizationHandler : IOrganizationHandler
    {
        public string Key
        {
            get
            {
                try
                {
                    return CloudProjectSettings.organizationKey ?? string.Empty;
                }
                catch
                {
                    return string.Empty;
                }
            }
        }
    }

    public static class OrganizationProvider
    {
        private static IOrganizationHandler s_Organization = new DefaultOrganizationHandler();

        public static IOrganizationHandler Organization
        {
            get => s_Organization ??= new DefaultOrganizationHandler();
            set => s_Organization = value;
        }
    }
}
