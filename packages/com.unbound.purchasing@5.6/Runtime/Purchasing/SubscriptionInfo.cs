// Clean-room Unbound implementation of SubscriptionInfo & SubscriptionInfoHelper (MIT License)

using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine.Purchasing.MiniJSON;
using UnityEngine.Purchasing.Security;

namespace UnityEngine.Purchasing
{
    public class TimeSpanUnits
    {
        public double days;
        public int months;
        public int years;

        public TimeSpanUnits(double d, int m, int y)
        {
            days = d;
            months = m;
            years = y;
        }
    }

    public class SubscriptionInfo
    {
        private readonly Result m_IsSubscribed;
        private readonly Result m_IsExpired;
        private readonly Result m_IsCancelled;
        private readonly Result m_IsFreeTrial;
        private readonly Result m_IsAutoRenewing;
        private readonly Result m_IsIntroductoryPricePeriod;
        private readonly string m_ProductId;
        private readonly DateTime m_PurchaseDate;
        private readonly DateTime m_ExpireDate;
        private readonly DateTime m_CancelDate;
        private readonly TimeSpan m_FreeTrialPeriod;
        private readonly string m_FreeTrialPeriodString;
        private readonly TimeSpan m_SubscriptionPeriod;
        private readonly string m_IntroductoryPrice;
        private readonly TimeSpan m_IntroductoryPricePeriod;
        private readonly long m_IntroductoryPriceCycles;
        private readonly string m_SkuDetails;
        private readonly string m_SubscriptionInfoJson;

        public SubscriptionInfo(string productId)
        {
            m_ProductId = productId ?? string.Empty;
            m_IsSubscribed = Result.True;
            m_IsExpired = Result.False;
            m_IsCancelled = Result.Unsupported;
            m_IsFreeTrial = Result.Unsupported;
            m_IsAutoRenewing = Result.Unsupported;
            m_IsIntroductoryPricePeriod = Result.Unsupported;
            m_PurchaseDate = DateTime.UtcNow;
            m_ExpireDate = DateTime.MaxValue;
            m_CancelDate = DateTime.MinValue;
            m_FreeTrialPeriod = TimeSpan.Zero;
            m_FreeTrialPeriodString = string.Empty;
            m_SubscriptionPeriod = TimeSpan.Zero;
            m_IntroductoryPrice = string.Empty;
            m_IntroductoryPricePeriod = TimeSpan.Zero;
            m_IntroductoryPriceCycles = 0;
            m_SkuDetails = string.Empty;
            m_SubscriptionInfoJson = string.Empty;
        }

        public SubscriptionInfo(
            string skuDetails,
            bool isAutoRenewing,
            DateTime purchaseDate,
            bool isFreeTrial,
            bool hasIntroductoryPriceTrial,
            bool purchaseHistorySupported,
            string updateMetadata)
        {
            m_SkuDetails = skuDetails ?? string.Empty;
            m_PurchaseDate = purchaseDate;
            m_CancelDate = DateTime.MinValue;

            var dict = MiniJson.JsonDecode(m_SkuDetails) as Dictionary<string, object>;
            if (dict == null)
                throw new ReceiptParserException("Invalid Google Play SKU details JSON.");

            string type = dict.GetString("type", string.Empty);
            if (!string.IsNullOrEmpty(type) && !string.Equals(type, "subs", StringComparison.OrdinalIgnoreCase))
                throw new InvalidProductTypeException("Product is not a subscription.");

            m_ProductId = dict.GetString("productId", string.Empty);
            string subPeriodStr = dict.GetString("subscriptionPeriod", string.Empty);
            m_FreeTrialPeriodString = dict.GetString("freeTrialPeriod", string.Empty);
            m_IntroductoryPrice = dict.GetString("introductoryPrice", string.Empty);
            string introPeriodStr = dict.GetString("introductoryPricePeriod", string.Empty);
            m_IntroductoryPriceCycles = dict.GetLong("introductoryPriceCycles");

            TimeSpanUnits subUnits = ParseIso8601Period(subPeriodStr);
            TimeSpanUnits trialUnits = ParseIso8601Period(m_FreeTrialPeriodString);
            TimeSpanUnits introUnits = ParseIso8601Period(introPeriodStr);

            DateTime now = DateTime.UtcNow;
            DateTime trialEnd = AddUnits(purchaseDate, trialUnits);
            m_SubscriptionPeriod = AddUnits(purchaseDate, subUnits) - purchaseDate;
            m_IntroductoryPricePeriod = AddUnits(purchaseDate, introUnits) - purchaseDate;

            if (isFreeTrial && !string.IsNullOrEmpty(m_FreeTrialPeriodString))
            {
                m_FreeTrialPeriod = trialEnd - purchaseDate;
            }
            else
            {
                m_FreeTrialPeriod = TimeSpan.Zero;
            }

            // Compute next expiration date advancing by subscription period if auto-renewing
            DateTime expire = purchaseDate;
            if (isFreeTrial && m_FreeTrialPeriod > TimeSpan.Zero)
            {
                expire = trialEnd;
            }
            else if (hasIntroductoryPriceTrial && m_IntroductoryPriceCycles > 0 && m_IntroductoryPricePeriod > TimeSpan.Zero)
            {
                for (long c = 0; c < m_IntroductoryPriceCycles; c++)
                    expire = AddUnits(expire, introUnits);
            }
            else
            {
                expire = AddUnits(purchaseDate, subUnits);
            }

            if (isAutoRenewing && m_SubscriptionPeriod > TimeSpan.Zero)
            {
                int guard = 0;
                while (expire <= now && guard++ < 1000)
                    expire = AddUnits(expire, subUnits);
            }

            m_ExpireDate = expire;
            bool expired = m_ExpireDate <= now;
            m_IsExpired = expired ? Result.True : Result.False;
            m_IsSubscribed = expired ? Result.False : Result.True;
            m_IsAutoRenewing = isAutoRenewing ? Result.True : Result.False;
            m_IsCancelled = (!isAutoRenewing && !expired) ? Result.True : Result.False;

            if (isFreeTrial && m_FreeTrialPeriod > TimeSpan.Zero && now < trialEnd)
                m_IsFreeTrial = Result.True;
            else
                m_IsFreeTrial = Result.False;

            if (hasIntroductoryPriceTrial && m_IntroductoryPriceCycles > 0 && m_IntroductoryPricePeriod > TimeSpan.Zero)
            {
                DateTime introStart = isFreeTrial ? trialEnd : purchaseDate;
                DateTime introEnd = introStart;
                for (long c = 0; c < m_IntroductoryPriceCycles; c++)
                    introEnd = AddUnits(introEnd, introUnits);
                m_IsIntroductoryPricePeriod = (now >= introStart && now < introEnd) ? Result.True : Result.False;
            }
            else
            {
                m_IsIntroductoryPricePeriod = Result.False;
            }

            m_SubscriptionInfoJson = m_SkuDetails;
        }

        public SubscriptionInfo(AppleInAppPurchaseReceipt r, string introJson)
        {
            if (r == null)
                throw new NullReceiptException("Apple in-app purchase receipt is null.");

            m_ProductId = r.productID ?? string.Empty;
            m_PurchaseDate = r.purchaseDate;
            m_ExpireDate = r.subscriptionExpirationDate;
            m_CancelDate = r.cancellationDate;
            m_FreeTrialPeriodString = string.Empty;
            m_FreeTrialPeriod = TimeSpan.Zero;
            m_SubscriptionPeriod = m_ExpireDate > m_PurchaseDate ? (m_ExpireDate - m_PurchaseDate) : TimeSpan.Zero;
            m_IntroductoryPrice = string.Empty;
            m_IntroductoryPricePeriod = TimeSpan.Zero;
            m_IntroductoryPriceCycles = 0;
            m_SkuDetails = introJson ?? string.Empty;
            m_SubscriptionInfoJson = introJson ?? string.Empty;

            if (!string.IsNullOrEmpty(introJson) && MiniJson.JsonDecode(introJson) is Dictionary<string, object> introDic)
            {
                m_IntroductoryPrice = introDic.GetString("introductoryPrice", string.Empty);
                m_IntroductoryPriceCycles = introDic.GetLong("introductoryPriceNumberOfPeriods");
            }

            DateTime now = DateTime.UtcNow;
            bool cancelled = m_CancelDate > DateTime.MinValue && m_CancelDate.Year > 1970;
            bool expired = m_ExpireDate <= now;
            m_IsCancelled = cancelled ? Result.True : Result.False;
            m_IsExpired = (expired || cancelled) ? Result.True : Result.False;
            m_IsSubscribed = (!expired && !cancelled) ? Result.True : Result.False;
            m_IsAutoRenewing = (!expired && !cancelled) ? Result.True : Result.False;
            m_IsFreeTrial = r.isFreeTrial == 1 ? Result.True : Result.False;
            m_IsIntroductoryPricePeriod = r.isIntroductoryPricePeriod == 1 ? Result.True : Result.False;
        }

        private static TimeSpanUnits ParseIso8601Period(string iso)
        {
            if (string.IsNullOrEmpty(iso) || iso[0] != 'P')
                return new TimeSpanUnits(0, 0, 0);

            double days = 0;
            int months = 0;
            int years = 0;
            int num = 0;
            bool inTime = false;
            for (int i = 1; i < iso.Length; i++)
            {
                char c = iso[i];
                if (c == 'T')
                {
                    inTime = true;
                    continue;
                }
                if (c >= '0' && c <= '9')
                {
                    num = num * 10 + (c - '0');
                }
                else
                {
                    if (!inTime)
                    {
                        switch (c)
                        {
                            case 'Y': years += num; break;
                            case 'M': months += num; break;
                            case 'W': days += num * 7.0; break;
                            case 'D': days += num; break;
                        }
                    }
                    else
                    {
                        switch (c)
                        {
                            case 'H': days += num / 24.0; break;
                            case 'M': days += num / (24.0 * 60.0); break;
                            case 'S': days += num / (24.0 * 3600.0); break;
                        }
                    }
                    num = 0;
                }
            }
            return new TimeSpanUnits(days, months, years);
        }

        private static DateTime AddUnits(DateTime dt, TimeSpanUnits u)
        {
            DateTime res = dt;
            if (u.years != 0) res = res.AddYears(u.years);
            if (u.months != 0) res = res.AddMonths(u.months);
            if (u.days != 0) res = res.AddDays(u.days);
            return res;
        }

        // Steady-state zero-allocation getters (PascalCase + camelCase pairs)
        public string GetProductId() => m_ProductId;
        public string getProductId() => m_ProductId;

        public DateTime GetPurchaseDate() => m_PurchaseDate;
        public DateTime getPurchaseDate() => m_PurchaseDate;

        public DateTime GetExpireDate() => m_ExpireDate;
        public DateTime getExpireDate() => m_ExpireDate;

        public DateTime GetCancelDate() => m_CancelDate;
        public DateTime getCancelDate() => m_CancelDate;

        public Result IsSubscribed() => m_IsSubscribed;
        public Result isSubscribed() => m_IsSubscribed;

        public Result IsExpired() => m_IsExpired;
        public Result isExpired() => m_IsExpired;

        public Result IsCancelled() => m_IsCancelled;
        public Result isCancelled() => m_IsCancelled;

        public Result IsFreeTrial() => m_IsFreeTrial;
        public Result isFreeTrial() => m_IsFreeTrial;

        public Result IsAutoRenewing() => m_IsAutoRenewing;
        public Result isAutoRenewing() => m_IsAutoRenewing;

        public Result IsIntroductoryPricePeriod() => m_IsIntroductoryPricePeriod;
        public Result isIntroductoryPricePeriod() => m_IsIntroductoryPricePeriod;

        public TimeSpan GetRemainingTime() => m_ExpireDate - DateTime.UtcNow;
        public TimeSpan getRemainingTime() => m_ExpireDate - DateTime.UtcNow;

        public TimeSpan GetFreeTrialPeriod() => m_FreeTrialPeriod;
        public TimeSpan getFreeTrialPeriod() => m_FreeTrialPeriod;

        public string GetFreeTrialPeriodString() => m_FreeTrialPeriodString;
        public string getFreeTrialPeriodString() => m_FreeTrialPeriodString;

        public TimeSpan GetSubscriptionPeriod() => m_SubscriptionPeriod;
        public TimeSpan getSubscriptionPeriod() => m_SubscriptionPeriod;

        public string GetIntroductoryPrice() => m_IntroductoryPrice;
        public string getIntroductoryPrice() => m_IntroductoryPrice;

        public TimeSpan GetIntroductoryPricePeriod() => m_IntroductoryPricePeriod;
        public TimeSpan getIntroductoryPricePeriod() => m_IntroductoryPricePeriod;

        public long GetIntroductoryPricePeriodCycles() => m_IntroductoryPriceCycles;
        public long getIntroductoryPricePeriodCycles() => m_IntroductoryPriceCycles;

        public string GetSkuDetails() => m_SkuDetails;
        public string getSkuDetails() => m_SkuDetails;

        public string GetSubscriptionInfoJsonString() => m_SubscriptionInfoJson;
        public string getSubscriptionInfoJsonString() => m_SubscriptionInfoJson;
    }

    public class SubscriptionInfoHelper
    {
        private readonly string m_Receipt;
        private readonly string m_ProductId;
        private readonly string m_IntroJson;

        public SubscriptionInfoHelper(Product product, string introJson)
        {
            if (product == null)
                throw new NullReceiptException("Product is null.");
            m_Receipt = product.receipt;
            m_ProductId = product.definition != null ? product.definition.storeSpecificId : null;
            m_IntroJson = introJson;
        }

        public SubscriptionInfoHelper(string receipt, string id, string introJson)
        {
            m_Receipt = receipt;
            m_ProductId = id;
            m_IntroJson = introJson;
        }

        public SubscriptionInfo GetSubscriptionInfo()
        {
            if (string.IsNullOrEmpty(m_Receipt))
                throw new NullReceiptException("Receipt is null or empty.");
            if (string.IsNullOrEmpty(m_ProductId))
                throw new NullProductIdException("Product ID is null or empty.");

            var wrapper = MiniJson.JsonDecode(m_Receipt) as Dictionary<string, object>;
            if (wrapper == null)
                throw new ReceiptParserException("Invalid unified receipt JSON.");

            string store = wrapper.GetString("Store", string.Empty);
            string payload = wrapper.GetString("Payload", string.Empty);

            if (string.Equals(store, GooglePlay.Name, StringComparison.Ordinal))
            {
                return ParseGooglePlaySubscription(payload);
            }

            if (string.Equals(store, AppleAppStore.Name, StringComparison.Ordinal) ||
                string.Equals(store, MacAppStore.Name, StringComparison.Ordinal))
            {
                return ParseAppleSubscription(payload);
            }

            throw new StoreSubscriptionInfoNotSupportedException($"Store '{store}' does not support SubscriptionManager.");
        }

        private SubscriptionInfo ParseGooglePlaySubscription(string payload)
        {
            var payloadDict = MiniJson.JsonDecode(payload) as Dictionary<string, object>;
            if (payloadDict == null)
                throw new ReceiptParserException("Invalid Google Play subscription payload.");

            string json = payloadDict.GetString("json", string.Empty);
            string skuDetails = payloadDict.GetString("skuDetails", string.Empty);
            bool isHistorySupported = payloadDict.GetBool("isPurchaseHistorySupported");

            var purchaseDict = MiniJson.JsonDecode(json) as Dictionary<string, object>;
            if (purchaseDict == null)
                throw new ReceiptParserException("Invalid Google Play purchase JSON.");

            bool autoRenewing = purchaseDict.GetBool("autoRenewing");
            long purchaseTimeMs = purchaseDict.GetLong("purchaseTime");
            DateTime purchaseDate = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMilliseconds(purchaseTimeMs);

            if (string.IsNullOrEmpty(skuDetails))
                return new SubscriptionInfo(m_ProductId);

            return new SubscriptionInfo(skuDetails, autoRenewing, purchaseDate, false, false, isHistorySupported, null);
        }

        private SubscriptionInfo ParseAppleSubscription(string payload)
        {
#if (UNITY_ANDROID || UNITY_IOS || UNITY_TVOS || UNITY_VISIONOS || UNITY_STANDALONE_OSX) && !UNITY_EDITOR
            byte[] receiptBytes;
            try
            {
                receiptBytes = Convert.FromBase64String(payload);
            }
            catch
            {
                throw new ReceiptParserException("Invalid base64 Apple receipt.");
            }

            var parser = new AppleReceiptParser();
            AppleReceipt receipt = parser.Parse(receiptBytes);
            if (receipt?.inAppPurchaseReceipts != null)
            {
                AppleInAppPurchaseReceipt latest = null;
                for (int i = 0; i < receipt.inAppPurchaseReceipts.Length; i++)
                {
                    var r = receipt.inAppPurchaseReceipts[i];
                    if (string.Equals(r.productID, m_ProductId, StringComparison.Ordinal))
                    {
                        if (latest == null || r.purchaseDate > latest.purchaseDate)
                            latest = r;
                    }
                }
                if (latest != null)
                    return new SubscriptionInfo(latest, m_IntroJson);
            }
            throw new ReceiptParserException($"No Apple subscription receipt found for product '{m_ProductId}'.");
#else
            throw new StoreSubscriptionInfoNotSupportedException("Apple receipt parsing is only supported on Apple/mobile player targets.");
#endif
        }
    }
}
