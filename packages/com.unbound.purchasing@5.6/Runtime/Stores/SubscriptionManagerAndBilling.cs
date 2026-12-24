// Clean-room Unbound implementation of SubscriptionManager, ExternalPurchase, and Google Play Billing v9 bridge (MIT License)

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Purchasing.Utilities;
using UnityEngine;
using UnityEngine.Purchasing.Models;

namespace Stores.Android.GooglePlay.AAR.Models
{
    public enum BillingProgram
    {
        UNSPECIFIED_BILLING_PROGRAM = 0,
        EXTERNAL_CONTENT_LINK = 1,
        EXTERNAL_OFFER = 3,
        EXTERNAL_PAYMENTS = 4,
    }
}

namespace UnityEngine.Purchasing
{
    [Serializable]
    internal class GoogleReceipt
    {
        public string json;
        public string signature;
    }

    public enum ExternalPurchaseNoticeType
    {
        Browser = 0,
        WithinApp = 1,
    }

    public class ExternalPurchaseClient
    {
        public ExternalPurchaseClient() { }

        public Task<bool> CheckEligibilityAsync()
        {
            return Task.FromResult(false);
        }

        public Task<string> FetchStorefrontAsync()
        {
            return Task.FromResult(string.Empty);
        }

        public Task<(string, string)> FetchTokenAsync(ExternalPurchaseTokenType tokenType)
        {
            return Task.FromResult((string.Empty, string.Empty));
        }

        public Task ShowNoticeAsync(ExternalPurchaseNoticeType noticeType)
        {
            return Task.CompletedTask;
        }
    }

    [Obsolete("This API is deprecated. Please upgrade to the new APIs introduced in IAP v5. For more information, visit the IAP manual: https://docs.unity.com/ugs/en-us/manual/iap/manual/upgrade-to-iap-v5", false)]
    public class SubscriptionManager : SubscriptionInfoHelper
    {
        public SubscriptionManager(Product product, string intro_json)
            : base(product, intro_json)
        {
        }

        public SubscriptionManager(string receipt, string id, string intro_json)
            : base(receipt, id, intro_json)
        {
        }

        public SubscriptionInfo getSubscriptionInfo()
        {
            return GetSubscriptionInfo();
        }

        public static void UpdateSubscription(
            Product newProduct,
            Product oldProduct,
            string developerPayload,
            Action<Product, string> appleStore,
            Action<string, string> googleStore)
        {
            if (Application.platform == RuntimePlatform.IPhonePlayer || Application.platform == RuntimePlatform.OSXPlayer)
                UpdateSubscriptionInAppleStore(newProduct, developerPayload, appleStore);
            else if (Application.platform == RuntimePlatform.Android)
                UpdateSubscriptionInGooglePlayStore(oldProduct, newProduct, googleStore);
        }

        public static void UpdateSubscriptionInGooglePlayStore(
            Product oldProduct,
            Product newProduct,
            Action<string, string> googlePlayUpdateCallback)
        {
            if (googlePlayUpdateCallback != null && oldProduct != null && newProduct != null)
            {
                googlePlayUpdateCallback(oldProduct.receipt ?? string.Empty, newProduct.definition?.storeSpecificId ?? string.Empty);
            }
        }

        public static void UpdateSubscriptionInAppleStore(
            Product newProduct,
            string developerPayload,
            Action<Product, string> appleStoreUpdateCallback)
        {
            if (appleStoreUpdateCallback != null && newProduct != null)
            {
                appleStoreUpdateCallback(newProduct, developerPayload);
            }
        }
    }
}

namespace UnityEngine.Purchasing.GoogleBilling.Models
{
    public enum LaunchMode
    {
        LAUNCH_MODE_UNSPECIFIED = 0,
        LAUNCH_IN_EXTERNAL_BROWSER_OR_APP = 1,
        CALLER_WILL_LAUNCH_LINK = 2,
    }

    public enum LinkType
    {
        LINK_TYPE_UNSPECIFIED = 0,
        LINK_TO_DIGITAL_CONTENT_OFFER = 1,
        LINK_TO_APP_DOWNLOAD = 2,
    }

    public struct BillingProgramReportingDetails
    {
        public GoogleBillingResponseCode responseCode;
        public string externalTransactionToken;
    }

    public class ExternalBillingProgramClient
    {
        private GoogleBillingConnectionState m_ConnectionState = GoogleBillingConnectionState.Disconnected;
#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject m_BillingClient;
#endif

        public ExternalBillingProgramClient() { }

        public bool IsReady()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (m_BillingClient != null)
            {
                try { return m_BillingClient.Call<bool>("isReady"); } catch { }
            }
#endif
            return m_ConnectionState == GoogleBillingConnectionState.Connected;
        }

        public GoogleBillingConnectionState GetConnectionState() => m_ConnectionState;

        public void StartConnection(Action onConnected = null, Action<GoogleBillingResponseCode> onDisconnected = null)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (m_BillingClient != null)
            {
                try { m_BillingClient.Call("endConnection"); } catch { }
                m_BillingClient.Dispose();
                m_BillingClient = null;
            }
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var billingClass = new AndroidJavaClass("com.android.billingclient.api.BillingClient"))
                using (var builder = billingClass.CallStatic<AndroidJavaObject>("newBuilder", activity))
                {
                    m_ConnectionState = GoogleBillingConnectionState.Connecting;
                    var client = builder.Call<AndroidJavaObject>("build");
                    m_BillingClient = client;
                    var listener = new BillingClientStateProxy(
                        () =>
                        {
                            MonoBehaviourUtil.RunOnMainThread(() =>
                            {
                                if (!ReferenceEquals(m_BillingClient, client))
                                    return;
                                m_ConnectionState = GoogleBillingConnectionState.Connected;
                                onConnected?.Invoke();
                            });
                        },
                        code =>
                        {
                            MonoBehaviourUtil.RunOnMainThread(() =>
                            {
                                if (!ReferenceEquals(m_BillingClient, client))
                                    return;
                                m_ConnectionState = GoogleBillingConnectionState.Disconnected;
                                onDisconnected?.Invoke(code);
                            });
                        });
                    client.Call("startConnection", listener);
                    return;
                }
            }
            catch
            {
                if (m_BillingClient != null)
                {
                    try { m_BillingClient.Call("endConnection"); } catch { }
                    m_BillingClient.Dispose();
                    m_BillingClient = null;
                }
                m_ConnectionState = GoogleBillingConnectionState.Disconnected;
                onDisconnected?.Invoke(GoogleBillingResponseCode.BillingUnavailable);
                return;
            }
#else
            m_ConnectionState = GoogleBillingConnectionState.Disconnected;
            onDisconnected?.Invoke(GoogleBillingResponseCode.FeatureNotSupported);
#endif
        }

        public void EndConnection()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (m_BillingClient != null)
            {
                try { m_BillingClient.Call("endConnection"); } catch { }
                m_BillingClient.Dispose();
                m_BillingClient = null;
            }
#endif
            m_ConnectionState = GoogleBillingConnectionState.Closed;
        }

        public Task<GoogleBillingResponseCode> IsBillingProgramAvailableAsync()
        {
            return Task.FromResult(GoogleBillingResponseCode.FeatureNotSupported);
        }

        public Task<BillingProgramReportingDetails> CreateBillingProgramReportingDetailsAsync()
        {
            return Task.FromResult(new BillingProgramReportingDetails
            {
                responseCode = GoogleBillingResponseCode.FeatureNotSupported,
                externalTransactionToken = string.Empty,
            });
        }

        public Task<GoogleBillingResponseCode> LaunchExternalLink(string externalLinkUrl, LinkType linkType, LaunchMode launchMode)
        {
            return Task.FromResult(GoogleBillingResponseCode.FeatureNotSupported);
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private sealed class BillingClientStateProxy : AndroidJavaProxy
        {
            private readonly Action m_OnConnected;
            private readonly Action<GoogleBillingResponseCode> m_OnDisconnected;

            public BillingClientStateProxy(Action onConnected, Action<GoogleBillingResponseCode> onDisconnected)
                : base("com.android.billingclient.api.BillingClientStateListener")
            {
                m_OnConnected = onConnected;
                m_OnDisconnected = onDisconnected;
            }

            public void onBillingSetupFinished(AndroidJavaObject billingResult)
            {
                int code = billingResult != null ? billingResult.Call<int>("getResponseCode") : (int)GoogleBillingResponseCode.FatalError;
                if (code == (int)GoogleBillingResponseCode.Ok)
                    m_OnConnected?.Invoke();
                else
                    m_OnDisconnected?.Invoke((GoogleBillingResponseCode)code);
            }

            public void onBillingServiceDisconnected()
            {
                m_OnDisconnected?.Invoke(GoogleBillingResponseCode.ServiceDisconnected);
            }
        }
#endif
    }
}
