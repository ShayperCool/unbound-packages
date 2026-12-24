// Clean-room Unbound implementation of StandardPurchasingModule and FakeStore (MIT License)

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine.Purchasing.Extension;

namespace UnityEngine.Purchasing
{
    internal sealed class FakeStore : AbstractStore
    {
        public const string Name = "fake";

        private IStoreCallback m_Callback;
        private readonly FakeStoreUIMode m_UIMode;
        private readonly Dictionary<string, ProductDefinition> m_KnownProducts =
            new Dictionary<string, ProductDefinition>(StringComparer.Ordinal);

        public FakeStore(FakeStoreUIMode uiMode)
        {
            m_UIMode = uiMode;
        }

        public override void Initialize(IStoreCallback callback)
        {
            m_Callback = callback;
        }

        public override void RetrieveProducts(ReadOnlyCollection<ProductDefinition> products)
        {
            var descriptions = new List<ProductDescription>(products != null ? products.Count : 0);
            if (products != null)
            {
                for (int i = 0; i < products.Count; i++)
                {
                    ProductDefinition def = products[i];
                    if (def == null) continue;
                    m_KnownProducts[def.storeSpecificId] = def;
                    var metadata = new ProductMetadata(
                        "$0.01",
                        "Fake title for " + def.id,
                        "Fake description",
                        "USD",
                        0.01m);
                    descriptions.Add(new ProductDescription(def.storeSpecificId, metadata, null, null, def.type));
                }
            }

            if (m_UIMode == FakeStoreUIMode.DeveloperUser && descriptions.Count > 0)
            {
                InitializationFailureReason selectedInitReason = InitializationFailureReason.PurchasingUnavailable;
                ShowDialog(
                    $"Retrieve {descriptions.Count} products from FakeStore?",
                    "Succeed",
                    "Fail",
                    new List<string>(Enum.GetNames(typeof(InitializationFailureReason))),
                    idx => selectedInitReason = (InitializationFailureReason)idx,
                    () => m_Callback?.OnProductsRetrieved(descriptions),
                    () => m_Callback?.OnSetupFailed(selectedInitReason, "Simulated FakeStore failure: " + selectedInitReason));
            }
            else
            {
                m_Callback?.OnProductsRetrieved(descriptions);
            }
        }

        public override void Purchase(ProductDefinition product, string developerPayload)
        {
            if (product == null || m_Callback == null)
                return;

            if (m_UIMode == FakeStoreUIMode.Default)
            {
                CompleteSyntheticPurchase(product);
                return;
            }

            List<string> failureOptions = null;
            PurchaseFailureReason selectedPurchaseReason = PurchaseFailureReason.UserCancelled;
            if (m_UIMode == FakeStoreUIMode.DeveloperUser)
            {
                failureOptions = new List<string>(Enum.GetNames(typeof(PurchaseFailureReason)));
                selectedPurchaseReason = PurchaseFailureReason.PurchasingUnavailable;
            }

            ShowDialog(
                $"Purchase '{product.id}' ({product.storeSpecificId}) for $0.01?",
                "Buy",
                "Cancel",
                failureOptions,
                idx => selectedPurchaseReason = (PurchaseFailureReason)idx,
                () => CompleteSyntheticPurchase(product),
                () => m_Callback.OnPurchaseFailed(new PurchaseFailureDescription(
                    product.storeSpecificId,
                    selectedPurchaseReason,
                    "Purchase failed in FakeStore UI: " + selectedPurchaseReason)));
        }

        public override void FinishTransaction(ProductDefinition product, string transactionId)
        {
            // FakeStore completes transactions locally without external billing calls.
        }

        private void CompleteSyntheticPurchase(ProductDefinition product)
        {
            string txId = Guid.NewGuid().ToString();
            m_Callback.OnPurchaseSucceeded(product.storeSpecificId, "ThisIsFakeReceiptData", txId);
        }

        private static void ShowDialog(
            string query,
            string okText,
            string cancelText,
            List<string> options,
            Action<int> onOption,
            Action onOk,
            Action onCancel)
        {
            var go = new GameObject("UIFakeStoreWindow");
            Object.DontDestroyOnLoad(go);
            UIFakeStoreWindow win = go.AddComponent<UIFakeStoreWindow>();
            win.ConfigureMainDialogText(query, okText, cancelText);
            if (options != null)
                win.ConfigureDropdownOptions(options);
            win.AssignCallbacks(onOk, onCancel, onOption);
        }
    }

    public class StandardPurchasingModule : AbstractPurchasingModule, IAndroidStoreSelection
    {
        [Obsolete("Use StandardPurchasingModule.Version instead.", false)]
        public const string k_PackageVersion = "3.0.1";

        private static StandardPurchasingModule s_Instance;

        private readonly UnityUtil m_Util;
        private AppStore m_AppStore;

        public string Version => "4.13.0";
        public AppStore appStore => m_AppStore;
        public bool useFakeStoreAlways { get; set; }
        public FakeStoreUIMode useFakeStoreUIMode { get; set; } = FakeStoreUIMode.Default;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            s_Instance = null;
        }

        private StandardPurchasingModule(UnityUtil util, AppStore appStore)
        {
            m_Util = util;
            m_AppStore = appStore;
        }

        public static StandardPurchasingModule Instance()
        {
            return Instance(AppStore.NotSpecified);
        }

        public static StandardPurchasingModule Instance(AppStore androidStore)
        {
            if (s_Instance == null)
            {
                var utilGo = new GameObject("IAPUtil");
                utilGo.hideFlags = HideFlags.HideInHierarchy | HideFlags.HideInInspector;
                UnityUtil util = utilGo.AddComponent<UnityUtil>();
                // Matches Unity 6000.0.71f1 behavior: throws InvalidOperationException if invoked outside PlayMode.
                Object.DontDestroyOnLoad(utilGo);

                AppStore resolved = ResolveAppStore(androidStore);
                s_Instance = new StandardPurchasingModule(util, resolved);
            }
            else if (androidStore != AppStore.NotSpecified)
            {
                s_Instance.m_AppStore = ResolveAppStore(androidStore);
            }

            return s_Instance;
        }

        private static AppStore ResolveAppStore(AppStore requested)
        {
            if (requested == AppStore.fake)
                return AppStore.fake;

#if UNITY_EDITOR
            return AppStore.fake;
#elif UNITY_ANDROID
            return requested != AppStore.NotSpecified ? requested : AppStore.GooglePlay;
#elif UNITY_IOS || UNITY_TVOS
            return AppStore.AppleAppStore;
#elif UNITY_STANDALONE_OSX
            return AppStore.MacAppStore;
#elif UNITY_WSA
            return AppStore.WinRT;
#else
            return AppStore.fake;
#endif
        }

        public override void Configure()
        {
            var txHistory = new TransactionHistoryExtensionsImpl();

            var fakeApple = new FakeAppleExtensions();
            var fakeGoogleConfig = new FakeGooglePlayStoreConfiguration();
            var fakeGoogleExt = new FakeGooglePlayStoreExtensions();
            var fakeAmazon = new FakeAmazonExtensions();
            var fakeMicrosoft = new FakeMicrosoftExtensions();
#pragma warning disable CS0618
            var fakeUdp = new FakeUDPExtension();
#pragma warning restore CS0618

            BindConfiguration<IAndroidStoreSelection>(this);
            BindConfiguration<IAppleConfiguration>(fakeApple);
            BindConfiguration<IGooglePlayConfiguration>(fakeGoogleConfig);
            BindConfiguration<IAmazonConfiguration>(fakeAmazon);
            BindConfiguration<IMicrosoftConfiguration>(fakeMicrosoft);

            BindExtension<IAppleExtensions>(fakeApple);
            BindExtension<IGooglePlayStoreExtensions>(fakeGoogleExt);
            BindExtension<ITransactionHistoryExtensions>(txHistory);
            BindExtension<IAmazonExtensions>(fakeAmazon);
            BindExtension<IMicrosoftExtensions>(fakeMicrosoft);
#pragma warning disable CS0618
            BindExtension<IUDPExtensions>(fakeUdp);
#pragma warning restore CS0618

            bool useFake = useFakeStoreAlways || m_AppStore == AppStore.fake || Application.isEditor;
            if (useFake)
            {
                RegisterStore(FakeStore.Name, new FakeStore(useFakeStoreUIMode));
                return;
            }

            switch (m_AppStore)
            {
                case AppStore.AppleAppStore:
                {
                    var adapter = new AppleNativeStoreAdapter(new iOSStoreBindings());
                    BindConfiguration<IAppleConfiguration>(adapter);
                    BindExtension<IAppleExtensions>(adapter);
                    RegisterStore(AppleAppStore.Name, adapter);
                    break;
                }
                case AppStore.MacAppStore:
                {
                    var adapter = new AppleNativeStoreAdapter(new OSXStoreBindings());
                    BindConfiguration<IAppleConfiguration>(adapter);
                    BindExtension<IAppleExtensions>(adapter);
                    RegisterStore(MacAppStore.Name, adapter);
                    break;
                }
                case AppStore.WinRT:
                {
                    var winAdapter = new WinRTNativeStoreAdapter(fakeMicrosoft);
                    BindExtension<IMicrosoftExtensions>(winAdapter);
                    RegisterStore(WindowsStore.Name, winAdapter);
                    break;
                }
                case AppStore.GooglePlay:
                    RegisterStore(GooglePlay.Name, new AndroidJniStoreAdapter("com.unity.purchasing.googleplay.GooglePlayPurchasing", null));
                    break;
                case AppStore.AmazonAppStore:
                {
                    var amazonAdapter = new AndroidJniStoreAdapter(
                        "com.unity.purchasing.amazon.AmazonPurchasing",
                        bridge =>
                        {
                            var ext = new AmazonAppStoreStoreExtensions(bridge);
                            BindExtension<IAmazonExtensions>(ext);
                            BindConfiguration<IAmazonConfiguration>(ext);
                        });
                    RegisterStore(AmazonApps.Name, amazonAdapter);
                    break;
                }
                default:
                    RegisterStore(FakeStore.Name, new FakeStore(useFakeStoreUIMode));
                    break;
            }
        }
    }
}
