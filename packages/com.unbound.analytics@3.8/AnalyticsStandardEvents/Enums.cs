// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Text;

namespace UnityEngine.Analytics
{
    [EnumCase(EnumCase.Styles.Snake)]
    public enum AcquisitionSource
    {
        None = 0,
        Store = 1,
        Earned = 2,
        Promotion = 3,
        Gift = 4,
        RewardedAd = 5,
        TimedReward = 6,
        SocialReward = 7
    }

    [EnumCase(EnumCase.Styles.Snake)]
    public enum AcquisitionType
    {
        Soft = 0,
        Premium = 1
    }

    [EnumCase(EnumCase.Styles.Lower)]
    public enum AdvertisingNetwork
    {
        None = 0,
        Aarki = 1,
        AdAction = 2,
        AdapTv = 3,
        Adcash = 4,
        AdColony = 5,
        AdMob = 6,
        AerServ = 7,
        Airpush = 8,
        Altrooz = 9,
        Ampush = 10,
        AppleSearch = 11,
        AppLift = 12,
        AppLovin = 13,
        Appnext = 14,
        AppNexus = 15,
        Appoday = 16,
        Appodeal = 17,
        AppsUnion = 18,
        Avazu = 19,
        BlueStacks = 20,
        Chartboost = 21,
        ClickDealer = 22,
        CPAlead = 23,
        CrossChannel = 24,
        CrossInstall = 25,
        Epom = 26,
        Facebook = 27,
        Fetch = 28,
        Fiksu = 29,
        Flurry = 30,
        Fuse = 31,
        Fyber = 32,
        Glispa = 33,
        Google = 34,
        GrowMobile = 35,
        HeyZap = 36,
        HyperMX = 37,
        Iddiction = 38,
        IndexExchange = 39,
        InMobi = 40,
        Instagram = 41,
        Instal = 42,
        Ipsos = 43,
        IronSource = 44,
        Jirbo = 45,
        Kimia = 46,
        Leadbolt = 47,
        Liftoff = 48,
        Manage = 49,
        Matomy = 50,
        MediaBrix = 51,
        MillenialMedia = 52,
        Minimob = 53,
        MobAir = 54,
        MobileCore = 55,
        Mobobeat = 56,
        Mobusi = 57,
        Mobvista = 58,
        MoPub = 59,
        Motive = 60,
        Msales = 61,
        NativeX = 62,
        OpenX = 63,
        Pandora = 64,
        PropellerAds = 65,
        Revmob = 66,
        RubiconProject = 67,
        SiriusAd = 68,
        Smaato = 69,
        SponsorPay = 70,
        SpotXchange = 71,
        StartApp = 72,
        Tapjoy = 73,
        Taptica = 74,
        Tremor = 75,
        TrialPay = 76,
        Twitter = 77,
        UnityAds = 78,
        Vungle = 79,
        Yeahmobi = 80,
        YuMe = 81
    }

    [EnumCase(EnumCase.Styles.Lower)]
    public enum AuthorizationNetwork
    {
        None = 0,
        Internal = 1,
        Facebook = 2,
        Twitter = 3,
        Google = 4,
        GameCenter = 5
    }

    [EnumCase(EnumCase.Styles.Snake)]
    public enum ScreenName
    {
        None = 0,
        MainMenu = 1,
        Settings = 2,
        Map = 3,
        Lose = 4,
        Win = 5,
        Credits = 6,
        Title = 7,
        IAPPromo = 8,
        CrossPromo = 9,
        FeaturePromo = 10,
        Hint = 11,
        Pause = 12,
        Inventory = 13,
        Leaderboard = 14,
        Achievements = 15,
        Lobby = 16
    }

    [EnumCase(EnumCase.Styles.Snake)]
    public enum ShareType
    {
        None = 0,
        TextOnly = 1,
        Image = 2,
        Video = 3,
        Invite = 4,
        Achievement = 5
    }

    [EnumCase(EnumCase.Styles.Lower)]
    public enum SocialNetwork
    {
        None = 0,
        Facebook = 1,
        Twitter = 2,
        Instagram = 3,
        GooglePlus = 4,
        Pinterest = 5,
        WeChat = 6,
        SinaWeibo = 7,
        TencentWeibo = 8,
        QQ = 9,
        Zhihu = 10,
        VK = 11,
        OK_ru = 12
    }

    [EnumCase(EnumCase.Styles.Snake)]
    public enum StoreType
    {
        Soft = 0,
        Premium = 1
    }

    internal static class StandardEnumLookup
    {
        internal static readonly string[] AcquisitionTypeNames = BuildTable(typeof(AcquisitionType), EnumCase.Styles.Snake);
        internal static readonly string[] AdvertisingNetworkNames = BuildTable(typeof(AdvertisingNetwork), EnumCase.Styles.Lower);
        internal static readonly string[] AuthorizationNetworkNames = BuildTable(typeof(AuthorizationNetwork), EnumCase.Styles.Lower);
        internal static readonly string[] ScreenNameNames = BuildTable(typeof(ScreenName), EnumCase.Styles.Snake);
        internal static readonly string[] ShareTypeNames = BuildTable(typeof(ShareType), EnumCase.Styles.Snake);
        internal static readonly string[] SocialNetworkNames = BuildTable(typeof(SocialNetwork), EnumCase.Styles.Lower);
        internal static readonly string[] StoreTypeNames = BuildTable(typeof(StoreType), EnumCase.Styles.Snake);

        internal static string FormatName(string name, EnumCase.Styles style)
        {
            if (string.IsNullOrEmpty(name))
                return string.Empty;

            switch (style)
            {
                case EnumCase.Styles.Lower:
                    return name.ToLowerInvariant();
                case EnumCase.Styles.Snake:
                    return ToSnakeCase(name);
                default:
                    return name;
            }
        }

        internal static string ToSnakeCase(string input)
        {
            var sb = new StringBuilder(input.Length + 4);
            for (int i = 0; i < input.Length; i++)
            {
                char c = input[i];
                if (char.IsUpper(c))
                {
                    if (i > 0 && input[i - 1] != '_')
                    {
                        bool prevUpper = char.IsUpper(input[i - 1]);
                        bool nextLower = (i + 1 < input.Length) && char.IsLower(input[i + 1]);
                        if (!prevUpper || nextLower)
                            sb.Append('_');
                    }
                    sb.Append(char.ToLowerInvariant(c));
                }
                else
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        private static string[] BuildTable(Type enumType, EnumCase.Styles style)
        {
            string[] rawNames = Enum.GetNames(enumType);
            string[] table = new string[rawNames.Length];
            for (int i = 0; i < rawNames.Length; i++)
                table[i] = FormatName(rawNames[i], style);
            return table;
        }

        internal static string Format(AcquisitionType value)
        {
            int idx = (int)value;
            return (uint)idx < (uint)AcquisitionTypeNames.Length
                ? AcquisitionTypeNames[idx]
                : FormatName(value.ToString(), EnumCase.Styles.Snake);
        }

        internal static string Format(AdvertisingNetwork value)
        {
            int idx = (int)value;
            return (uint)idx < (uint)AdvertisingNetworkNames.Length
                ? AdvertisingNetworkNames[idx]
                : FormatName(value.ToString(), EnumCase.Styles.Lower);
        }

        internal static string Format(AuthorizationNetwork value)
        {
            int idx = (int)value;
            return (uint)idx < (uint)AuthorizationNetworkNames.Length
                ? AuthorizationNetworkNames[idx]
                : FormatName(value.ToString(), EnumCase.Styles.Lower);
        }

        internal static string Format(ScreenName value)
        {
            int idx = (int)value;
            return (uint)idx < (uint)ScreenNameNames.Length
                ? ScreenNameNames[idx]
                : FormatName(value.ToString(), EnumCase.Styles.Snake);
        }

        internal static string Format(ShareType value)
        {
            int idx = (int)value;
            return (uint)idx < (uint)ShareTypeNames.Length
                ? ShareTypeNames[idx]
                : FormatName(value.ToString(), EnumCase.Styles.Snake);
        }

        internal static string Format(SocialNetwork value)
        {
            int idx = (int)value;
            return (uint)idx < (uint)SocialNetworkNames.Length
                ? SocialNetworkNames[idx]
                : FormatName(value.ToString(), EnumCase.Styles.Lower);
        }

        internal static string Format(StoreType value)
        {
            int idx = (int)value;
            return (uint)idx < (uint)StoreTypeNames.Length
                ? StoreTypeNames[idx]
                : FormatName(value.ToString(), EnumCase.Styles.Snake);
        }
    }
}
