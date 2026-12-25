// Clean-room Unbound implementation of CodelessIAPStoreListener (MIT License)

using System;
using System.Collections.Generic;
using UnityEngine.Purchasing.Extension;

namespace UnityEngine.Purchasing
{
    public class CodelessIAPStoreListener : IDetailedStoreListener
    {
        private static CodelessIAPStoreListener s_Instance;
        public static bool initializationComplete;

#pragma warning disable CS0618
        private readonly List<IAPButton> m_ActiveLegacyButtons = new List<IAPButton>();
#pragma warning restore CS0618
        private readonly List<CodelessIAPButton> m_ActiveButtons = new List<CodelessIAPButton>();
        private readonly List<IAPListener> m_ActiveListeners = new List<IAPListener>();

        private ConfigurationBuilder m_ConfigurationBuilder;

        protected IStoreController controller;
        protected IExtensionProvider extensions;
        protected ProductCatalog catalog;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            s_Instance = null;
            initializationComplete = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InitializeCodelessPurchasingOnLoad()
        {
            ProductCatalog defaultCatalog = ProductCatalog.LoadDefaultCatalog();
            if (defaultCatalog != null && !defaultCatalog.IsEmpty() && defaultCatalog.enableCodelessAutoInitialization)
            {
                CreateCodelessIAPStoreListenerInstance();
            }
        }

        private static void CreateCodelessIAPStoreListenerInstance()
        {
            if (s_Instance == null)
            {
                s_Instance = new CodelessIAPStoreListener();
                if (s_Instance.catalog != null && !s_Instance.catalog.IsEmpty() && s_Instance.catalog.enableCodelessAutoInitialization)
                {
                    s_Instance.InitializePurchasing();
                }
            }
        }

        private CodelessIAPStoreListener()
        {
            catalog = ProductCatalog.LoadDefaultCatalog() ?? new ProductCatalog();
        }

        public static CodelessIAPStoreListener Instance
        {
            get
            {
                if (s_Instance == null)
                    CreateCodelessIAPStoreListenerInstance();
                return s_Instance;
            }
        }

        public IStoreController StoreController => controller;

        private void InitializePurchasing()
        {
            if (!Application.isPlaying)
                return;

            StandardPurchasingModule module = StandardPurchasingModule.Instance();
            ConfigurationBuilder builder = ConfigurationBuilder.Instance(module);
            IAPConfigurationHelper.PopulateConfigurationBuilder(ref builder, catalog);
            m_ConfigurationBuilder = builder;
            UnityPurchasing.Initialize(this, builder);
        }

        public bool HasProductInCatalog(string productID)
        {
            if (catalog == null || string.IsNullOrEmpty(productID))
                return false;
            foreach (ProductCatalogItem item in catalog.allProducts)
            {
                if (item != null && string.Equals(item.id, productID, StringComparison.Ordinal))
                    return true;
            }
            return false;
        }

        public Product GetProduct(string productID)
        {
            if (controller == null || controller.products == null || string.IsNullOrEmpty(productID))
                return null;
            return controller.products.WithID(productID);
        }

        public T GetStoreExtensions<T>() where T : IStoreExtension
        {
            return extensions != null ? extensions.GetExtension<T>() : default;
        }

        public T GetStoreConfiguration<T>() where T : IStoreConfiguration
        {
            return m_ConfigurationBuilder != null ? m_ConfigurationBuilder.Configure<T>() : default;
        }

        public void AddButton(CodelessIAPButton button)
        {
            if (button != null && !m_ActiveButtons.Contains(button))
                m_ActiveButtons.Add(button);
        }

        public void RemoveButton(CodelessIAPButton button)
        {
            if (button != null)
                m_ActiveButtons.Remove(button);
        }

        internal static void RemoveButtonIfInitialized(CodelessIAPButton button)
        {
            s_Instance?.RemoveButton(button);
        }

#pragma warning disable CS0618
        [Obsolete("Use AddButton(CodelessIAPButton) instead.", false)]
        public void AddButton(IAPButton button)
        {
            if (button != null && !m_ActiveLegacyButtons.Contains(button))
                m_ActiveLegacyButtons.Add(button);
        }

        [Obsolete("Use RemoveButton(CodelessIAPButton) instead.", false)]
        public void RemoveButton(IAPButton button)
        {
            if (button != null)
                m_ActiveLegacyButtons.Remove(button);
        }

        internal static void RemoveButtonIfInitialized(IAPButton button)
        {
            s_Instance?.RemoveButton(button);
        }
#pragma warning restore CS0618

        public void AddListener(IAPListener listener)
        {
            if (listener != null && !m_ActiveListeners.Contains(listener))
                m_ActiveListeners.Add(listener);
        }

        public void RemoveListener(IAPListener listener)
        {
            if (listener != null)
                m_ActiveListeners.Remove(listener);
        }

        internal static void RemoveListenerIfInitialized(IAPListener listener)
        {
            s_Instance?.RemoveListener(listener);
        }

        public void InitiatePurchase(string productID)
        {
            if (controller == null)
            {
                Debug.LogError("CodelessIAPStoreListener: Purchase failed because Purchasing was not initialized correctly.");
                return;
            }
            controller.InitiatePurchase(productID);
        }

        public void OnInitialized(IStoreController controller, IExtensionProvider extensions)
        {
            initializationComplete = true;
            this.controller = controller;
            this.extensions = extensions;

            for (int i = m_ActiveButtons.Count - 1; i >= 0; i--)
            {
                CodelessIAPButton btn = m_ActiveButtons[i];
                if (btn == null)
                {
                    m_ActiveButtons.RemoveAt(i);
                    continue;
                }
                if (!string.IsNullOrEmpty(btn.productId))
                    btn.NotifyProductFetched(GetProduct(btn.productId));
            }

            for (int i = m_ActiveLegacyButtons.Count - 1; i >= 0; i--)
            {
                IAPButton btn = m_ActiveLegacyButtons[i];
                if (btn == null)
                {
                    m_ActiveLegacyButtons.RemoveAt(i);
                    continue;
                }
                btn.UpdateText();
            }

            for (int i = m_ActiveListeners.Count - 1; i >= 0; i--)
            {
                IAPListener listener = m_ActiveListeners[i];
                if (listener == null)
                {
                    m_ActiveListeners.RemoveAt(i);
                    continue;
                }
                listener.onProductsFetched?.Invoke(controller.products);
            }
        }

        [Obsolete("Use OnInitializeFailed(InitializationFailureReason, string) instead.", false)]
        public void OnInitializeFailed(InitializationFailureReason error)
        {
            OnInitializeFailed(error, null);
        }

        public void OnInitializeFailed(InitializationFailureReason error, string message)
        {
            Debug.LogError($"CodelessIAPStoreListener: Purchasing failed to initialize. Reason: {error}. {message}");
        }

        public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs e)
        {
            PurchaseProcessingResult result = PurchaseProcessingResult.Complete;
            string productId = e?.purchasedProduct?.definition?.id;

            for (int i = m_ActiveButtons.Count - 1; i >= 0; i--)
            {
                CodelessIAPButton btn = m_ActiveButtons[i];
                if (btn == null)
                {
                    m_ActiveButtons.RemoveAt(i);
                    continue;
                }
                if (string.Equals(btn.productId, productId, StringComparison.Ordinal))
                {
                    if (btn.ProcessPurchase(e) == PurchaseProcessingResult.Pending)
                        result = PurchaseProcessingResult.Pending;
                }
            }

            for (int i = m_ActiveLegacyButtons.Count - 1; i >= 0; i--)
            {
                IAPButton btn = m_ActiveLegacyButtons[i];
                if (btn == null)
                {
                    m_ActiveLegacyButtons.RemoveAt(i);
                    continue;
                }
                if (string.Equals(btn.productId, productId, StringComparison.Ordinal))
                {
                    if (btn.ProcessPurchase(e) == PurchaseProcessingResult.Pending)
                        result = PurchaseProcessingResult.Pending;
                }
            }

            for (int i = m_ActiveListeners.Count - 1; i >= 0; i--)
            {
                IAPListener listener = m_ActiveListeners[i];
                if (listener == null)
                {
                    m_ActiveListeners.RemoveAt(i);
                    continue;
                }
                if (listener.ProcessPurchase(e) == PurchaseProcessingResult.Pending)
                    result = PurchaseProcessingResult.Pending;
            }

            return result;
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureReason reason)
        {
            string productId = product?.definition?.id;
            for (int i = m_ActiveLegacyButtons.Count - 1; i >= 0; i--)
            {
                IAPButton btn = m_ActiveLegacyButtons[i];
                if (btn == null)
                {
                    m_ActiveLegacyButtons.RemoveAt(i);
                    continue;
                }
                if (string.Equals(btn.productId, productId, StringComparison.Ordinal))
                    btn.OnPurchaseFailed(product, reason);
            }

            for (int i = m_ActiveListeners.Count - 1; i >= 0; i--)
            {
                IAPListener listener = m_ActiveListeners[i];
                if (listener == null)
                {
                    m_ActiveListeners.RemoveAt(i);
                    continue;
                }
                listener.OnPurchaseFailed(product, reason);
            }
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureDescription description)
        {
            string productId = product?.definition?.id;
            for (int i = m_ActiveButtons.Count - 1; i >= 0; i--)
            {
                CodelessIAPButton btn = m_ActiveButtons[i];
                if (btn == null)
                {
                    m_ActiveButtons.RemoveAt(i);
                    continue;
                }
                if (string.Equals(btn.productId, productId, StringComparison.Ordinal))
                    btn.OnPurchaseFailed(product, description);
            }

            for (int i = m_ActiveLegacyButtons.Count - 1; i >= 0; i--)
            {
                IAPButton btn = m_ActiveLegacyButtons[i];
                if (btn == null)
                {
                    m_ActiveLegacyButtons.RemoveAt(i);
                    continue;
                }
                if (string.Equals(btn.productId, productId, StringComparison.Ordinal))
                    btn.OnPurchaseFailed(product, description != null ? description.reason : PurchaseFailureReason.Unknown);
            }

            for (int i = m_ActiveListeners.Count - 1; i >= 0; i--)
            {
                IAPListener listener = m_ActiveListeners[i];
                if (listener == null)
                {
                    m_ActiveListeners.RemoveAt(i);
                    continue;
                }
                listener.OnPurchaseFailed(product, description);
                if (description != null)
                    listener.OnPurchaseFailed(product, description.reason);
            }
        }
    }
}
