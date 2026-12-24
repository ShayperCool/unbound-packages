// Clean-room Unbound implementation of IAPConfigurationHelper (MIT License)

using System.Collections.Generic;

namespace UnityEngine.Purchasing
{
    public static class IAPConfigurationHelper
    {
        public static void PopulateConfigurationBuilder(ref ConfigurationBuilder builder, ProductCatalog catalog)
        {
            if (builder == null || catalog == null)
                return;

            foreach (ProductCatalogItem product in catalog.allValidProducts)
            {
                IDs storeIDs = null;
                if (product.allStoreIDs != null && product.allStoreIDs.Count > 0)
                {
                    storeIDs = new IDs();
                    foreach (StoreID storeID in product.allStoreIDs)
                    {
                        if (storeID != null && !string.IsNullOrEmpty(storeID.store) && !string.IsNullOrEmpty(storeID.id))
                            storeIDs.Add(storeID.id, storeID.store);
                    }
                }

                List<PayoutDefinition> payouts = null;
                if (product.Payouts != null && product.Payouts.Count > 0)
                {
                    payouts = new List<PayoutDefinition>(product.Payouts.Count);
                    for (int i = 0; i < product.Payouts.Count; i++)
                    {
                        ProductCatalogPayout cp = product.Payouts[i];
                        if (cp == null) continue;
                        payouts.Add(new PayoutDefinition(cp.typeString, cp.subtype, cp.quantity, cp.data));
                    }
                }

                builder.AddProduct(product.id, product.type, storeIDs, payouts);
            }
        }
    }
}
