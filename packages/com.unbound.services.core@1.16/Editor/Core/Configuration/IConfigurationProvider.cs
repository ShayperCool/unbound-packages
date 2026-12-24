using UnityEditor.Build;

namespace Unity.Services.Core.Configuration.Editor
{
    public interface IConfigurationProvider : IOrderedCallback
    {
        void OnBuildingConfiguration(ConfigurationBuilder builder);
    }
}
