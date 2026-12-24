// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using UnityEngine;

namespace Unity.Services.Analytics
{
    public class AdImpressionEvent : Event
    {
        private const string ParamAdCompletionStatus = "adCompletionStatus";
        private const string ParamAdEcpmUsd = "adEcpmUsd";
        private const string ParamAdHasClicked = "adHasClicked";
        private const string ParamAdImpressionId = "adImpressionID";
        private const string ParamAdLengthMs = "adLengthMs";
        private const string ParamAdMediaType = "adMediaType";
        private const string ParamAdProvider = "adProvider";
        private const string ParamAdSdkVersion = "adSdkVersion";
        private const string ParamAdSource = "adSource";
        private const string ParamAdStatusCallback = "adStatusCallback";
        private const string ParamAdStoreDestinationId = "adStoreDestinationID";
        private const string ParamAdTimeCloseButtonShownMs = "adTimeCloseButtonShownMs";
        private const string ParamAdTimeWatchedMs = "adTimeWatchedMs";
        private const string ParamPlacementId = "placementID";
        private const string ParamPlacementName = "placementName";
        private const string ParamPlacementType = "placementType";

        public AdImpressionEvent()
            : base("adImpression")
        {
        }

        public AdCompletionStatus AdCompletionStatus
        {
            set => SetParameter(ParamAdCompletionStatus, FormatCompletionStatus(value));
        }

        public double AdEcpmUsd
        {
            set => SetParameter(ParamAdEcpmUsd, value);
        }

        public bool AdHasClicked
        {
            set => SetParameter(ParamAdHasClicked, value);
        }

        public string AdImpressionId
        {
            set => SetParameter(ParamAdImpressionId, value);
        }

        public long AdLengthMs
        {
            set => SetParameter(ParamAdLengthMs, value);
        }

        public string AdMediaType
        {
            set => SetParameter(ParamAdMediaType, value);
        }

        public AdProvider AdProvider
        {
            set => SetParameter(ParamAdProvider, FormatProvider(value));
        }

        public string AdSdkVersion
        {
            set => SetParameter(ParamAdSdkVersion, value);
        }

        public string AdSource
        {
            set => SetParameter(ParamAdSource, value);
        }

        public string AdStatusCallback
        {
            set => SetParameter(ParamAdStatusCallback, value);
        }

        public string AdStoreDestinationId
        {
            set => SetParameter(ParamAdStoreDestinationId, value);
        }

        public long AdTimeCloseButtonShownMs
        {
            set => SetParameter(ParamAdTimeCloseButtonShownMs, value);
        }

        public long AdTimeWatchedMs
        {
            set => SetParameter(ParamAdTimeWatchedMs, value);
        }

        public string PlacementId
        {
            set => SetParameter(ParamPlacementId, value);
        }

        public string PlacementName
        {
            set => SetParameter(ParamPlacementName, value);
        }

        public AdPlacementType PlacementType
        {
            set => SetParameter(ParamPlacementType, FormatPlacementType(value));
        }

        public override void Validate()
        {
            base.Validate();

            if (!ParameterHasBeenSet(ParamPlacementId))
            {
                Debug.LogWarning("Required parameter 'PlacementId' was not set on AdImpressionEvent.");
            }

            if (!ParameterHasBeenSet(ParamPlacementName))
            {
                Debug.LogWarning("Required parameter 'PlacementName' was not set on AdImpressionEvent.");
            }
        }

        private static string FormatCompletionStatus(AdCompletionStatus status)
        {
            switch (status)
            {
                case AdCompletionStatus.Completed: return "Completed";
                case AdCompletionStatus.Partial: return "Partial";
                case AdCompletionStatus.Incomplete: return "Incomplete";
                default: return "Incomplete";
            }
        }

        private static string FormatPlacementType(AdPlacementType placementType)
        {
            switch (placementType)
            {
                case AdPlacementType.BANNER: return "BANNER";
                case AdPlacementType.REWARDED: return "REWARDED";
                case AdPlacementType.INTERSTITIAL: return "INTERSTITIAL";
                case AdPlacementType.OTHER: return "OTHER";
                default: return "OTHER";
            }
        }

        private static string FormatProvider(AdProvider provider)
        {
            switch (provider)
            {
                case AdProvider.AdColony: return "AdColony";
                case AdProvider.AdMob: return "AdMob";
                case AdProvider.Amazon: return "Amazon";
                case AdProvider.AppLovin: return "AppLovin";
                case AdProvider.ChartBoost: return "ChartBoost";
                case AdProvider.Facebook: return "Facebook";
                case AdProvider.Fyber: return "Fyber";
                case AdProvider.Hyprmx: return "Hyprmx";
                case AdProvider.Inmobi: return "Inmobi";
                case AdProvider.Maio: return "Maio";
                case AdProvider.Pangle: return "Pangle";
                case AdProvider.Tapjoy: return "Tapjoy";
                case AdProvider.UnityAds: return "UnityAds";
                case AdProvider.Vungle: return "Vungle";
                case AdProvider.IrnSource: return "IrnSource";
                case AdProvider.Other: return "Other";
                default: return "Other";
            }
        }
    }
}
