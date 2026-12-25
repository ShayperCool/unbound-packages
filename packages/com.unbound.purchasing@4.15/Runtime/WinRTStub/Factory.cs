// Clean-room Unbound implementation of UnityEngine.Purchasing.WinRTStub (MIT License)

using System;
using System.Collections.Generic;

namespace UnityEngine.Purchasing.Default
{
    public class Factory
    {
        public Factory() { }

        public static IWindowsIAP Create(bool mocked)
        {
            return new DesktopMockWindowsIAP(mocked);
        }

        private sealed class DesktopMockWindowsIAP : IWindowsIAP
        {
            private readonly bool m_Mocked;
            private readonly List<WinProductDescription> m_Products = new List<WinProductDescription>();
            private readonly HashSet<string> m_PendingTransactions = new HashSet<string>(StringComparer.Ordinal);
            private IWindowsIAPCallback m_Callback;

            public DesktopMockWindowsIAP(bool mocked)
            {
                m_Mocked = mocked;
            }

            public void BuildDummyProducts(List<WinProductDescription> products)
            {
                m_Products.Clear();
                if (products != null)
                    m_Products.AddRange(products);
            }

            public void Initialize(IWindowsIAPCallback callback)
            {
                m_Callback = callback;
            }

            public void RetrieveProducts(bool retryIfOffline)
            {
                if (m_Callback == null)
                    return;

                if (m_Mocked)
                {
                    m_Callback.OnProductListReceived(m_Products.ToArray());
                }
                else
                {
                    m_Callback.OnProductListError("Windows Store IAP requires UWP/WSA runtime.");
                }
            }

            public void Purchase(string productId)
            {
                if (m_Callback == null)
                    return;

                if (!m_Mocked)
                {
                    m_Callback.OnPurchaseFailed(productId, "Windows Store IAP requires UWP/WSA runtime.");
                    return;
                }

                string txId = Guid.NewGuid().ToString();
                m_PendingTransactions.Add(txId);
                string xmlReceipt = "<Receipt Version=\"1.0\"><ProductReceipt Id=\"" + txId + "\" ProductId=\"" + (productId ?? string.Empty) + "\" /></Receipt>";
                m_Callback.OnPurchaseSucceeded(productId, xmlReceipt, txId);
            }

            public void FinaliseTransaction(string transactionId)
            {
                if (!string.IsNullOrEmpty(transactionId))
                    m_PendingTransactions.Remove(transactionId);
            }
        }
    }
}
