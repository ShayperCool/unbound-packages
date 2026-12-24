// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using Unity.Services.Core.Analytics.Internal;

namespace Unity.Services.Analytics.Internal
{
    internal sealed class AnalyticsUserIdServiceComponent : IAnalyticsUserId
    {
        private readonly IdentityManager _identityManager;

        public AnalyticsUserIdServiceComponent(IdentityManager identityManager)
        {
            _identityManager = identityManager;
        }

        public string GetAnalyticsUserId()
        {
            return _identityManager != null ? _identityManager.GetAnalyticsUserId() : string.Empty;
        }
    }
}
