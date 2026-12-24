// Clean-room Unbound implementation of Unity.Purchasing.PaymentProviderService (MIT License)

using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace UnityEngine.Purchasing
{
    public enum ExternalPurchaseTokenType
    {
        Acquisition = 0,
        Services = 1,
        LinkOut = 2,
    }
}

namespace UnityEngine.Purchasing.PaymentProviders
{
    public enum PaymentProviderTokenStore
    {
        Apple = 0,
        Google = 1,
    }

    public class PaymentProviderToken
    {
        public PaymentProviderTokenStore Store { get; }
        public string Token { get; }
        public ExternalPurchaseTokenType? Type { get; }

        public PaymentProviderToken(
            PaymentProviderTokenStore store,
            string token,
            ExternalPurchaseTokenType? type = null)
        {
            Store = store;
            Token = token;
            Type = type;
        }
    }
}

namespace UnityEngine.Purchasing.PaymentProviderService
{
    internal enum CatalogProductType
    {
        Consumable = 0,
        NonConsumable = 1,
        Subscription = 2,
    }

    [Serializable]
    internal class CatalogStoreOverride
    {
        public string storeName;
        public string skuOverride;
    }

    [Serializable]
    internal class CatalogProductData
    {
        public string catalogListingId;
        public string unitySku;
        public CatalogProductType productType;
        public List<CatalogStoreOverride> storeOverrides = new List<CatalogStoreOverride>();
    }

    [Serializable]
    internal class ProductData
    {
        public string catalogListingId;
        public string unitySku;
        public string title;
        public string description;
        public string currency;
        public long priceInMicros;
        public string priceString;
        public string language;
    }
}

namespace UnityEngine.Purchasing.PaymentProviderService.Http
{
    [Serializable]
    internal class HttpException : Exception
    {
        [NonSerialized]
        public object Response;

        public HttpException() { }
        public HttpException(string message) : base(message) { }
        protected HttpException(SerializationInfo info, StreamingContext context) : base(info, context) { }
    }

    [Serializable]
    internal class HttpException<T> : HttpException
    {
        [NonSerialized]
        public T ActualError;

        public HttpException() { }
        public HttpException(string message) : base(message) { }
        protected HttpException(SerializationInfo info, StreamingContext context) : base(info, context) { }
    }

    [Serializable]
    internal class DeserializationException : Exception
    {
        public DeserializationException() { }
        public DeserializationException(string message) : base(message) { }
        protected DeserializationException(SerializationInfo info, StreamingContext context) : base(info, context) { }
    }

    [Serializable]
    internal class ResponseDeserializationException : Exception
    {
        [NonSerialized]
        public object response;

        public ResponseDeserializationException() { }
        public ResponseDeserializationException(string message) : base(message) { }
        protected ResponseDeserializationException(SerializationInfo info, StreamingContext context) : base(info, context) { }
    }
}
