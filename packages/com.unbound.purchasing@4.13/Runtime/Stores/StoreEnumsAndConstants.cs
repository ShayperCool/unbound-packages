// Clean-room Unbound implementation of UnityEngine.Purchasing.Stores enums, constants, metadata, and exceptions (MIT License)

using System;
using System.Collections.Generic;
using UnityEngine.Purchasing.Extension;

namespace UnityEngine.Purchasing
{
    public enum AppStore
    {
        NotSpecified = 0,
        GooglePlay = 1,
        AmazonAppStore = 2,
        UDP = 3,
        MacAppStore = 4,
        AppleAppStore = 5,
        WinRT = 6,
        fake = 7,
    }

    public enum AppStoreMeta
    {
        AndroidStoreStart = 1,
        AndroidStoreEnd = 3,
    }

    public enum AndroidStore
    {
        GooglePlay = 0,
        AmazonAppStore = 1,
        UDP = 2,
        NotSpecified = 3,
    }

    public enum AndroidStoreMeta
    {
        AndroidStoreStart = 0,
        AndroidStoreEnd = 2,
    }

    public enum AppleStorePromotionVisibility
    {
        Default = 0,
        Hide = 1,
        Show = 2,
    }

    public enum FakeStoreUIMode
    {
        Default = 0,
        StandardUser = 1,
        DeveloperUser = 2,
    }

    [Obsolete("Use GooglePlayReplacementMode instead.", false)]
    public enum GooglePlayProrationMode
    {
        UnknownSubscriptionUpgradeDowngradePolicy = 0,
        ImmediateWithTimeProration = 1,
        ImmediateAndChargeProratedPrice = 2,
        ImmediateWithoutProration = 3,
        Deferred = 4,
        ImmediateAndChargeFullPrice = 5,
    }

    public enum GooglePlayReplacementMode
    {
        UnknownReplacementMode = 0,
        WithTimeProration = 1,
        ChargeProratedPrice = 2,
        WithoutProration = 3,
        Deferred = 4,
        ChargeFullPrice = 5,
    }

    public enum Result
    {
        True = 0,
        False = 1,
        Unsupported = 2,
    }

    public enum StoreSpecificPurchaseErrorCode
    {
        SKErrorUnknown = 0,
        SKErrorClientInvalid = 1,
        SKErrorPaymentCancelled = 2,
        SKErrorPaymentInvalid = 3,
        SKErrorPaymentNotAllowed = 4,
        SKErrorStoreProductNotAvailable = 5,
        SKErrorCloudServicePermissionDenied = 6,
        SKErrorCloudServiceNetworkConnectionFailed = 7,
        SKErrorCloudServiceRevoked = 8,
        BILLING_RESPONSE_RESULT_OK = 9,
        BILLING_RESPONSE_RESULT_USER_CANCELED = 10,
        BILLING_RESPONSE_RESULT_SERVICE_UNAVAILABLE = 11,
        BILLING_RESPONSE_RESULT_BILLING_UNAVAILABLE = 12,
        BILLING_RESPONSE_RESULT_ITEM_UNAVAILABLE = 13,
        BILLING_RESPONSE_RESULT_DEVELOPER_ERROR = 14,
        BILLING_RESPONSE_RESULT_ERROR = 15,
        BILLING_RESPONSE_RESULT_ITEM_ALREADY_OWNED = 16,
        BILLING_RESPONSE_RESULT_ITEM_NOT_OWNED = 17,
        IABHELPER_ERROR_BASE = 18,
        IABHELPER_REMOTE_EXCEPTION = 19,
        IABHELPER_BAD_RESPONSE = 20,
        IABHELPER_VERIFICATION_FAILED = 21,
        IABHELPER_SEND_INTENT_FAILED = 22,
        IABHELPER_USER_CANCELLED = 23,
        IABHELPER_UNKNOWN_PURCHASE_RESPONSE = 24,
        IABHELPER_MISSING_TOKEN = 25,
        IABHELPER_UNKNOWN_ERROR = 26,
        IABHELPER_SUBSCRIPTIONS_NOT_AVAILABLE = 27,
        IABHELPER_INVALID_CONSUMPTION = 28,
        Amazon_ALREADY_PURCHASED = 29,
        Amazon_FAILED = 30,
        Amazon_INVALID_SKU = 31,
        Amazon_NOT_SUPPORTED = 32,
        Unknown = 33,
    }

    public enum SubscriptionPeriodUnit
    {
        Day = 0,
        Month = 1,
        Week = 2,
        Year = 3,
        NotAvailable = 4,
    }

    public enum TranslationLocale
    {
        zh_TW = 0,
        cs_CZ = 1,
        da_DK = 2,
        nl_NL = 3,
        en_US = 4,
        fr_FR = 5,
        fi_FI = 6,
        de_DE = 7,
        iw_IL = 8,
        hi_IN = 9,
        it_IT = 10,
        ja_JP = 11,
        ko_KR = 12,
        no_NO = 13,
        pl_PL = 14,
        pt_PT = 15,
        ru_RU = 16,
        es_ES = 17,
        sv_SE = 18,
        zh_CN = 19,
        en_AU = 20,
        en_CA = 21,
        en_GB = 22,
        fr_CA = 23,
        el_GR = 24,
        id_ID = 25,
        ms_MY = 26,
        pt_BR = 27,
        es_MX = 28,
        th_TH = 29,
        tr_TR = 30,
        vi_VN = 31,
    }

    public static class LocaleExtensions
    {
        private static readonly string[] s_Labels = BuildLabels();

        private static string[] BuildLabels()
        {
            var values = (TranslationLocale[])Enum.GetValues(typeof(TranslationLocale));
            var labels = new string[values.Length];
            for (int i = 0; i < values.Length; i++)
            {
                TranslationLocale loc = values[i];
                bool apple = SupportedOnApple(loc);
                bool google = SupportedOnGoogle(loc);
                string suffix = apple && google ? " (Apple, Google)" : apple ? " (Apple)" : google ? " (Google)" : string.Empty;
                labels[i] = loc + suffix;
            }
            return labels;
        }

        public static string[] GetLabelsWithSupportedPlatforms()
        {
            return (string[])s_Labels.Clone();
        }

        public static bool SupportedOnApple(this TranslationLocale locale)
        {
            switch (locale)
            {
                case TranslationLocale.zh_TW:
                case TranslationLocale.zh_CN:
                case TranslationLocale.da_DK:
                case TranslationLocale.nl_NL:
                case TranslationLocale.en_AU:
                case TranslationLocale.en_CA:
                case TranslationLocale.en_GB:
                case TranslationLocale.en_US:
                case TranslationLocale.fi_FI:
                case TranslationLocale.fr_CA:
                case TranslationLocale.fr_FR:
                case TranslationLocale.de_DE:
                case TranslationLocale.el_GR:
                case TranslationLocale.id_ID:
                case TranslationLocale.it_IT:
                case TranslationLocale.ja_JP:
                case TranslationLocale.ko_KR:
                case TranslationLocale.ms_MY:
                case TranslationLocale.no_NO:
                case TranslationLocale.pt_BR:
                case TranslationLocale.pt_PT:
                case TranslationLocale.ru_RU:
                case TranslationLocale.es_MX:
                case TranslationLocale.es_ES:
                case TranslationLocale.sv_SE:
                case TranslationLocale.th_TH:
                case TranslationLocale.tr_TR:
                case TranslationLocale.vi_VN:
                    return true;
                default:
                    return false;
            }
        }

        public static bool SupportedOnGoogle(this TranslationLocale locale)
        {
            switch (locale)
            {
                case TranslationLocale.zh_TW:
                case TranslationLocale.cs_CZ:
                case TranslationLocale.da_DK:
                case TranslationLocale.nl_NL:
                case TranslationLocale.en_US:
                case TranslationLocale.en_GB:
                case TranslationLocale.fr_FR:
                case TranslationLocale.fi_FI:
                case TranslationLocale.de_DE:
                case TranslationLocale.iw_IL:
                case TranslationLocale.hi_IN:
                case TranslationLocale.it_IT:
                case TranslationLocale.ja_JP:
                case TranslationLocale.ko_KR:
                case TranslationLocale.no_NO:
                case TranslationLocale.pl_PL:
                case TranslationLocale.pt_PT:
                case TranslationLocale.pt_BR:
                case TranslationLocale.ru_RU:
                case TranslationLocale.es_ES:
                case TranslationLocale.sv_SE:
                case TranslationLocale.tr_TR:
                    return true;
                default:
                    return false;
            }
        }
    }

    public class GooglePlay
    {
        public const string Name = "GooglePlay";
        public GooglePlay() { }
    }

    public class AppleAppStore
    {
        public const string Name = "AppleAppStore";
        public AppleAppStore() { }
    }

    public class MacAppStore
    {
        public const string Name = "MacAppStore";
        public MacAppStore() { }
    }

    public class AmazonApps
    {
        public const string Name = "AmazonApps";
        public AmazonApps() { }
    }

    public class WindowsStore
    {
        public const string Name = "WinRT";
        public WindowsStore() { }
    }

    [Obsolete("UDP support is deprecated.", false)]
    public class UDP
    {
        public static string Name => "UDP";
        public UDP() { }
    }

    public class AppleProductMetadata : ProductMetadata
    {
        public bool isFamilyShareable { get; }

        internal AppleProductMetadata(ProductMetadata baseProductMetadata, string isFamilyShareable)
            : base(baseProductMetadata)
        {
            this.isFamilyShareable = string.Equals(isFamilyShareable, "true", StringComparison.OrdinalIgnoreCase);
        }

        internal AppleProductMetadata(string priceString, string title, string description, string currencyCode, decimal localizedPrice, bool isFamilyShareable)
            : base(priceString, title, description, currencyCode, localizedPrice)
        {
            this.isFamilyShareable = isFamilyShareable;
        }
    }

    public class GoogleProductMetadata : ProductMetadata
    {
        public string originalJson { get; internal set; }
        public string subscriptionPeriod { get; internal set; }
        public string freeTrialPeriod { get; internal set; }
        public string introductoryPrice { get; internal set; }
        public string introductoryPricePeriod { get; internal set; }
        public int introductoryPriceCycles { get; internal set; }

        internal GoogleProductMetadata(
            string priceString,
            string title,
            string description,
            string currencyCode,
            decimal localizedPrice)
            : base(priceString, title, description, currencyCode, localizedPrice)
        {
        }
    }

    public static class GetAppleProductMetadataExtension
    {
        public static AppleProductMetadata GetAppleProductMetadata(this ProductMetadata productMetadata)
        {
            return productMetadata as AppleProductMetadata;
        }
    }

    public static class GetGoogleProductMetadataExtension
    {
        public static GoogleProductMetadata GetGoogleProductMetadata(this ProductMetadata productMetadata)
        {
            return productMetadata as GoogleProductMetadata;
        }
    }

    public static class StoreCallbackExtensionMethods
    {
        public static Product FindProductById(this IStoreCallback storeCallback, string sku)
        {
            if (storeCallback == null || storeCallback.products == null || string.IsNullOrEmpty(sku))
                return null;
            return storeCallback.products.WithStoreSpecificID(sku) ?? storeCallback.products.WithID(sku);
        }
    }

    public class ReceiptParserException : Exception
    {
        public ReceiptParserException() { }
        public ReceiptParserException(string message) : base(message) { }
    }

    public class InvalidProductTypeException : ReceiptParserException
    {
        public InvalidProductTypeException() { }
    }

    public class NullProductIdException : ReceiptParserException
    {
        public NullProductIdException() { }
    }

    public class NullReceiptException : ReceiptParserException
    {
        public NullReceiptException() { }
    }

    public class StoreSubscriptionInfoNotSupportedException : ReceiptParserException
    {
        public StoreSubscriptionInfoNotSupportedException(string message) : base(message) { }
    }
}
