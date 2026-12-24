// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;

namespace Unity.Services.Analytics
{
    public interface IAnalyticsService
    {
        string PrivacyUrl { get; }

        string SessionID { get; }

        string GetAnalyticsUserID();

#if ENABLE_UNITY_CONSENT
        [Obsolete("Use the EndUserConsent.SetConsentState(...) method to start data collection by granting consent for AnalyticsIntent.")]
#endif
        void StartDataCollection();

#if ENABLE_UNITY_CONSENT
        [Obsolete("Use the EndUserConsent.SetConsentState(...) method to stop data collection by denying consent for AnalyticsIntent.")]
#endif
        void StopDataCollection();

        void RequestDataDeletion();

        void RecordEvent(string eventName);

        void RecordEvent(Event e);

        void Flush();

        long ConvertCurrencyToMinorUnits(string currencyCode, double value);
    }
}
