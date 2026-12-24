// Clean-room Unbound implementation of UIFakeStoreWindow & UIFakeStore (MIT License)

using System;
using UnityEngine;
using UnityEngine.Purchasing.Extension;

namespace UnityEngine.Purchasing
{
    internal class UIFakeStoreWindow : MonoBehaviour
    {
        private string m_Message = string.Empty;
        private string m_OkText = "Buy";
        private string m_CancelText = "Cancel";
        private bool m_ShowFailurePicker;
        private int m_SelectedFailureIndex;
        private Action<bool, PurchaseFailureReason> m_OnComplete;
        private Rect m_WindowRect = new Rect(100f, 100f, 360f, 220f);
        private static readonly string[] s_FailureNames = Enum.GetNames(typeof(PurchaseFailureReason));

        internal void Configure(string message, string okText, string cancelText, bool developerMode, Action<bool, PurchaseFailureReason> onComplete)
        {
            m_Message = message ?? string.Empty;
            m_OkText = string.IsNullOrEmpty(okText) ? "Buy" : okText;
            m_CancelText = string.IsNullOrEmpty(cancelText) ? "Cancel" : cancelText;
            m_ShowFailurePicker = developerMode;
            m_SelectedFailureIndex = (int)PurchaseFailureReason.UserCancelled;
            m_OnComplete = onComplete;
            m_WindowRect = new Rect(
                Mathf.Max(20f, (Screen.width - 360f) * 0.5f),
                Mathf.Max(20f, (Screen.height - 220f) * 0.5f),
                360f,
                developerMode ? 260f : 180f);
        }

        private void OnGUI()
        {
            if (m_OnComplete == null) return;
            m_WindowRect = GUI.ModalWindow(0x55494150, m_WindowRect, DrawWindow, "FakeStore Purchase");
        }

        private void DrawWindow(int id)
        {
            GUILayout.Space(8f);
            GUILayout.Label(m_Message);
            GUILayout.FlexibleSpace();

            if (m_ShowFailurePicker && s_FailureNames.Length > 0)
            {
                GUILayout.Label("Failure reason (DeveloperUser): " + s_FailureNames[m_SelectedFailureIndex]);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("<", GUILayout.Width(36f)))
                    m_SelectedFailureIndex = (m_SelectedFailureIndex - 1 + s_FailureNames.Length) % s_FailureNames.Length;
                if (GUILayout.Button(">", GUILayout.Width(36f)))
                    m_SelectedFailureIndex = (m_SelectedFailureIndex + 1) % s_FailureNames.Length;
                GUILayout.EndHorizontal();
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(m_OkText))
            {
                var cb = m_OnComplete;
                m_OnComplete = null;
                Destroy(gameObject);
                cb?.Invoke(true, PurchaseFailureReason.Unknown);
            }
            if (GUILayout.Button(m_CancelText))
            {
                var cb = m_OnComplete;
                m_OnComplete = null;
                var reason = m_ShowFailurePicker ? (PurchaseFailureReason)m_SelectedFailureIndex : PurchaseFailureReason.UserCancelled;
                Destroy(gameObject);
                cb?.Invoke(false, reason);
            }
            GUILayout.EndHorizontal();
        }

        private void OnDestroy()
        {
            if (m_OnComplete != null)
            {
                var cb = m_OnComplete;
                m_OnComplete = null;
                cb.Invoke(false, PurchaseFailureReason.UserCancelled);
            }
        }
    }

    internal sealed class UIFakeStore : Store
    {
        private readonly BuiltinFakeStore m_Inner = new BuiltinFakeStore();
        private readonly FakeStoreUIMode m_Mode;

        public ConnectionState State => m_Inner.State;

        public UIFakeStore(FakeStoreUIMode mode)
        {
            m_Mode = mode;
        }

        public override void SetStoreConnectionCallback(IStoreConnectCallback storeConnectCallback)
        {
            base.SetStoreConnectionCallback(storeConnectCallback);
            m_Inner.SetStoreConnectionCallback(storeConnectCallback);
        }

        public override void SetProductsCallback(IStoreProductsCallback productsCallback)
        {
            base.SetProductsCallback(productsCallback);
            m_Inner.SetProductsCallback(productsCallback);
        }

        public override void SetPurchaseCallback(IStorePurchaseCallback purchaseCallback)
        {
            base.SetPurchaseCallback(purchaseCallback);
            m_Inner.SetPurchaseCallback(purchaseCallback);
        }

        public override void SetPurchaseConfirmCallback(IStorePurchaseConfirmCallback confirmCallback)
        {
            base.SetPurchaseConfirmCallback(confirmCallback);
            m_Inner.SetPurchaseConfirmCallback(confirmCallback);
        }

        public override void SetPurchaseFetchCallback(IStorePurchaseFetchCallback fetchPurchaseCallback)
        {
            base.SetPurchaseFetchCallback(fetchPurchaseCallback);
            m_Inner.SetPurchaseFetchCallback(fetchPurchaseCallback);
        }

        public override void SetEntitlementCheckCallback(IStoreCheckEntitlementCallback entitlementCallback)
        {
            base.SetEntitlementCheckCallback(entitlementCallback);
            m_Inner.SetEntitlementCheckCallback(entitlementCallback);
        }

        public override void Connect() => m_Inner.Connect();
        public override void FetchProducts(System.Collections.Generic.IReadOnlyCollection<ProductDefinition> products) => m_Inner.FetchProducts(products);
        public override void FinishTransaction(PendingOrder pendingOrder) => m_Inner.FinishTransaction(pendingOrder);
        public override void FetchPurchases() => m_Inner.FetchPurchases();
        public override void CheckEntitlement(ProductDefinition product) => m_Inner.CheckEntitlement(product);

        public override void Purchase(ICart cart)
        {
            bool headless = m_Mode == FakeStoreUIMode.Default || Application.isBatchMode || !Application.isPlaying;
            if (headless)
            {
                m_Inner.Purchase(cart);
                return;
            }

            string pid = cart?.Items()?.Count > 0 ? (cart.Items()[0]?.Product?.definition?.id ?? "product") : "product";
            var host = new GameObject("UIFakeStoreWindow");
            host.hideFlags = HideFlags.HideAndDontSave;
            UnityEngine.Object.DontDestroyOnLoad(host);
            var window = host.AddComponent<UIFakeStoreWindow>();
            window.Configure(
                $"Purchase '{pid}'?",
                "Buy",
                "Cancel",
                m_Mode == FakeStoreUIMode.DeveloperUser,
                (approved, failReason) =>
                {
                    if (approved)
                        m_Inner.Purchase(cart);
                    else
                        PurchaseCallback?.OnPurchaseFailed(new FailedOrder(cart, failReason, "Purchase cancelled in UIFakeStore."));
                });
        }
    }
}
