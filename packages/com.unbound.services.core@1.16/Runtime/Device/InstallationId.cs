using System;
using Unity.Services.Core.Device.Internal;
using UnityEngine;

namespace Unity.Services.Core.Device
{
    internal sealed class InstallationId : IInstallationId
    {
        private const string PrefsKey = "com.unbound.services.core.installation-id";
        private string _cachedIdentifier;

        internal void ResetCache()
        {
            _cachedIdentifier = null;
        }

        public string GetOrCreateIdentifier()
        {
            if (!string.IsNullOrEmpty(_cachedIdentifier))
            {
                return _cachedIdentifier;
            }

            try
            {
                string stored = PlayerPrefs.GetString(PrefsKey, null);
                if (!string.IsNullOrEmpty(stored))
                {
                    _cachedIdentifier = stored;
                    return _cachedIdentifier;
                }
            }
            catch (Exception)
            {
                // Fall back to in-memory generated GUID if PlayerPrefs is unavailable.
            }

            _cachedIdentifier = Guid.NewGuid().ToString("N");
            try
            {
                PlayerPrefs.SetString(PrefsKey, _cachedIdentifier);
                PlayerPrefs.Save();
            }
            catch (Exception)
            {
                // Non-fatal if persistence is unavailable in restricted environments.
            }

            return _cachedIdentifier;
        }
    }
}
