// Clean-room Unbound implementation of UnityEngine.Purchasing.WinRT (MIT License)
// Platform-gated strictly to WSA (UWP) by asmdef includePlatforms.

using System;
using System.Collections.Generic;
using System.Xml.Linq;
using Windows.ApplicationModel.Store;
using Windows.Foundation;

namespace UnityEngine.Purchasing.Default
{
    internal interface ICurrentApp
    {
        LicenseInformation LicenseInformation { get; }
        void BuildMockProducts(List<WinProductDescription> products);
        IAsyncOperation<IReadOnlyList<UnfulfilledConsumable>> GetUnfulfilledConsumablesAsync();
        IAsyncOperation<ListingInformation> LoadListingInformationAsync();
        IAsyncOperation<FulfillmentResult> ReportConsumableFulfillmentAsync(string productId, Guid transactionId);
        IAsyncOperation<string> RequestAppReceiptAsync();
        IAsyncOperation<PurchaseResults> RequestProductPurchaseAsync(string productId);
        IAsyncOperation<string> RequestProductReceiptAsync(string productId);
    }

    public class CurrentApp : ICurrentApp
    {
        public CurrentApp() { }

        public LicenseInformation LicenseInformation => Windows.ApplicationModel.Store.CurrentApp.LicenseInformation;

        public void BuildMockProducts(List<WinProductDescription> products)
        {
            // Real CurrentApp uses Microsoft Store listing data rather than mock simulator XML.
        }

        public IAsyncOperation<IReadOnlyList<UnfulfilledConsumable>> GetUnfulfilledConsumablesAsync()
        {
            return Windows.ApplicationModel.Store.CurrentApp.GetUnfulfilledConsumablesAsync();
        }

        public IAsyncOperation<ListingInformation> LoadListingInformationAsync()
        {
            return Windows.ApplicationModel.Store.CurrentApp.LoadListingInformationAsync();
        }

        public IAsyncOperation<FulfillmentResult> ReportConsumableFulfillmentAsync(string productId, Guid transactionId)
        {
            return Windows.ApplicationModel.Store.CurrentApp.ReportConsumableFulfillmentAsync(productId, transactionId);
        }

        public IAsyncOperation<string> RequestAppReceiptAsync()
        {
            return Windows.ApplicationModel.Store.CurrentApp.GetAppReceiptAsync();
        }

        public IAsyncOperation<PurchaseResults> RequestProductPurchaseAsync(string productId)
        {
            return Windows.ApplicationModel.Store.CurrentApp.RequestProductPurchaseAsync(productId);
        }

        public IAsyncOperation<string> RequestProductReceiptAsync(string productId)
        {
            return Windows.ApplicationModel.Store.CurrentApp.GetProductReceiptAsync(productId);
        }
    }

    public class XMLUtils
    {
        public class TransactionInfo
        {
            public string productId;
            public string transactionId;

            public TransactionInfo() { }
        }

        public XMLUtils() { }

        public static IEnumerable<TransactionInfo> ParseProducts(string appReceipt)
        {
            var results = new List<TransactionInfo>();
            if (string.IsNullOrEmpty(appReceipt))
                return results;

            try
            {
                XDocument doc = XDocument.Parse(appReceipt);
                if (doc.Root == null)
                    return results;

                foreach (XElement elem in doc.Descendants())
                {
                    if (!string.Equals(elem.Name.LocalName, "ProductReceipt", StringComparison.OrdinalIgnoreCase))
                        continue;

                    XAttribute prodAttr = elem.Attribute("ProductId");
                    XAttribute idAttr = elem.Attribute("Id");
                    if (prodAttr != null && !string.IsNullOrEmpty(prodAttr.Value))
                    {
                        results.Add(new TransactionInfo
                        {
                            productId = prodAttr.Value,
                            transactionId = idAttr != null ? idAttr.Value : string.Empty,
                        });
                    }
                }
            }
            catch
            {
                // Malformed XML returns empty list rather than crashing store receipt sync.
            }

            return results;
        }
    }

    public class Factory
    {
        public Factory() { }

        public static IWindowsIAP Create(bool mocked)
        {
            return new WinRTStore(mocked);
        }
    }

    internal sealed class WinRTStore : IWindowsIAP
    {
        private readonly bool m_Mocked;
        private readonly List<WinProductDescription> m_DummyProducts = new List<WinProductDescription>();
        private IWindowsIAPCallback m_Callback;

        public WinRTStore(bool mocked)
        {
            m_Mocked = mocked;
        }

        public void BuildDummyProducts(List<WinProductDescription> products)
        {
            m_DummyProducts.Clear();
            if (products != null)
                m_DummyProducts.AddRange(products);
        }

        public void Initialize(IWindowsIAPCallback callback)
        {
            m_Callback = callback;
        }

        public void RetrieveProducts(bool retryIfOffline)
        {
            m_Callback?.OnProductListReceived(m_DummyProducts.ToArray());
        }

        public void Purchase(string productId)
        {
            if (m_Callback == null)
                return;

            string txId = Guid.NewGuid().ToString();
            string receipt = "<Receipt Version=\"1.0\"><ProductReceipt Id=\"" + txId + "\" ProductId=\"" + (productId ?? string.Empty) + "\" /></Receipt>";
            m_Callback.OnPurchaseSucceeded(productId, receipt, txId);
        }

        public void FinaliseTransaction(string transactionId) { }
    }
}
