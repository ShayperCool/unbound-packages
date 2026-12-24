// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using Unity.Services.Core;

namespace Unity.Services.Analytics
{
    public static class AnalyticsService
    {
        private static IAnalyticsService s_Instance;

        public static IAnalyticsService Instance
        {
            get
            {
                IAnalyticsService instance = s_Instance;
                if (instance == null)
                {
                    throw new ServicesInitializationException(
                        "The Analytics service has not been initialized. Please initialize Unity Services.");
                }

                return instance;
            }
        }

        internal static IAnalyticsService CurrentOrNull => s_Instance;

        internal static void SetInstance(IAnalyticsService instance)
        {
            s_Instance = instance;
        }

        internal static void ResetInstance()
        {
            s_Instance = null;
        }
    }
}
