using System.Threading.Tasks;
using UnityEditor;

namespace Unity.Services.Core.Editor
{
    public interface IAccessTokens
    {
        string GetGenesisToken();
        Task<string> GetServicesGatewayTokenAsync();
    }

    public class AccessTokens : IAccessTokens
    {
        public AccessTokens()
        {
        }

        public static string GetGenesisToken()
        {
            try
            {
                return CloudProjectSettings.accessToken ?? string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        string IAccessTokens.GetGenesisToken() => GetGenesisToken();

        public Task<string> GetServicesGatewayTokenAsync()
        {
            return Task.FromResult(string.Empty);
        }
    }
}
