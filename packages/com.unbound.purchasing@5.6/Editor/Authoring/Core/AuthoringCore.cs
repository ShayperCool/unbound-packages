// Clean-room Unbound implementation of UnityEditor.Purchasing.Editor.Authoring.Core (MIT License)

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;
using Unity.Services.DeploymentApi.Editor;
using UnityEditor.Purchasing.Editor.Authoring.Core.Model;

[assembly: InternalsVisibleTo("UnityEditor.Purchasing.Authoring")]

namespace UnityEditor.Purchasing.Editor.Authoring.Core.Logger
{
    public interface ILogger
    {
        void LogVerbose(object message);
        void LogInfo(object message);
        void LogWarning(object message);
        void LogError(object message);
    }
}

namespace UnityEditor.Purchasing.Editor.Authoring.Core.Service
{
    public interface ILiveContentConfigClient
    {
        Task Initialize(string environmentId, string projectId, CancellationToken cancellationToken);
        Task<List<CatalogItem>> List(CancellationToken cancellationToken);
        Task<CatalogItem> Get(string catalogListingId, CancellationToken cancellationToken);
        Task Upsert(CatalogItem catalogItem, CancellationToken cancellationToken);
        Task Delete(CatalogItem catalogItem, CancellationToken cancellationToken);
    }
}

namespace UnityEditor.Purchasing.Editor.Authoring.Core
{
    public enum ProductType
    {
        Consumable = 0,
        NonConsumable = 1,
        Subscription = 2,
        Unknown = 3,
    }

    public enum ProductTypeDto
    {
        Consumable = 0,
        NonConsumable = 1,
        Subscription = 2,
        NonConsumable2 = 3,
        Unknown = 4,
    }

    public enum PromotionTypeDto
    {
        Sale = 0,
        Bonus = 1,
        Limited = 2,
    }

    public enum PurchaseLimitPeriodDto
    {
        Hour = 0,
        Day = 1,
        Month = 2,
    }

    public enum StoreId
    {
        Apple = 0,
        Google = 1,
        XboxStore = 2,
        MacAppStore = 3,
    }

    public enum StoreIdDto
    {
        Apple = 0,
        Google = 1,
        XboxStore = 2,
        MacAppStore = 3,
    }

    public enum TranslationLocale
    {
        af_ZA = 0, sq_SQ = 1, am_ET = 2, ar_AE = 3, hy_AM = 4, az_AZ = 5, bn_BD = 6, eu_ES = 7,
        be_BY = 8, bg_BG = 9, my_MM = 10, ca_CA = 11, zh_HK = 12, zh_CN = 13, zh_TW = 14, hr_HR = 15,
        cs_CZ = 16, da_DK = 17, nl_NL = 18, en_AU = 19, en_CA = 20, en_US = 21, en_GB = 22, en_IN = 23,
        en_SG = 24, en_ZA = 25, et_EE = 26, fil_FIL = 27, fi_FI = 28, fr_CA = 29, fr_FR = 30, gl_ES = 31,
        ka_GE = 32, de_DE = 33, el_GR = 34, gu_IN = 35, iw_IL = 36, hi_IN = 37, hu_HU = 38, is_IS = 39,
        id_ID = 40, it_IT = 41, ja_JP = 42, kn_IN = 43, kk_KZ = 44, km_KH = 45, ko_KR = 46, ky_KG = 47,
        lo_LA = 48, lv_LV = 49, lt_LT = 50, mk_MK = 51, ms_MY = 52, ms_MS = 53, ml_IN = 54, mr_IN = 55,
        mn_MN = 56, ne_NP = 57, no_NO = 58, fa_FA = 59, fa_AE = 60, fa_AF = 61, fa_IR = 62, pl_PL = 63,
        pt_BR = 64, pt_PT = 65, pa_IN = 66, ro_RO = 67, rm_CH = 68, ru_RU = 69, sr_RS = 70, si_LK = 71,
        sk_SK = 72, sl_SI = 73, es_419 = 74, es_ES = 75, es_MX = 76, es_US = 77, sw_KE = 78, sv_SE = 79,
        ta_IN = 80, te_IN = 81, th_TH = 82, tr_TR = 83, uk_UA = 84, ur_UZ = 85, vi_VN = 86, zu_ZA = 87,
    }

    [DataContract]
    [Serializable]
    public class HdImageDto
    {
        [DataMember(Name = "url")]
        public string Url;

        [DataMember(Name = "altText")]
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string AltText;

        public HdImageDto() { }
    }

    [DataContract]
    [Serializable]
    public class PricingDetailsDto
    {
        [DataMember(Name = "currencyCode")]
        public string CurrencyCode;

        [DataMember(Name = "amount")]
        public long Amount;

        [DataMember(Name = "webshopPrice")]
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        [NonSerialized]
        public long? WebshopPrice;

        public PricingDetailsDto() { }
    }

    [DataContract]
    [Serializable]
    public class ProductBadgeDto
    {
        [DataMember(Name = "text")]
        public string Text;

        [DataMember(Name = "imageUrl")]
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string ImageUrl;

        public ProductBadgeDto() { }
    }

    [DataContract]
    [Serializable]
    public class ProductDetailsDto
    {
        [DataMember(Name = "title")]
        public string Title;

        [DataMember(Name = "description")]
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string Description;

        [DataMember(Name = "language")]
        [JsonConverter(typeof(StringEnumConverter))]
        public TranslationLocale Language;

        [DataMember(Name = "subtitle")]
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string Subtitle;

        [DataMember(Name = "badge")]
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public ProductBadgeDto Badge;

        public ProductDetailsDto() { }
    }

    [DataContract]
    [Serializable]
    public class PromotionDto
    {
        [DataMember(Name = "type")]
        [JsonConverter(typeof(StringEnumConverter))]
        public PromotionTypeDto Type;

        [DataMember(Name = "startsAt")]
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        [NonSerialized]
        public DateTimeOffset? StartsAt;

        [DataMember(Name = "endsAt")]
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        [NonSerialized]
        public DateTimeOffset? EndsAt;

        public PromotionDto() { }
    }

    [DataContract]
    [Serializable]
    public class PurchaseLimitDto
    {
        [DataMember(Name = "count")]
        public int Count;

        [DataMember(Name = "period")]
        [JsonConverter(typeof(StringEnumConverter))]
        public PurchaseLimitPeriodDto Period;

        public PurchaseLimitDto() { }
    }

    [DataContract]
    [Serializable]
    public class StoreIdOverrideDto
    {
        [DataMember(Name = "store")]
        [JsonConverter(typeof(StringEnumConverter))]
        public StoreIdDto Store;

        [DataMember(Name = "value")]
        public string Value;

        public StoreIdOverrideDto() { }
    }

    [DataContract]
    public class CatalogItemDto
    {
        public string uSku { get; set; }
        public ProductTypeDto ProductType { get; set; }
        public List<ProductDetailsDto> ProductDetails { get; set; } = new List<ProductDetailsDto>();
        public List<PricingDetailsDto> PricingDetails { get; set; } = new List<PricingDetailsDto>();
        public string ImageUrl { get; set; }
        public List<StoreIdOverrideDto> StoreIdOverrides { get; set; } = new List<StoreIdOverrideDto>();
        public List<string> Categories { get; set; } = new List<string>();
        public List<HdImageDto> HdImages { get; set; } = new List<HdImageDto>();
        public PromotionDto Promotion { get; set; }
        public PurchaseLimitDto PurchaseLimit { get; set; }
        public IList<string> Schemas { get; set; } = new List<string>();
        public JObject Metadata { get; set; }

        public CatalogItemDto() { }
    }

    public static class CatalogItemDtoExtensions
    {
        public static PricingDetailsDto ToDto(this PricingDetails pd)
        {
            if (pd == null) return null;
            return new PricingDetailsDto
            {
                CurrencyCode = pd.CurrencyCode,
                Amount = (long)Math.Round(pd.Amount * 100.0),
                WebshopPrice = pd.IsWebshopPriceSet ? (long?)Math.Round(pd.WebshopPrice * 100.0) : null,
            };
        }

        public static PricingDetails ToPricingDetails(this PricingDetailsDto pd)
        {
            if (pd == null) return null;
            return new PricingDetails
            {
                CurrencyCode = pd.CurrencyCode,
                Amount = pd.Amount / 100.0,
                WebshopPrice = pd.WebshopPrice.HasValue ? pd.WebshopPrice.Value / 100.0 : 0.0,
            };
        }

        public static CatalogItemDto ToDto(this CatalogItem item)
        {
            if (item == null) return null;
            var dto = new CatalogItemDto
            {
                uSku = item.uSku,
                ProductType = (ProductTypeDto)(int)item.ProductType,
                ImageUrl = item.ImageUrl,
                Categories = item.Categories != null ? new List<string>(item.Categories) : new List<string>(),
            };
            if (item.PricingDetails != null)
            {
                for (int i = 0; i < item.PricingDetails.Count; i++)
                    dto.PricingDetails.Add(item.PricingDetails[i].ToDto());
            }
            return dto;
        }

        public static CatalogItem ToCatalogItem(this CatalogItemDto dto)
        {
            if (dto == null) return null;
            var item = new CatalogItem
            {
                uSku = dto.uSku,
                ProductType = dto.ProductType == ProductTypeDto.NonConsumable2 ? ProductType.NonConsumable : (ProductType)(int)dto.ProductType,
                ImageUrl = dto.ImageUrl,
                Categories = dto.Categories != null ? new List<string>(dto.Categories) : new List<string>(),
            };
            if (dto.PricingDetails != null)
            {
                for (int i = 0; i < dto.PricingDetails.Count; i++)
                    item.PricingDetails.Add(dto.PricingDetails[i].ToPricingDetails());
            }
            return item;
        }

        public static bool ContentEquals(this CatalogItem item, CatalogItem other)
        {
            if (ReferenceEquals(item, other)) return true;
            if (item == null || other == null) return false;
            return string.Equals(item.uSku, other.uSku, StringComparison.Ordinal) &&
                   item.ProductType == other.ProductType &&
                   string.Equals(item.ImageUrl, other.ImageUrl, StringComparison.Ordinal);
        }

        public static void PreserveRoundTripFields(this CatalogItemDto dto, CatalogItemDto source)
        {
            if (dto == null || source == null) return;
            if (dto.Metadata == null) dto.Metadata = source.Metadata;
            if (dto.Schemas == null || dto.Schemas.Count == 0) dto.Schemas = source.Schemas;
        }
    }
}

namespace UnityEditor.Purchasing.Editor.Authoring.Core.Model
{
    [Serializable]
    internal class DeploymentItemBase { }

    [Serializable]
    internal class CatalogEntryDeploymentItem : DeploymentItemBase { }

    [Serializable]
    internal class RoutingDeploymentItem : DeploymentItemBase { }

    public enum PromotionType
    {
        None = 0,
        Sale = 1,
        Bonus = 2,
        Limited = 3,
    }

    public enum PurchaseLimitPeriod
    {
        None = 0,
        Hour = 1,
        Day = 2,
        Month = 3,
    }

    [DataContract]
    [Serializable]
    public class HdImage
    {
        [DataMember(Name = "url")]
        public string Url;

        [DataMember(Name = "altText")]
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string AltText;

        public HdImage() { }
        public HdImage(HdImage other)
        {
            if (other == null) return;
            Url = other.Url;
            AltText = other.AltText;
        }
    }

    [DataContract]
    [Serializable]
    public class PricingDetails
    {
        public const double WebshopPriceUnsetThreshold = 0.001;

        [DataMember(Name = "currencyCode")]
        public string CurrencyCode;

        [DataMember(Name = "amount")]
        public double Amount;

        [DataMember(Name = "webshopPrice")]
        public double WebshopPrice;

        public bool IsWebshopPriceSet => WebshopPrice >= WebshopPriceUnsetThreshold;

        public PricingDetails() { }
        public PricingDetails(PricingDetails other)
        {
            if (other == null) return;
            CurrencyCode = other.CurrencyCode;
            Amount = other.Amount;
            WebshopPrice = other.WebshopPrice;
        }

        public bool ShouldSerializeWebshopPrice() => IsWebshopPriceSet;
    }

    [DataContract]
    [Serializable]
    public class ProductBadge
    {
        [DataMember(Name = "text")]
        public string Text;

        [DataMember(Name = "imageUrl")]
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string ImageUrl;

        public ProductBadge() { }
        public ProductBadge(ProductBadge other)
        {
            if (other == null) return;
            Text = other.Text;
            ImageUrl = other.ImageUrl;
        }
    }

    [DataContract]
    [Serializable]
    public class ProductDetails
    {
        [DataMember(Name = "title")]
        public string Title;

        [DataMember(Name = "description")]
        public string Description;

        [DataMember(Name = "language")]
        [JsonConverter(typeof(StringEnumConverter))]
        public TranslationLocale Language = TranslationLocale.en_US;

        [DataMember(Name = "subtitle")]
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string Subtitle;

        [DataMember(Name = "badge")]
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public ProductBadge Badge;

        public ProductDetails() { }
        public ProductDetails(ProductDetails other)
        {
            if (other == null) return;
            Title = other.Title;
            Description = other.Description;
            Language = other.Language;
            Subtitle = other.Subtitle;
            Badge = other.Badge != null ? new ProductBadge(other.Badge) : null;
        }
    }

    [DataContract]
    [Serializable]
    public class Promotion
    {
        [DataMember(Name = "type")]
        [JsonConverter(typeof(StringEnumConverter))]
        public PromotionType Type;

        [DataMember(Name = "startsAt")]
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        [NonSerialized]
        public DateTimeOffset? StartsAt;

        [DataMember(Name = "endsAt")]
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        [NonSerialized]
        public DateTimeOffset? EndsAt;

        public Promotion() { }
        public Promotion(Promotion other)
        {
            if (other == null) return;
            Type = other.Type;
            StartsAt = other.StartsAt;
            EndsAt = other.EndsAt;
        }
    }

    [DataContract]
    [Serializable]
    public class PurchaseLimit
    {
        [DataMember(Name = "period")]
        [JsonConverter(typeof(StringEnumConverter))]
        public PurchaseLimitPeriod Period;

        [DataMember(Name = "count")]
        public int Count;

        public bool IsSet => Period != PurchaseLimitPeriod.None && Count > 0;

        public PurchaseLimit() { }
        public PurchaseLimit(PurchaseLimit other)
        {
            if (other == null) return;
            Period = other.Period;
            Count = other.Count;
        }
    }

    [DataContract]
    [Serializable]
    public class StoreIdOverride
    {
        [DataMember(Name = "store")]
        [JsonConverter(typeof(StringEnumConverter))]
        public StoreId Store;

        [DataMember(Name = "value")]
        public string Value;

        public StoreIdOverride() { }
        public StoreIdOverride(StoreIdOverride other)
        {
            if (other == null) return;
            Store = other.Store;
            Value = other.Value;
        }
    }

    [DataContract]
    [Serializable]
    public class WebshopCategory
    {
        [DataMember(Name = "id")]
        public string Id;

        [DataMember(Name = "name")]
        [NonSerialized]
        public Dictionary<string, string> Name = new Dictionary<string, string>();

        public WebshopCategory() { }
    }

    [DataContract]
    public class WebshopCategories
    {
        public List<WebshopCategory> Categories { get; set; } = new List<WebshopCategory>();

        public WebshopCategories() { }
    }

    [DataContract]
    public class CatalogItem
    {
        public const string ValidationStateType = "ValidationError";

        public string CatalogListingId { get; set; }
        public string uSku { get; set; }
        public ProductType ProductType { get; set; }
        public List<ProductDetails> ProductDetails { get; set; } = new List<ProductDetails>();
        public List<PricingDetails> PricingDetails { get; set; } = new List<PricingDetails>();
        public string ImageUrl { get; set; }
        public bool IsWebshopAvailable { get; set; }
        public List<string> Categories { get; set; } = new List<string>();
        public List<HdImage> HdImages { get; set; } = new List<HdImage>();
        public Promotion Promotion { get; set; }
        public PurchaseLimit PurchaseLimit { get; set; }
        public List<StoreIdOverride> StoreIdOverrides { get; set; } = new List<StoreIdOverride>();
        public string Schema => "https://services.api.unity.com/purchasing/catalog/v1";

        public CatalogItem() { }

        public CatalogItem(CatalogItem catalogItem)
        {
            if (catalogItem == null) return;
            CatalogListingId = catalogItem.CatalogListingId;
            uSku = catalogItem.uSku;
            ProductType = catalogItem.ProductType;
            ImageUrl = catalogItem.ImageUrl;
            IsWebshopAvailable = catalogItem.IsWebshopAvailable;
            if (catalogItem.Categories != null) Categories = new List<string>(catalogItem.Categories);
            if (catalogItem.ProductDetails != null)
            {
                for (int i = 0; i < catalogItem.ProductDetails.Count; i++)
                    ProductDetails.Add(new ProductDetails(catalogItem.ProductDetails[i]));
            }
            if (catalogItem.PricingDetails != null)
            {
                for (int i = 0; i < catalogItem.PricingDetails.Count; i++)
                    PricingDetails.Add(new PricingDetails(catalogItem.PricingDetails[i]));
            }
            if (catalogItem.HdImages != null)
            {
                for (int i = 0; i < catalogItem.HdImages.Count; i++)
                    HdImages.Add(new HdImage(catalogItem.HdImages[i]));
            }
            if (catalogItem.StoreIdOverrides != null)
            {
                for (int i = 0; i < catalogItem.StoreIdOverrides.Count; i++)
                    StoreIdOverrides.Add(new StoreIdOverride(catalogItem.StoreIdOverrides[i]));
            }
            if (catalogItem.Promotion != null) Promotion = new Promotion(catalogItem.Promotion);
            if (catalogItem.PurchaseLimit != null) PurchaseLimit = new PurchaseLimit(catalogItem.PurchaseLimit);
        }

        public static CatalogItem CreateDefaultCatalog()
        {
            return new CatalogItem
            {
                uSku = "new_product",
                ProductType = ProductType.Consumable,
            };
        }

        public static List<CatalogItem> CreateDefaultCsvCatalog()
        {
            return new List<CatalogItem> { CreateDefaultCatalog() };
        }

        public string GetStoreIdOverride(StoreId store)
        {
            if (StoreIdOverrides == null) return null;
            for (int i = 0; i < StoreIdOverrides.Count; i++)
            {
                if (StoreIdOverrides[i].Store == store)
                    return StoreIdOverrides[i].Value;
            }
            return null;
        }

        public void SetStoreIdOverride(StoreId store, string value)
        {
            if (StoreIdOverrides == null) StoreIdOverrides = new List<StoreIdOverride>();
            for (int i = 0; i < StoreIdOverrides.Count; i++)
            {
                if (StoreIdOverrides[i].Store == store)
                {
                    if (string.IsNullOrEmpty(value)) StoreIdOverrides.RemoveAt(i);
                    else StoreIdOverrides[i].Value = value;
                    return;
                }
            }
            if (!string.IsNullOrEmpty(value))
                StoreIdOverrides.Add(new StoreIdOverride { Store = store, Value = value });
        }

        public bool ShouldSerializeStoreIdOverrides() => StoreIdOverrides != null && StoreIdOverrides.Count > 0;

        public IReadOnlyList<AssetState> Validate()
        {
            return Array.Empty<AssetState>();
        }
    }
}
