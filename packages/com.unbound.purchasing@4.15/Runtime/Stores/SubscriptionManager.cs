// Clean-room Unbound implementation of SubscriptionManager, SubscriptionInfo, and TimeSpanUnits (MIT License)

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
        private readonly TimeSpan m_RemainedTime;
        private readonly Result m_IsIntroductoryPricePeriod;
        private readonly string m_ProductId;
        private readonly DateTime m_PurchaseDate;
        private readonly DateTime m_SubscriptionExpireDate;
        private readonly DateTime m_SubscriptionCancelDate;
        private readonly string m_IntroductoryPrice;
        private readonly TimeSpan m_IntroductoryPricePeriod;
        private readonly long m_IntroductoryPriceCycles;
        private readonly TimeSpan m_FreeTrialPeriod;
        private readonly TimeSpan m_SubscriptionPeriod;
        private readonly string m_FreeTrialPeriodString;
        private readonly string m_SkuDetails;
        private readonly string m_SubscriptionInfoJsonString;

        public SubscriptionInfo(string productId)
        {
            m_ProductId = productId;
            m_IsSubscribed = Result.True;
            m_IsExpired = Result.False;
            m_IsCancelled = Result.Unsupported;
            m_IsFreeTrial = Result.Unsupported;
            m_IsAutoRenewing = Result.Unsupported;
            m_IsIntroductoryPricePeriod = Result.Unsupported;
            m_PurchaseDate = DateTime.MinValue;
            m_SubscriptionExpireDate = DateTime.MinValue;
            m_SubscriptionCancelDate = DateTime.MinValue;
            m_RemainedTime = TimeSpan.MaxValue;
            m_IntroductoryPrice = "not available";
            m_IntroductoryPricePeriod = TimeSpan.Zero;
            m_IntroductoryPriceCycles = 0L;
            m_FreeTrialPeriod = TimeSpan.Zero;
            m_SubscriptionPeriod = TimeSpan.Zero;
            m_FreeTrialPeriodString = string.Empty;
            m_SkuDetails = string.Empty;
            m_SubscriptionInfoJsonString = BuildInfoJson();
        }

        public SubscriptionInfo(AppleInAppPurchaseReceipt r, string intro_json)
        {
            if (r == null)
                throw new ArgumentNullException(nameof(r));

            m_ProductId = r.productID ?? string.Empty;
            m_PurchaseDate = r.purchaseDate;
            m_SubscriptionExpireDate = r.subscriptionExpirationDate;
            m_SubscriptionCancelDate = r.cancellationDate;
            m_SkuDetails = string.Empty;
            m_FreeTrialPeriodString = string.Empty;
            m_IntroductoryPrice = "not available";
            m_IntroductoryPricePeriod = TimeSpan.Zero;
            m_IntroductoryPriceCycles = 0L;
            m_FreeTrialPeriod = TimeSpan.Zero;
            m_SubscriptionPeriod = (r.subscriptionExpirationDate > r.purchaseDate)
                ? (r.subscriptionExpirationDate - r.purchaseDate)
                : TimeSpan.Zero;

            bool isAutoRenewable = r.productType == 3;
            bool isCancelled = r.cancellationDate != DateTime.MinValue && r.cancellationDate.Ticks > 0;
            DateTime now = DateTime.UtcNow;

            if (isAutoRenewable)
            {
                bool expired = r.subscriptionExpirationDate <= now;
                m_IsExpired = expired ? Result.True : Result.False;
                m_IsSubscribed = (!expired && !isCancelled) ? Result.True : Result.False;
                m_IsCancelled = isCancelled ? Result.True : Result.False;
                m_IsAutoRenewing = (!expired && !isCancelled) ? Result.True : Result.False;
                m_IsFreeTrial = r.isFreeTrial == 1 ? Result.True : Result.False;
                m_IsIntroductoryPricePeriod = r.isIntroductoryPricePeriod == 1 ? Result.True : Result.False;
                m_RemainedTime = !expired ? (r.subscriptionExpirationDate - now) : TimeSpan.Zero;
            }
            else
            {
                m_IsSubscribed = Result.Unsupported;
                m_IsExpired = Result.Unsupported;
                m_IsCancelled = isCancelled ? Result.True : Result.False;
                m_IsAutoRenewing = Result.Unsupported;
                m_IsFreeTrial = Result.Unsupported;
                m_IsIntroductoryPricePeriod = Result.Unsupported;
                m_RemainedTime = TimeSpan.Zero;
            }

            if (!string.IsNullOrEmpty(intro_json) &&
                MiniJson.JsonDecode(intro_json) is Dictionary<string, object> introDict)
            {
                m_IntroductoryPrice = introDict.GetString("introductoryPrice", m_IntroductoryPrice);
                long cycles = introDict.GetLong("introductoryPriceNumberOfPeriods");
                if (cycles > 0) m_IntroductoryPriceCycles = cycles;
                string subUnit = introDict.GetString("subscriptionNumberOfUnits", string.Empty);
                string subPeriodUnit = introDict.GetString("subscriptionPeriodUnit", string.Empty);
                if (int.TryParse(subUnit, NumberStyles.Integer, CultureInfo.InvariantCulture, out int units) && units > 0)
                {
                    m_SubscriptionPeriod = UnitsToTimeSpan(units, subPeriodUnit);
                }
            }

            m_SubscriptionInfoJsonString = BuildInfoJson();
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

            var skuDict = MiniJson.JsonDecode(skuDetails) as Dictionary<string, object>;
            if (skuDict == null)
                throw new InvalidProductTypeException();

            string typeStr = skuDict.GetString("type", string.Empty);
            if (!string.IsNullOrEmpty(typeStr) && !string.Equals(typeStr, "subs", StringComparison.OrdinalIgnoreCase))
                throw new InvalidProductTypeException();

            m_ProductId = skuDict.GetString("productId", string.Empty);
            string subPeriodStr = skuDict.GetString("subscriptionPeriod", string.Empty);
            string freeTrialStr = skuDict.GetString("freeTrialPeriod", string.Empty);
            string introPriceStr = skuDict.GetString("introductoryPrice", string.Empty);
            string introPeriodStr = skuDict.GetString("introductoryPricePeriod", string.Empty);
            long introCycles = skuDict.GetLong("introductoryPriceCycles");

            m_FreeTrialPeriodString = freeTrialStr;
            m_IntroductoryPrice = string.IsNullOrEmpty(introPriceStr) ? "not available" : introPriceStr;
            m_IntroductoryPriceCycles = introCycles;

            TimeSpanUnits subUnits = ParsePeriodUnits(subPeriodStr);
            TimeSpanUnits freeUnits = ParsePeriodUnits(freeTrialStr);
            TimeSpanUnits introUnits = ParsePeriodUnits(introPeriodStr);

            m_SubscriptionPeriod = ComputeTimeSpan(purchaseDate, subUnits);
            m_FreeTrialPeriod = ComputeTimeSpan(purchaseDate, freeUnits);
            m_IntroductoryPricePeriod = ComputeTimeSpan(purchaseDate, introUnits);

            DateTime cursor = purchaseDate;
            DateTime now = DateTime.UtcNow;

            Result freeTrialRes = Result.False;
            Result introRes = Result.False;

            if (isFreeTrial && (freeUnits.days > 0 || freeUnits.months > 0 || freeUnits.years > 0))
            {
                DateTime trialEnd = AdvanceDate(cursor, freeUnits);
                cursor = trialEnd;
                if (now < trialEnd)
                    freeTrialRes = Result.True;
            }

            if (hasIntroductoryPriceTrial && introCycles > 0 && (introUnits.days > 0 || introUnits.months > 0 || introUnits.years > 0))
            {
                DateTime introEnd = cursor;
                for (long c = 0; c < introCycles; c++)
                    introEnd = AdvanceDate(introEnd, introUnits);
                if (freeTrialRes == Result.False && now < introEnd)
                    introRes = Result.True;
                cursor = introEnd;
            }

            if (subUnits.days > 0 || subUnits.months > 0 || subUnits.years > 0)
            {
                if (cursor <= now)
                {
                    int guard = 0;
                    while (cursor <= now && guard < 10000)
                    {
                        cursor = AdvanceDate(cursor, subUnits);
                        guard++;
                    }
                }
            }

            m_SubscriptionExpireDate = cursor;
            m_SubscriptionCancelDate = isAutoRenewing ? DateTime.MinValue : cursor;
            m_IsSubscribed = Result.True;
            m_IsExpired = Result.False;
            m_IsCancelled = isAutoRenewing ? Result.False : Result.True;
            m_IsAutoRenewing = isAutoRenewing ? Result.True : Result.False;
            m_IsFreeTrial = freeTrialRes;
            m_IsIntroductoryPricePeriod = introRes;
            m_RemainedTime = cursor > now ? (cursor - now) : TimeSpan.Zero;
            m_SubscriptionInfoJsonString = BuildInfoJson();
        }

        public string getProductId() => m_ProductId;
        public DateTime getPurchaseDate() => m_PurchaseDate;
        public Result isSubscribed() => m_IsSubscribed;
        public Result isExpired() => m_IsExpired;
        public Result isCancelled() => m_IsCancelled;
        public Result isFreeTrial() => m_IsFreeTrial;
        public Result isAutoRenewing() => m_IsAutoRenewing;
        public DateTime getExpireDate() => m_SubscriptionExpireDate;
        public DateTime getCancelDate() => m_SubscriptionCancelDate;
        public TimeSpan getFreeTrialPeriod() => m_FreeTrialPeriod;
        public TimeSpan getSubscriptionPeriod() => m_SubscriptionPeriod;
        public string getFreeTrialPeriodString() => m_FreeTrialPeriodString;
        public string getSkuDetails() => m_SkuDetails;
        public string getSubscriptionInfoJsonString() => m_SubscriptionInfoJsonString;
        public Result isIntroductoryPricePeriod() => m_IsIntroductoryPricePeriod;
        public TimeSpan getIntroductoryPricePeriod() => m_IntroductoryPricePeriod;
        public string getIntroductoryPrice() => m_IntroductoryPrice;
        public long getIntroductoryPricePeriodCycles() => m_IntroductoryPriceCycles;

        public TimeSpan getRemainingTime() => m_RemainedTime;

        private string BuildInfoJson()
        {
            var dict = new Dictionary<string, object>(8)
            {
                ["productId"] = m_ProductId ?? string.Empty,
                ["is_free_trial"] = m_IsFreeTrial == Result.True,
                ["is_introductory_price_period"] = m_IsIntroductoryPricePeriod == Result.True,
                ["remaining_time_in_seconds"] = getRemainingTime().TotalSeconds,
                ["is_subscribed"] = m_IsSubscribed == Result.True,
                ["is_expired"] = m_IsExpired == Result.True,
                ["is_cancelled"] = m_IsCancelled == Result.True,
                ["is_auto_renewing"] = m_IsAutoRenewing == Result.True,
            };
            return MiniJson.JsonEncode(dict);
        }

        internal static TimeSpanUnits ParsePeriodUnits(string isoDuration)
        {
            if (string.IsNullOrEmpty(isoDuration))
                return new TimeSpanUnits(0, 0, 0);

            int years = 0;
            int months = 0;
            double days = 0;

            int i = 0;
            if (i < isoDuration.Length && isoDuration[i] == 'P')
                i++;

            bool inTime = false;
            while (i < isoDuration.Length)
            {
                if (isoDuration[i] == 'T')
                {
                    inTime = true;
                    i++;
                    continue;
                }

                int start = i;
                while (i < isoDuration.Length && (char.IsDigit(isoDuration[i]) || isoDuration[i] == '.'))
                    i++;

                if (i >= isoDuration.Length || start == i)
                    break;

                if (!double.TryParse(isoDuration.Substring(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture, out double val))
                    break;

                char unit = isoDuration[i++];
                if (!inTime)
                {
                    switch (unit)
                    {
                        case 'Y': years += (int)val; break;
                        case 'M': months += (int)val; break;
                        case 'W': days += val * 7.0; break;
                        case 'D': days += val; break;
                    }
                }
                else
                {
                    switch (unit)
                    {
                        case 'H': days += val / 24.0; break;
                        case 'M': days += val / 1440.0; break;
                        case 'S': days += val / 86400.0; break;
                    }
                }
            }

            return new TimeSpanUnits(days, months, years);
        }

        private static DateTime AdvanceDate(DateTime start, TimeSpanUnits units)
        {
            DateTime dt = start;
            if (units.years != 0) dt = dt.AddYears(units.years);
            if (units.months != 0) dt = dt.AddMonths(units.months);
            if (units.days != 0) dt = dt.AddDays(units.days);
            return dt;
        }

        private static TimeSpan ComputeTimeSpan(DateTime start, TimeSpanUnits units)
        {
            if (units.years == 0 && units.months == 0 && units.days == 0)
                return TimeSpan.Zero;
            return AdvanceDate(start, units) - start;
        }

        private static TimeSpan UnitsToTimeSpan(int units, string periodUnit)
        {
            switch (periodUnit)
            {
                case "0": return TimeSpan.FromDays(units);
                case "1": return TimeSpan.FromDays(units * 7);
                case "2": return TimeSpan.FromDays(units * 30);
                case "3": return TimeSpan.FromDays(units * 365);
                default: return TimeSpan.Zero;
            }
        }
    }

    public class SubscriptionManager
    {
        private readonly string m_Receipt;
        private readonly string m_ProductId;
        private readonly string m_IntroJson;

        public SubscriptionManager(Product product, string intro_json)
        {
            if (product != null)
            {
                m_Receipt = product.receipt;
                m_ProductId = product.definition != null ? product.definition.storeSpecificId : null;
            }
            m_IntroJson = intro_json;
        }

        public SubscriptionManager(string receipt, string id, string intro_json)
        {
            m_Receipt = receipt;
            m_ProductId = id;
            m_IntroJson = intro_json;
        }

        public static void UpdateSubscription(
            Product newProduct,
            Product oldProduct,
            string developerPayload,
            Action<Product, string> appleStore,
            Action<string, string> googleStore)
        {
            if (oldProduct == null || string.IsNullOrEmpty(oldProduct.receipt))
            {
                UpdateSubscriptionInAppleStore(newProduct, developerPayload, appleStore);
                return;
            }

            var wrapper = MiniJson.JsonDecode(oldProduct.receipt) as Dictionary<string, object>;
            string store = wrapper != null ? wrapper.GetString("Store", string.Empty) : string.Empty;
            if (string.Equals(store, GooglePlay.Name, StringComparison.Ordinal))
                UpdateSubscriptionInGooglePlayStore(oldProduct, newProduct, googleStore);
            else if (string.Equals(store, AppleAppStore.Name, StringComparison.Ordinal) ||
                     string.Equals(store, MacAppStore.Name, StringComparison.Ordinal))
                UpdateSubscriptionInAppleStore(newProduct, developerPayload, appleStore);
        }

        public static void UpdateSubscriptionInGooglePlayStore(
            Product oldProduct,
            Product newProduct,
            Action<string, string> googlePlayUpdateCallback)
        {
            if (oldProduct == null || newProduct == null || googlePlayUpdateCallback == null)
                return;

            string oldSkuJson = oldProduct.receipt ?? string.Empty;
            string newSkuJson = newProduct.definition != null ? newProduct.definition.storeSpecificId : string.Empty;
            googlePlayUpdateCallback(oldSkuJson, newSkuJson);
        }

        public static void UpdateSubscriptionInAppleStore(
            Product newProduct,
            string developerPayload,
            Action<Product, string> appleStoreUpdateCallback)
        {
            if (newProduct == null || appleStoreUpdateCallback == null)
                return;
            appleStoreUpdateCallback(newProduct, developerPayload);
        }

        public SubscriptionInfo getSubscriptionInfo()
        {
            if (string.IsNullOrEmpty(m_Receipt))
                throw new NullReceiptException();

            if (string.IsNullOrEmpty(m_ProductId))
                throw new NullProductIdException();

            if (!(MiniJson.JsonDecode(m_Receipt) is Dictionary<string, object> wrapper))
                throw new ReceiptParserException("Invalid unified receipt JSON.");

            string store = wrapper.GetString("Store", string.Empty);
            string payload = wrapper.GetString("Payload", string.Empty);

            if (string.Equals(store, GooglePlay.Name, StringComparison.Ordinal))
                return GetGooglePlaySubscriptionInfo(payload);

            if (string.Equals(store, AppleAppStore.Name, StringComparison.Ordinal) ||
                string.Equals(store, MacAppStore.Name, StringComparison.Ordinal))
                return GetAppleSubscriptionInfo(payload);

            if (string.Equals(store, AmazonApps.Name, StringComparison.Ordinal))
                return new SubscriptionInfo(m_ProductId);

            throw new StoreSubscriptionInfoNotSupportedException("Store not supported: " + store);
        }

        private SubscriptionInfo GetGooglePlaySubscriptionInfo(string payload)
        {
            if (!(MiniJson.JsonDecode(payload) is Dictionary<string, object> payloadDict))
                throw new ReceiptParserException("Invalid GooglePlay payload JSON.");

            string jsonStr = payloadDict.GetString("json", string.Empty);
            if (!(MiniJson.JsonDecode(jsonStr) is Dictionary<string, object> jsonDict))
                throw new ReceiptParserException("Invalid GooglePlay inner receipt JSON.");

            long purchaseTimeMs = jsonDict.GetLong("purchaseTime");
            DateTime purchaseDate = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMilliseconds(purchaseTimeMs);
            bool isAutoRenewing = jsonDict.GetBool("autoRenewing");

            bool isFreeTrial = false;
            bool hasIntroPriceTrial = false;
            bool isUpdated = false;
            string updateMetadata = null;

            string devPayloadStr = jsonDict.GetString("developerPayload", string.Empty);
            if (!string.IsNullOrEmpty(devPayloadStr) &&
                MiniJson.JsonDecode(devPayloadStr) is Dictionary<string, object> devDict)
            {
                isFreeTrial = devDict.GetBool("is_free_trial");
                hasIntroPriceTrial = devDict.GetBool("has_introductory_price_trial");
                isUpdated = devDict.GetBool("is_updated");
                if (isUpdated)
                    updateMetadata = devDict.GetString("update_subscription_metadata", null);
            }

            string matchedSkuDetails = null;
            if (payloadDict.TryGetValue("skuDetails", out object skuDetailsObj))
            {
                if (skuDetailsObj is string singleSku)
                {
                    matchedSkuDetails = singleSku;
                }
                else if (skuDetailsObj is List<object> skuList)
                {
                    for (int i = 0; i < skuList.Count; i++)
                    {
                        if (skuList[i] is string entry)
                        {
                            if (MiniJson.JsonDecode(entry) is Dictionary<string, object> skuDict &&
                                string.Equals(skuDict.GetString("productId", string.Empty), m_ProductId, StringComparison.Ordinal))
                            {
                                matchedSkuDetails = entry;
                                break;
                            }
                            if (matchedSkuDetails == null)
                                matchedSkuDetails = entry;
                        }
                    }
                }
            }

            if (string.IsNullOrEmpty(matchedSkuDetails))
                throw new ReceiptParserException("Missing skuDetails in GooglePlay receipt.");

            return new SubscriptionInfo(
                matchedSkuDetails,
                isAutoRenewing,
                purchaseDate,
                isFreeTrial,
                hasIntroPriceTrial,
                true,
                updateMetadata);
        }

        private SubscriptionInfo GetAppleSubscriptionInfo(string payload)
        {
            byte[] receiptBytes;
            try
            {
                receiptBytes = Convert.FromBase64String(payload);
            }
            catch
            {
                throw new ReceiptParserException("Invalid base64 Apple receipt payload.");
            }

            AppleReceipt appleReceipt = new AppleReceiptParser().Parse(receiptBytes);
            if (appleReceipt == null || appleReceipt.inAppPurchaseReceipts == null)
                throw new ReceiptParserException("Apple receipt contains no in-app purchase entries.");

            AppleInAppPurchaseReceipt latest = null;
            for (int i = 0; i < appleReceipt.inAppPurchaseReceipts.Length; i++)
            {
                AppleInAppPurchaseReceipt r = appleReceipt.inAppPurchaseReceipts[i];
                if (r != null && string.Equals(r.productID, m_ProductId, StringComparison.Ordinal))
                {
                    if (latest == null || r.purchaseDate >= latest.purchaseDate)
                        latest = r;
                }
            }

            if (latest == null)
                throw new ReceiptParserException($"No Apple in-app purchase receipt found for product '{m_ProductId}'.");

            return new SubscriptionInfo(latest, m_IntroJson);
        }
    }
}
