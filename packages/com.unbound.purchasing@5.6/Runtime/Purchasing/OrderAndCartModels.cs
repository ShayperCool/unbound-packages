// Clean-room Unbound implementation of Order, Cart, Entitlement, and Retry models (MIT License)

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace UnityEngine.Purchasing
{
    public interface ICart
    {
        IReadOnlyList<CartItem> Items();
    }

    public class CartItem
    {
        public Product Product { get; }
        public int Quantity { get; }
        public string CatalogListingId { get; }

        public CartItem(Product product) : this(product, product?.definition?.catalogListingId, 1) { }
        public CartItem(Product product, int quantity) : this(product, product?.definition?.catalogListingId, quantity) { }

        public CartItem(Product product, string catalogListingId, int quantity = 1)
        {
            Product = product;
            CatalogListingId = catalogListingId ?? product?.definition?.catalogListingId ?? product?.definition?.id;
            Quantity = quantity;
        }

        public CartItem(Product product, CatalogListing catalogListing, int quantity = 1)
            : this(product, catalogListing?.id, quantity) { }

        public static implicit operator CartItem(Product product) => new CartItem(product);

        public override bool Equals(object obj)
        {
            if (ReferenceEquals(this, obj)) return true;
            if (obj is CartItem other)
            {
                return Equals(Product, other.Product) &&
                       Quantity == other.Quantity &&
                       string.Equals(CatalogListingId, other.CatalogListingId, StringComparison.Ordinal);
            }
            return false;
        }

        public override int GetHashCode()
        {
            int h = Product != null ? Product.GetHashCode() : 0;
            h = (h * 397) ^ Quantity;
            h = (h * 397) ^ (CatalogListingId != null ? StringComparer.Ordinal.GetHashCode(CatalogListingId) : 0);
            return h;
        }
    }

    public class Cart : ICart
    {
        private readonly List<CartItem> m_Items;

        public Cart(CartItem cartItem)
        {
            m_Items = new List<CartItem>(1);
            if (cartItem != null)
                m_Items.Add(cartItem);
        }

        public Cart(List<CartItem> cartItemList)
        {
            m_Items = cartItemList != null ? new List<CartItem>(cartItemList) : new List<CartItem>();
        }

        public void AddItem(CartItem item)
        {
            if (item != null)
                m_Items.Add(item);
        }

        public void RemoveItem(CartItem item)
        {
            m_Items.Remove(item);
        }

        public IReadOnlyList<CartItem> Items() => m_Items;

        public override bool Equals(object obj)
        {
            if (ReferenceEquals(this, obj)) return true;
            if (obj is Cart other && m_Items.Count == other.m_Items.Count)
            {
                for (int i = 0; i < m_Items.Count; i++)
                {
                    if (!Equals(m_Items[i], other.m_Items[i]))
                        return false;
                }
                return true;
            }
            return false;
        }

        public override int GetHashCode()
        {
            int h = m_Items.Count;
            for (int i = 0; i < m_Items.Count; i++)
                h = (h * 397) ^ (m_Items[i] != null ? m_Items[i].GetHashCode() : 0);
            return h;
        }
    }

    public interface ICartValidator
    {
        void Validate(ICart cart);
    }

    public class NonNullCartValidator : ICartValidator
    {
        public NonNullCartValidator() { }

        public void Validate(ICart cart)
        {
            if (cart == null || cart.Items() == null || cart.Items().Count == 0)
                throw new InvalidCartException("Cart cannot be null or empty.");
            var items = cart.Items();
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] == null || items[i].Product == null)
                    throw new InvalidCartItemException("Cart item or product cannot be null.");
            }
        }
    }

    public class SingleProductCartValidator : ICartValidator
    {
        public SingleProductCartValidator() { }

        public void Validate(ICart cart)
        {
            if (cart == null || cart.Items() == null || cart.Items().Count != 1)
                throw new InvalidCartException("Cart must contain exactly one product.");
        }
    }

    public class SingleQuantityCartValidator : ICartValidator
    {
        public SingleQuantityCartValidator() { }

        public void Validate(ICart cart)
        {
            if (cart == null || cart.Items() == null)
                throw new InvalidCartException("Cart cannot be null.");
            var items = cart.Items();
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] == null || items[i].Quantity != 1)
                    throw new InvalidCartItemException("Cart item quantity must be 1.");
            }
        }
    }

    public class AggregateCartValidator : ICartValidator
    {
        private readonly List<ICartValidator> m_Validators;

        public AggregateCartValidator(List<ICartValidator> cartValidators)
        {
            m_Validators = cartValidators ?? new List<ICartValidator>();
        }

        public AggregateCartValidator(params ICartValidator[] cartValidators)
        {
            m_Validators = cartValidators != null ? new List<ICartValidator>(cartValidators) : new List<ICartValidator>();
        }

        public void Validate(ICart cart)
        {
            for (int i = 0; i < m_Validators.Count; i++)
                m_Validators[i]?.Validate(cart);
        }
    }

    public class SingleProductSingleQuantityCartValidator : AggregateCartValidator
    {
        public SingleProductSingleQuantityCartValidator()
            : base(new NonNullCartValidator(), new SingleProductCartValidator(), new SingleQuantityCartValidator())
        {
        }
    }

    public interface IAppleOrderInfo
    {
        string AppReceipt { get; }
        Guid? AppAccountToken { get; set; }
        string OriginalTransactionID { get; set; }
        OwnershipType OwnershipType { get; set; }
        string StoreName { get; set; }
        string jwsRepresentation { get; set; }
    }

    public interface IGoogleOrderInfo
    {
        string OrderId { get; }
        string PurchaseToken { get; }
        string ObfuscatedAccountId { get; set; }
        string ObfuscatedProfileId { get; set; }
    }

    public interface IPaymentProvidersOrderInfo
    {
        string CustomReferenceId { get; }
        IReadOnlyDictionary<string, string> Metadata { get; }
    }

    public interface IPurchasedProductInfo
    {
        string productId { get; }
        SubscriptionInfo subscriptionInfo { get; }
    }

    public interface IOrderInfo
    {
        string Receipt { get; }
        string TransactionID { get; }
        DateTime? PurchaseDate => null;
        List<IPurchasedProductInfo> PurchasedProductInfo { get; set; }
        IAppleOrderInfo Apple { get; }
        IGoogleOrderInfo Google { get; }
        IPaymentProvidersOrderInfo PaymentProviders { get; }
    }

    internal sealed class PurchasedProductInfoImpl : IPurchasedProductInfo
    {
        public string productId { get; }
        public SubscriptionInfo subscriptionInfo { get; }

        public PurchasedProductInfoImpl(string productId, SubscriptionInfo subscriptionInfo = null)
        {
            this.productId = productId;
            this.subscriptionInfo = subscriptionInfo;
        }
    }

    internal sealed class OrderInfoImpl : IOrderInfo
    {
        public string Receipt { get; set; }
        public string TransactionID { get; set; }
        public DateTime? PurchaseDate { get; set; }
        public List<IPurchasedProductInfo> PurchasedProductInfo { get; set; } = new List<IPurchasedProductInfo>();
        public IAppleOrderInfo Apple { get; set; }
        public IGoogleOrderInfo Google { get; set; }
        public IPaymentProvidersOrderInfo PaymentProviders { get; set; }
    }

    public abstract class Order
    {
        public ICart CartOrdered { get; }
        public IOrderInfo Info { get; }
        public string StoreName { get; internal set; }

        protected Order(ICart cart, IOrderInfo info)
        {
            CartOrdered = cart;
            Info = info;
            if (cart != null)
            {
                var items = cart.Items();
                if (items != null && items.Count > 0 && items[0]?.Product != null)
                    StoreName = items[0].Product.StoreName;
            }
        }
    }

    public class PendingOrder : Order
    {
        public PendingOrder(ICart cart, IOrderInfo info) : base(cart, info) { }
    }

    public class ConfirmedOrder : Order
    {
        public ConfirmedOrder(ICart cart, IOrderInfo info) : base(cart, info) { }
    }

    public class DeferredOrder : Order
    {
        public DeferredOrder(ICart cart, IOrderInfo info) : base(cart, info) { }
    }

    public class FailedOrder : Order
    {
        public PurchaseFailureReason FailureReason { get; }
        public string Details { get; }

        public FailedOrder(ICart cart, PurchaseFailureReason reason, string details)
            : base(cart, new OrderInfoImpl())
        {
            FailureReason = reason;
            Details = details;
        }

        public FailedOrder(Order order, PurchaseFailureReason reason, string details)
            : base(order?.CartOrdered, order?.Info ?? new OrderInfoImpl())
        {
            StoreName = order?.StoreName;
            FailureReason = reason;
            Details = details;
        }
    }

    public class DeferredPaymentUntilRenewalDateOrder
    {
        public Order CurrentOrder { get; }
        public Product SubscriptionOrdered { get; }

        public DeferredPaymentUntilRenewalDateOrder(Order currentOrder, Product subscriptionOrdered)
        {
            CurrentOrder = currentOrder;
            SubscriptionOrdered = subscriptionOrdered;
        }
    }

    public class Orders
    {
        public IReadOnlyList<ConfirmedOrder> ConfirmedOrders { get; }
        public IReadOnlyList<PendingOrder> PendingOrders { get; }
        public IReadOnlyList<DeferredOrder> DeferredOrders { get; }

        public Orders(
            IReadOnlyList<ConfirmedOrder> confirmedOrders,
            IReadOnlyList<PendingOrder> pendingOrders,
            IReadOnlyList<DeferredOrder> deferredOrders)
        {
            ConfirmedOrders = confirmedOrders ?? Array.Empty<ConfirmedOrder>();
            PendingOrders = pendingOrders ?? Array.Empty<PendingOrder>();
            DeferredOrders = deferredOrders ?? Array.Empty<DeferredOrder>();
        }
    }

    public class Entitlement
    {
        public Product Product { get; internal set; }
        public Order Order { get; internal set; }
        public EntitlementStatus Status { get; internal set; }
        public string ErrorMessage { get; internal set; }

        internal Entitlement(Product product, Order order, EntitlementStatus status, string errorMessage = null)
        {
            Product = product;
            Order = order;
            Status = status;
            ErrorMessage = errorMessage;
        }
    }

    public interface IRetryableRequestFailureDescription
    {
        bool IsRetryable { get; }
        string Message { get; }
    }

    [Serializable]
    public class StoreConnectionFailureDescription : IRetryableRequestFailureDescription
    {
        public string message;
        public bool isRetryable;

        public string Message => message;
        public bool IsRetryable => isRetryable;

        public StoreConnectionFailureDescription(string message, bool isRetryable = false)
        {
            this.message = message;
            this.isRetryable = isRetryable;
        }
    }

    public class ProductFetchFailed
    {
        public List<ProductDefinition> FailedFetchProducts { get; }
        public string FailureReason { get; }

        internal ProductFetchFailed(List<ProductDefinition> failedFetchProducts, string failureReason)
        {
            FailedFetchProducts = failedFetchProducts ?? new List<ProductDefinition>();
            FailureReason = failureReason ?? string.Empty;
        }
    }

    [Serializable]
    public class ProductFetchFailureDescription : IRetryableRequestFailureDescription
    {
        public ProductFetchFailureReason reason;
        public string message;
        public bool isRetryable;

        public ProductFetchFailureReason Reason => reason;
        public string Message => message;
        public bool IsRetryable => isRetryable;

        public ProductFetchFailureDescription(ProductFetchFailureReason reason, string message, bool isRetryable = false)
        {
            this.reason = reason;
            this.message = message;
            this.isRetryable = isRetryable;
        }
    }

    [Serializable]
    public class PurchasesFetchFailureDescription
    {
        public PurchasesFetchFailureReason failureReason;
        public string message;

        public PurchasesFetchFailureReason FailureReason => failureReason;
        public string Message => message;

        public PurchasesFetchFailureDescription(PurchasesFetchFailureReason reason, string message)
        {
            failureReason = reason;
            this.message = message;
        }
    }

    public class PurchaseFailureDescription
    {
        public CartItem item { get; }
        public Product product => item?.Product;
        public PurchaseFailureReason reason { get; }
        public string message { get; }

        public PurchaseFailureDescription(CartItem item, PurchaseFailureReason reason, string message)
        {
            this.item = item;
            this.reason = reason;
            this.message = message;
        }
    }

    [Obsolete("This API is deprecated. Please upgrade to the new APIs introduced in IAP v5. For more information, visit the IAP manual: https://docs.unity.com/ugs/en-us/manual/iap/manual/upgrade-to-iap-v5", false)]
    public class PurchaseEventArgs
    {
        public Product purchasedProduct { get; }

        internal PurchaseEventArgs(Product product)
        {
            purchasedProduct = product;
        }
    }

    [Obsolete("This API is deprecated. Please upgrade to the new APIs introduced in IAP v5. For more information, visit the IAP manual: https://docs.unity.com/ugs/en-us/manual/iap/manual/upgrade-to-iap-v5", false)]
    public class PurchaseFailedEventArgs
    {
        public Product purchasedProduct { get; }
        public PurchaseFailureReason reason { get; }
        public string message { get; }

        internal PurchaseFailedEventArgs(Product product, PurchaseFailureReason reason, string message)
        {
            purchasedProduct = product;
            this.reason = reason;
            this.message = message;
        }
    }

    public interface IRetryPolicyInformation
    {
        int NumberOfAttempts { get; }
        float TimeSinceFirstAttempt { get; }
    }

    public struct RetryPolicyInformation : IRetryPolicyInformation
    {
        public int NumberOfAttempts { get; }
        public float TimeSinceFirstAttempt { get; }

        internal RetryPolicyInformation(int attempts, float elapsedSeconds)
        {
            NumberOfAttempts = attempts;
            TimeSinceFirstAttempt = elapsedSeconds;
        }
    }

    public interface IRetryPolicy
    {
        Task<bool> ShouldRetry(IRetryPolicyInformation info);
    }

    public class NoRetriesPolicy : IRetryPolicy
    {
        public NoRetriesPolicy() { }

        public virtual Task<bool> ShouldRetry(IRetryPolicyInformation info) => Task.FromResult(false);
    }

    public class MaximumNumberOfAttemptsRetryPolicy : IRetryPolicy
    {
        private readonly int m_MaxAttempts;

        public MaximumNumberOfAttemptsRetryPolicy(int maximumNumberOfAttempts)
        {
            m_MaxAttempts = maximumNumberOfAttempts;
        }

        public virtual Task<bool> ShouldRetry(IRetryPolicyInformation info)
        {
            return Task.FromResult(info != null && info.NumberOfAttempts < m_MaxAttempts);
        }
    }

    public class TimeLimitRetryPolicy : IRetryPolicy
    {
        private readonly float m_TimeLimit;

        public TimeLimitRetryPolicy(float timeLimit)
        {
            m_TimeLimit = timeLimit;
        }

        public virtual Task<bool> ShouldRetry(IRetryPolicyInformation info)
        {
            return Task.FromResult(info != null && info.TimeSinceFirstAttempt < m_TimeLimit);
        }
    }

    public class ExponentialBackOffRetryPolicy : IRetryPolicy
    {
        private readonly int m_BaseDelayMs;
        private readonly int m_MaxDelayMs;
        private readonly float m_Factor;

        public ExponentialBackOffRetryPolicy(int baseRetryDelay = 1000, int maxRetryDelay = 30000, float exponentialFactor = 2f)
        {
            m_BaseDelayMs = Math.Max(0, baseRetryDelay);
            m_MaxDelayMs = Math.Max(m_BaseDelayMs, maxRetryDelay);
            m_Factor = Math.Max(1f, exponentialFactor);
        }

        public virtual async Task<bool> ShouldRetry(IRetryPolicyInformation info)
        {
            int attempt = info != null ? Math.Max(0, info.NumberOfAttempts) : 0;
            double delay = m_BaseDelayMs * Math.Pow(m_Factor, attempt);
            int clamped = (int)Math.Min(delay, m_MaxDelayMs);
            if (clamped > 0)
                await Task.Delay(clamped);
            return true;
        }
    }

    public class AggregateRetryPolicy : IRetryPolicy
    {
        private readonly List<IRetryPolicy> m_Policies;

        public AggregateRetryPolicy(List<IRetryPolicy> retryPolicies)
        {
            m_Policies = retryPolicies ?? new List<IRetryPolicy>();
        }

        public AggregateRetryPolicy(params IRetryPolicy[] retryPolicies)
        {
            m_Policies = retryPolicies != null ? new List<IRetryPolicy>(retryPolicies) : new List<IRetryPolicy>();
        }

        public async Task<bool> ShouldRetry(IRetryPolicyInformation info)
        {
            for (int i = 0; i < m_Policies.Count; i++)
            {
                if (m_Policies[i] != null && !await m_Policies[i].ShouldRetry(info))
                    return false;
            }
            return true;
        }
    }
}
