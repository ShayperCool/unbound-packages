// Clean-room Unbound implementation of Unity.Purchasing enums, exceptions, and settings (MIT License)

using System;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;

[assembly: InternalsVisibleTo("Unity.Purchasing.Stores")]
[assembly: InternalsVisibleTo("Unity.Purchasing.Codeless")]
[assembly: InternalsVisibleTo("Unity.Purchasing.Apple")]
[assembly: InternalsVisibleTo("Unity.Purchasing.AppleStub")]
[assembly: InternalsVisibleTo("Unity.Purchasing.AppleMacos")]
[assembly: InternalsVisibleTo("Unity.Purchasing.AppleMacosStub")]
[assembly: InternalsVisibleTo("UnityEditor.Purchasing")]

namespace UnityEngine.Purchasing
{
    public enum AndroidStore
    {
        GooglePlay = 0,
        NotSpecified = 1,
    }

    public enum AndroidStoreMeta
    {
        AndroidStoreStart = 0,
    }

    public enum AppStore
    {
        NotSpecified = 0,
        GooglePlay = 1,
        MacAppStore = 2,
        AppleAppStore = 3,
        fake = 4,
        XboxStore = 5,
    }

    public enum AppStoreMeta
    {
        AndroidStoreStart = 1,
        AndroidStoreEnd = 1,
    }

    public enum AppleStorePromotionVisibility
    {
        AppStoreConnectDefault = 0,
        Default = 0,
        Visible = 1,
        Show = 1,
        Hidden = 2,
        Hide = 2,
    }

    public enum CheckoutCloseReason
    {
        Unknown = 0,
        UserDismissed = 1,
        DeepLinkReturned = 2,
        LauncherFailed = 3,
    }

    public enum CheckoutPresentationMode
    {
        ExternalBrowser = 0,
        WebView = 1,
    }

    public enum ConnectionState
    {
        Disconnected = 0,
        Connecting = 1,
        Connected = 2,
        Disconnecting = 3,
        Unavailable = 4,
    }

    public enum EntitlementStatus
    {
        Unknown = 0,
        NotEntitled = 1,
        EntitledUntilConsumed = 2,
        EntitledButNotFinished = 3,
        FullyEntitled = 4,
    }

    public enum FakeStoreUIMode
    {
        Default = 0,
        StandardUser = 1,
        DeveloperUser = 2,
    }

    public enum GoogleBillingConnectionState
    {
        Disconnected = 0,
        Connecting = 1,
        Connected = 2,
        Closed = 3,
    }

    [Obsolete("Use GooglePlayReplacementMode instead.")]
    public enum GooglePlayProrationMode
    {
        UnknownSubscriptionUpgradeDowngradePolicy = 0,
        ImmediateWithTimeProration = 1,
        ImmediateAndChargeProratedPrice = 2,
        ImmediateWithoutProration = 3,
        ImmediateAndChargeFullPrice = 5,
        Deferred = 6,
    }

    public enum GooglePlayReplacementMode
    {
        UnknownReplacementMode = 0,
        WithTimeProration = 1,
        ChargeProratedPrice = 2,
        WithoutProration = 3,
        ChargeFullPrice = 5,
        Deferred = 6,
    }

    [Obsolete("This API is deprecated. Please upgrade to the new APIs introduced in IAP v5. For more information, visit the IAP manual: https://docs.unity.com/ugs/en-us/manual/iap/manual/upgrade-to-iap-v5", false)]
    public enum InitializationFailureReason
    {
        PurchasingUnavailable = 0,
        NoProductsAvailable = 1,
        AppNotKnown = 2,
    }

    public enum OwnershipType
    {
        Undefined = -1,
        Purchased = 0,
        FamilyShared = 1,
    }

    public enum PayoutType
    {
        Other = 0,
        Currency = 1,
        Item = 2,
        Resource = 3,
    }

    public enum ProductFetchFailureReason
    {
        ProviderUnavailable = 0,
        ProductsUnavailable = 1,
        Unknown = 2,
        UserNotAuthenticated = 3,
    }

    public enum ProductType
    {
        Consumable = 0,
        NonConsumable = 1,
        Subscription = 2,
        Unknown = 3,
    }

    public enum PurchaseEligibilityFailureReason
    {
        RequestFailed = 0,
        CatalogUnavailable = 1,
        ListingNotFound = 2,
        InvalidPurchaseLimit = 3,
    }

    public enum PurchaseFailureReason
    {
        PurchasingUnavailable = 0,
        ExistingPurchasePending = 1,
        ProductUnavailable = 2,
        SignatureInvalid = 3,
        UserCancelled = 4,
        PaymentDeclined = 5,
        DuplicateTransaction = 6,
        ValidationFailure = 7,
        StoreNotConnected = 8,
        PurchaseMissing = 9,
        Unknown = 10,
        UserNotAuthenticated = 11,
        NotSupported = 12,
        OrderCancelled = 13,
        OrderStateChanged = 14,
        PurchaseLimitReached = 15,
        ProductTypeNotSupported = 16,
    }

    public enum PurchaseLimitPeriod
    {
        Hour = 0,
        Day = 1,
        Month = 2,
    }

    [Obsolete("This API is deprecated. Please upgrade to the new APIs introduced in IAP v5. For more information, visit the IAP manual: https://docs.unity.com/ugs/en-us/manual/iap/manual/upgrade-to-iap-v5", false)]
    public enum PurchaseProcessingResult
    {
        Complete = 0,
        Pending = 1,
    }

    public enum PurchasesFetchFailureReason
    {
        PurchasingUnavailable = 0,
        StoreNotConnected = 1,
        Unknown = 2,
        NotSupported = 3,
        UserNotAuthenticated = 4,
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
        Unknown = 29,
    }

    public enum SubscriptionPeriodUnit
    {
        Day = 0,
        Week = 1,
        Month = 2,
        Year = 3,
        NotAvailable = 4,
    }

    public enum TranslationLocale
    {
        af_ZA = 0,
        sq_SQ = 1,
        am_ET = 2,
        ar_AE = 3,
        hy_AM = 4,
        az_AZ = 5,
        bn_BD = 6,
        eu_ES = 7,
        be_BY = 8,
        bg_BG = 9,
        my_MM = 10,
        ca_CA = 11,
        zh_HK = 12,
        zh_CN = 13,
        zh_TW = 14,
        hr_HR = 15,
        cs_CZ = 16,
        da_DK = 17,
        nl_NL = 18,
        en_AU = 19,
        en_CA = 20,
        en_US = 21,
        en_GB = 22,
        en_IN = 23,
        en_SG = 24,
        en_ZA = 25,
        et_EE = 26,
        fil_FIL = 27,
        fi_FI = 28,
        fr_CA = 29,
        fr_FR = 30,
        gl_ES = 31,
        ka_GE = 32,
        de_DE = 33,
        el_GR = 34,
        gu_IN = 35,
        iw_IL = 36,
        hi_IN = 37,
        hu_HU = 38,
        is_IS = 39,
        id_ID = 40,
        it_IT = 41,
        ja_JP = 42,
        kn_IN = 43,
        kk_KZ = 44,
        km_KH = 45,
        ko_KR = 46,
        ky_KG = 47,
        lo_LA = 48,
        lv_LV = 49,
        lt_LT = 50,
        mk_MK = 51,
        ms_MY = 52,
        ms_MS = 53,
        ml_IN = 54,
        mr_IN = 55,
        mn_MN = 56,
        ne_NP = 57,
        no_NO = 58,
        fa_FA = 59,
        fa_AE = 60,
        fa_AF = 61,
        fa_IR = 62,
        pl_PL = 63,
        pt_BR = 64,
        pt_PT = 65,
        pa_IN = 66,
        ro_RO = 67,
        rm_CH = 68,
        ru_RU = 69,
        sr_RS = 70,
        si_LK = 71,
        sk_SK = 72,
        sl_SI = 73,
        es_419 = 74,
        es_ES = 75,
        es_MX = 76,
        es_US = 77,
        sw_KE = 78,
        sv_SE = 79,
        ta_IN = 80,
        te_IN = 81,
        th_TH = 82,
        tr_TR = 83,
        uk_UA = 84,
        ur_UZ = 85,
        vi_VN = 86,
        zu_ZA = 87,
    }

    public static class LocaleExtensions
    {
        private static readonly string[] s_Labels;

        static LocaleExtensions()
        {
            var values = (TranslationLocale[])Enum.GetValues(typeof(TranslationLocale));
            s_Labels = new string[values.Length];
            for (int i = 0; i < values.Length; i++)
            {
                string name = values[i].ToString();
                bool apple = values[i].SupportedOnApple();
                bool google = values[i].SupportedOnGoogle();
                if (apple && google) s_Labels[i] = name + " (Google, Apple)";
                else if (google) s_Labels[i] = name + " (Google)";
                else if (apple) s_Labels[i] = name + " (Apple)";
                else s_Labels[i] = name;
            }
        }

        public static string[] GetLabelsWithSupportedPlatforms()
        {
            return s_Labels;
        }

        public static bool SupportedOnApple(this TranslationLocale locale)
        {
            switch (locale)
            {
                case TranslationLocale.ar_AE:
                case TranslationLocale.ca_CA:
                case TranslationLocale.zh_CN:
                case TranslationLocale.zh_TW:
                case TranslationLocale.hr_HR:
                case TranslationLocale.cs_CZ:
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
                case TranslationLocale.iw_IL:
                case TranslationLocale.hi_IN:
                case TranslationLocale.hu_HU:
                case TranslationLocale.id_ID:
                case TranslationLocale.it_IT:
                case TranslationLocale.ja_JP:
                case TranslationLocale.ko_KR:
                case TranslationLocale.ms_MY:
                case TranslationLocale.no_NO:
                case TranslationLocale.pl_PL:
                case TranslationLocale.pt_BR:
                case TranslationLocale.pt_PT:
                case TranslationLocale.ro_RO:
                case TranslationLocale.ru_RU:
                case TranslationLocale.sk_SK:
                case TranslationLocale.es_ES:
                case TranslationLocale.es_MX:
                case TranslationLocale.sv_SE:
                case TranslationLocale.th_TH:
                case TranslationLocale.tr_TR:
                case TranslationLocale.uk_UA:
                case TranslationLocale.vi_VN:
                    return true;
                default:
                    return false;
            }
        }

        public static bool SupportedOnGoogle(this TranslationLocale locale)
        {
            return true;
        }
    }

    public class AppleAppStore
    {
        public const string Name = "AppleAppStore";
        public AppleAppStore() { }
    }

    public class GooglePlay
    {
        public const string Name = "GooglePlay";
        public GooglePlay() { }
    }

    public class MacAppStore
    {
        public const string Name = "MacAppStore";
        public MacAppStore() { }
    }

    public class PaymentProvider
    {
        public const string Name = "PaymentProvider";
        public PaymentProvider() { }
    }

    public class XboxStore
    {
        public const string Name = "XboxStore";
        public XboxStore() { }
    }

    [Serializable]
    public class GoogleIapSettings
    {
        public string publicKey;
        public GoogleIapSettings() { }
    }

    [Serializable]
    internal class IapSettings
    {
        public GoogleIapSettings google = new GoogleIapSettings();
    }

    [Serializable]
    public class UnifiedReceipt
    {
        public string Payload;
        public string Store;
        public string TransactionID;
        public UnifiedReceipt() { }
    }

    [Serializable]
    public abstract class IapException : Exception
    {
        protected IapException() { }
        protected IapException(string message) : base(message) { }
        protected IapException(string message, Exception innerException) : base(message, innerException) { }
        protected IapException(SerializationInfo info, StreamingContext context) : base(info, context) { }
    }

    [Serializable]
    internal class DependencyInjectionException : IapException
    {
        public DependencyInjectionException() { }
        public DependencyInjectionException(string message) : base(message) { }
        protected DependencyInjectionException(SerializationInfo info, StreamingContext context) : base(info, context) { }
    }

    [Serializable]
    public class InvalidCartException : IapException
    {
        public InvalidCartException() { }
        public InvalidCartException(string message) : base(message) { }
        protected InvalidCartException(SerializationInfo info, StreamingContext context) : base(info, context) { }
    }

    [Serializable]
    public class InvalidCartItemException : IapException
    {
        public InvalidCartItemException() { }
        public InvalidCartItemException(string message) : base(message) { }
        protected InvalidCartItemException(SerializationInfo info, StreamingContext context) : base(info, context) { }
    }

    [Serializable]
    public class ReceiptParserException : IapException
    {
        public ReceiptParserException() { }
        public ReceiptParserException(string message) : base(message) { }
        protected ReceiptParserException(SerializationInfo info, StreamingContext context) : base(info, context) { }
    }

    [Serializable]
    public class InvalidProductTypeException : ReceiptParserException
    {
        public InvalidProductTypeException() { }
        public InvalidProductTypeException(string message) : base(message) { }
        protected InvalidProductTypeException(SerializationInfo info, StreamingContext context) : base(info, context) { }
    }

    [Serializable]
    public class NullProductIdException : ReceiptParserException
    {
        public NullProductIdException() { }
        public NullProductIdException(string message) : base(message) { }
        protected NullProductIdException(SerializationInfo info, StreamingContext context) : base(info, context) { }
    }

    [Serializable]
    public class NullReceiptException : ReceiptParserException
    {
        public NullReceiptException() { }
        public NullReceiptException(string message) : base(message) { }
        protected NullReceiptException(SerializationInfo info, StreamingContext context) : base(info, context) { }
    }

    [Serializable]
    public class StoreSubscriptionInfoNotSupportedException : ReceiptParserException
    {
        public StoreSubscriptionInfoNotSupportedException(string message) : base(message) { }
        protected StoreSubscriptionInfoNotSupportedException(SerializationInfo info, StreamingContext context) : base(info, context) { }
    }

    [Serializable]
    public class RestrictedTokensNotAvailable : IapException
    {
        public RestrictedTokensNotAvailable() { }
        public RestrictedTokensNotAvailable(string message) : base(message) { }
        protected RestrictedTokensNotAvailable(SerializationInfo info, StreamingContext context) : base(info, context) { }
    }

    public class ServiceCreationException : IapException
    {
        internal ServiceCreationException(string message) : base(message) { }
        protected ServiceCreationException(SerializationInfo info, StreamingContext context) : base(info, context) { }
    }

    public class StoreException : Exception
    {
        public StoreException() { }
        public StoreException(string message) : base(message) { }
        public StoreException(string message, Exception innerException) : base(message, innerException) { }
    }

    public sealed class PurchaseChoiceFailedException : Exception
    {
        public PurchaseOption Choice { get; }

        public PurchaseChoiceFailedException(PurchaseOption choice, Exception innerException)
            : base("Purchase choice failed.", innerException)
        {
            Choice = choice;
        }
    }

    internal class GooglePlayStoreExtendedPurchaseService
    {
        [Serializable]
        internal class GoogleReceiptPayload
        {
            public string json;
            public string signature;
        }
    }
}

namespace UnityEngine.Purchasing.Models
{
    public enum GoogleBillingResponseCode
    {
        ServiceTimeout = -3,
        FeatureNotSupported = -2,
        ServiceDisconnected = -1,
        Ok = 0,
        UserCanceled = 1,
        ServiceUnavailable = 2,
        BillingUnavailable = 3,
        ItemUnavailable = 4,
        DeveloperError = 5,
        FatalError = 6,
        ItemAlreadyOwned = 7,
        ItemNotOwned = 8,
        NetworkError = 12,
    }
}
