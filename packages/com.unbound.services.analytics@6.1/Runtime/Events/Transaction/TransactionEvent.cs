// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System.Collections.Generic;
using Unity.Services.Analytics.Internal;
using UnityEngine;

namespace Unity.Services.Analytics
{
    public class TransactionItem
    {
        public long ItemAmount;
        public string ItemName;
        public string ItemType;

        public TransactionItem()
        {
        }
    }

    public class TransactionRealCurrency
    {
        public long RealCurrencyAmount;
        public string RealCurrencyType;

        public TransactionRealCurrency()
        {
        }
    }

    public class TransactionVirtualCurrency
    {
        public long VirtualCurrencyAmount;
        public string VirtualCurrencyName;
        public VirtualCurrencyType VirtualCurrencyType;

        public TransactionVirtualCurrency()
        {
        }
    }

    public class TransactionEvent : Event
    {
        private const string ParamPaymentCountry = "paymentCountry";
        private const string ParamProductId = "productID";
        private const string ParamStoreId = "storeID";
        private const string ParamStoreItemId = "storeItemID";
        private const string ParamStoreItemSkuId = "storeItemSkuID";
        private const string ParamStoreSourceId = "storeSourceID";
        private const string ParamTransactionId = "transactionID";
        private const string ParamTransactionName = "transactionName";
        private const string ParamTransactionReceipt = "transactionReceipt";
        private const string ParamTransactionReceiptSignature = "transactionReceiptSignature";
        private const string ParamTransactionServer = "transactionServer";
        private const string ParamTransactionType = "transactionType";
        private const string ParamTransactorId = "transactorID";

        public TransactionEvent()
            : this("transaction")
        {
        }

        protected internal TransactionEvent(string name)
            : base(name)
        {
            ReceivedItems = new List<TransactionItem>();
            SpentItems = new List<TransactionItem>();
            ReceivedVirtualCurrencies = new List<TransactionVirtualCurrency>();
            SpentVirtualCurrencies = new List<TransactionVirtualCurrency>();
        }

        public string PaymentCountry
        {
            set => SetParameter(ParamPaymentCountry, value);
        }

        public string ProductId
        {
            set => SetParameter(ParamProductId, value);
        }

        public List<TransactionItem> ReceivedItems { get; }

        public TransactionRealCurrency ReceivedRealCurrency { get; set; }

        public List<TransactionVirtualCurrency> ReceivedVirtualCurrencies { get; }

        public List<TransactionItem> SpentItems { get; }

        public TransactionRealCurrency SpentRealCurrency { get; set; }

        public List<TransactionVirtualCurrency> SpentVirtualCurrencies { get; }

        public string StoreId
        {
            set => SetParameter(ParamStoreId, value);
        }

        public string StoreItemId
        {
            set => SetParameter(ParamStoreItemId, value);
        }

        public string StoreItemSkuId
        {
            set => SetParameter(ParamStoreItemSkuId, value);
        }

        public string StoreSourceId
        {
            set => SetParameter(ParamStoreSourceId, value);
        }

        public string TransactionId
        {
            set => SetParameter(ParamTransactionId, value);
        }

        public string TransactionName
        {
            set => SetParameter(ParamTransactionName, value);
        }

        public string TransactionReceipt
        {
            set => SetParameter(ParamTransactionReceipt, value);
        }

        public string TransactionReceiptSignature
        {
            set => SetParameter(ParamTransactionReceiptSignature, value);
        }

        public TransactionServer TransactionServer
        {
            set => SetParameter(ParamTransactionServer, FormatServer(value));
        }

        public TransactionType TransactionType
        {
            set => SetParameter(ParamTransactionType, FormatType(value));
        }

        public string TransactorID
        {
            set => SetParameter(ParamTransactorId, value);
        }

        public override void Validate()
        {
            base.Validate();

            if (!ParameterHasBeenSet(ParamTransactionName))
            {
                Debug.LogWarning("Required parameter 'TransactionName' was not set on TransactionEvent.");
            }

            if (!ParameterHasBeenSet(ParamTransactionType))
            {
                Debug.LogWarning("Required parameter 'TransactionType' was not set on TransactionEvent.");
            }
        }

        public override void Reset()
        {
            ReceivedItems.Clear();
            SpentItems.Clear();
            ReceivedVirtualCurrencies.Clear();
            SpentVirtualCurrencies.Clear();
            ReceivedRealCurrency = null;
            SpentRealCurrency = null;
            base.Reset();
        }

        internal override void SerializeParameters(BufferX writer)
        {
            base.SerializeParameters(writer);

            if (ReceivedRealCurrency != null || ReceivedItems.Count > 0 || ReceivedVirtualCurrencies.Count > 0)
            {
                writer.WriteProductBundle("productsReceived", ReceivedRealCurrency, ReceivedItems, ReceivedVirtualCurrencies);
            }

            if (SpentRealCurrency != null || SpentItems.Count > 0 || SpentVirtualCurrencies.Count > 0)
            {
                writer.WriteProductBundle("productsSpent", SpentRealCurrency, SpentItems, SpentVirtualCurrencies);
            }
        }

        private static string FormatServer(TransactionServer server)
        {
            switch (server)
            {
                case TransactionServer.APPLE: return "APPLE";
                case TransactionServer.AMAZON: return "AMAZON";
                case TransactionServer.GOOGLE: return "GOOGLE";
                case TransactionServer.VALVE: return "VALVE";
                default: return "APPLE";
            }
        }

        private static string FormatType(TransactionType type)
        {
            switch (type)
            {
                case TransactionType.INVALID: return "INVALID";
                case TransactionType.SALE: return "SALE";
                case TransactionType.PURCHASE: return "PURCHASE";
                case TransactionType.TRADE: return "TRADE";
                default: return "INVALID";
            }
        }

        internal static string FormatVirtualCurrencyType(VirtualCurrencyType type)
        {
            switch (type)
            {
                case VirtualCurrencyType.GRIND: return "GRIND";
                case VirtualCurrencyType.PREMIUM: return "PREMIUM";
                case VirtualCurrencyType.PREMIUM_GRIND: return "PREMIUM_GRIND";
                default: return "GRIND";
            }
        }
    }
}
