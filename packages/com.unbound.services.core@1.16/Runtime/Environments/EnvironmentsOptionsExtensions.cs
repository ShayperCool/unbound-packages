using System;

namespace Unity.Services.Core.Environments
{
    public static class EnvironmentsOptionsExtensions
    {
        internal const string EnvironmentNameKey = "com.unity.services.core.environment-name";

        public static InitializationOptions SetEnvironmentName(this InitializationOptions self, string environmentName)
        {
            if (self == null)
            {
                throw new ArgumentNullException(nameof(self));
            }
            if (string.IsNullOrEmpty(environmentName))
            {
                throw new ArgumentException("Environment name cannot be null or empty.", nameof(environmentName));
            }

            return self.SetOption(EnvironmentNameKey, environmentName);
        }
    }
}
