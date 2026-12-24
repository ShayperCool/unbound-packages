// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using Unity.Services.Core;
using Unity.Services.Core.Configuration.Internal;
using Unity.Services.Core.Device.Internal;

namespace Unity.Services.Analytics.Internal
{
    internal sealed class IdentityManager
    {
        private const string AnalyticsUserIdOptionKey = "com.unity.services.core.analytics-user-id";
        private const string DefaultUserIdPrefsKey = "com.unbound.services.analytics.user_id";

        private readonly IExternalUserId _externalUserId;
        private readonly string _customUserId;
        private readonly string _defaultUserId;

        public IdentityManager(
            IProjectConfiguration projectConfiguration,
            IInstallationId installationId,
            IExternalUserId externalUserId,
            PlayerPrefsPersistence persistence)
        {
            _externalUserId = externalUserId;
            _customUserId = projectConfiguration?.GetString(AnalyticsUserIdOptionKey, null);
            _defaultUserId = ResolveOrCreateDefaultUserId(installationId, persistence);
        }

        public string GetAnalyticsUserId()
        {
            string externalId = _externalUserId != null ? _externalUserId.UserId : UnityServices.ExternalUserId;
            if (!string.IsNullOrEmpty(externalId))
            {
                return externalId;
            }

            if (!string.IsNullOrEmpty(_customUserId))
            {
                return _customUserId;
            }

            return _defaultUserId;
        }

        private static string ResolveOrCreateDefaultUserId(
            IInstallationId installationId,
            PlayerPrefsPersistence persistence)
        {
            string persisted = persistence?.GetString(DefaultUserIdPrefsKey, null);
            if (!string.IsNullOrEmpty(persisted))
            {
                return persisted;
            }

            string candidate = installationId?.GetOrCreateIdentifier();
            if (string.IsNullOrEmpty(candidate))
            {
                candidate = Guid.NewGuid().ToString("N");
            }

            persistence?.SetString(DefaultUserIdPrefsKey, candidate);
            persistence?.Save();
            return candidate;
        }
    }
}
