// Clean-room Unbound implementation of BaseIAPButton (MIT License)

using UnityEngine.UI;

namespace UnityEngine.Purchasing
{
    public abstract class BaseIAPButton : MonoBehaviour
    {
        private bool m_Registered;
        private Button m_BoundButton;

        protected virtual void Start()
        {
            BindClickListener();
        }

        protected virtual void OnEnable()
        {
            BindClickListener();
            if (!m_Registered)
            {
                AddButtonToCodelessListener();
                m_Registered = true;
            }
        }

        protected virtual void OnDisable()
        {
            UnbindClickListener();
            if (m_Registered)
            {
                RemoveButtonToCodelessListener();
                m_Registered = false;
            }
        }

        protected virtual void OnDestroy()
        {
            UnbindClickListener();
            if (m_Registered)
            {
                RemoveButtonToCodelessListener();
                m_Registered = false;
            }
        }

        private void BindClickListener()
        {
            Button btn = GetPurchaseButton();
            if (btn != null && m_BoundButton != btn)
            {
                UnbindClickListener();
                m_BoundButton = btn;
                m_BoundButton.onClick.AddListener(OnButtonClicked);
            }
        }

        private void UnbindClickListener()
        {
            if (m_BoundButton != null)
            {
                m_BoundButton.onClick.RemoveListener(OnButtonClicked);
                m_BoundButton = null;
            }
        }

        private void OnButtonClicked()
        {
            if (IsARestoreButton())
            {
                Restore();
            }
            else
            {
                PurchaseProduct();
            }
        }

        internal virtual void PurchaseProduct() { }

        internal void Restore()
        {
            IAppleExtensions apple = CodelessIAPStoreListener.Instance.GetStoreExtensions<IAppleExtensions>();
            if (apple != null)
            {
                apple.RestoreTransactions(OnTransactionsRestored);
                return;
            }

            IGooglePlayStoreExtensions google = CodelessIAPStoreListener.Instance.GetStoreExtensions<IGooglePlayStoreExtensions>();
            if (google != null)
            {
                google.RestoreTransactions(OnTransactionsRestored);
                return;
            }

            OnTransactionsRestored(false, "No store extension supports restoring transactions.");
        }

        protected PurchaseProcessingResult ProcessPurchaseInternal(PurchaseEventArgs args)
        {
            if (args != null && args.purchasedProduct != null)
                OnPurchaseComplete(args.purchasedProduct);
            return ShouldConsumePurchase() ? PurchaseProcessingResult.Complete : PurchaseProcessingResult.Pending;
        }

        protected abstract bool ShouldConsumePurchase();
        protected abstract void OnPurchaseComplete(Product purchasedProduct);
        protected abstract void OnTransactionsRestored(bool success, string error);
        protected abstract void AddButtonToCodelessListener();
        protected abstract void RemoveButtonToCodelessListener();
        protected abstract bool IsARestoreButton();
        protected abstract Button GetPurchaseButton();
    }
}
