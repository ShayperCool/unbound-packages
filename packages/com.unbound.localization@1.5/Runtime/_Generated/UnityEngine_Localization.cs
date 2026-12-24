// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Concurrent;
using System.Globalization;
using UnityEngine.Localization.Tables;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UIElements;

namespace UnityEngine.Localization
{
    public static partial class EditorPropertyDriver
    {
        public static void RegisterProperty(Object target, string propertyPath) { }
        public static void UnregisterProperty(Object target, string propertyPath) { }
    }

    [Serializable]
    public partial struct LocaleIdentifier : IComparable<LocaleIdentifier>, IEquatable<LocaleIdentifier>
    {
        private static readonly ConcurrentDictionary<string, CultureInfo> s_CultureCache =
            new ConcurrentDictionary<string, CultureInfo>(StringComparer.OrdinalIgnoreCase);

        [SerializeField]
        private string m_Code;

        [NonSerialized]
        private CultureInfo m_CultureInfo;

        [NonSerialized]
        private bool m_CultureResolved;

        public string Code => m_Code;

        public CultureInfo CultureInfo
        {
            get
            {
                if (m_CultureResolved)
                    return m_CultureInfo;
                if (string.IsNullOrEmpty(m_Code))
                    return null;
                return ResolveCultureInfo(m_Code);
            }
        }

        public LocaleIdentifier(CultureInfo culture)
        {
            m_Code = culture != null ? culture.Name : string.Empty;
            m_CultureInfo = culture;
            m_CultureResolved = true;
        }

        public LocaleIdentifier(string code)
        {
            m_Code = code ?? string.Empty;
            m_CultureInfo = null;
            m_CultureResolved = string.IsNullOrEmpty(m_Code);
        }

        public LocaleIdentifier(SystemLanguage systemLanguage)
        {
            m_Code = SystemLanguageToCode(systemLanguage);
            m_CultureInfo = null;
            m_CultureResolved = string.IsNullOrEmpty(m_Code);
        }

        private static CultureInfo ResolveCultureInfo(string code)
        {
            if (string.IsNullOrEmpty(code))
                return null;
            if (s_CultureCache.TryGetValue(code, out var cached))
                return cached;

            CultureInfo resolved = null;
            try
            {
                var ci = CultureInfo.GetCultureInfo(code);
                if (ci != null && !string.IsNullOrEmpty(ci.Name) && ci.LCID != 4096)
                {
                    resolved = ci;
                }
                else if (ci != null && !string.IsNullOrEmpty(ci.Name) && IsKnownBcp47Code(code))
                {
                    resolved = ci;
                }
            }
            catch (CultureNotFoundException)
            {
                resolved = null;
            }
            catch (ArgumentException)
            {
                resolved = null;
            }

            s_CultureCache[code] = resolved;
            return resolved;
        }

        private static bool IsKnownBcp47Code(string code)
        {
            // Accept standard 2-3 char language tags and standard region/script tags (e.g. zh-Hans, zh-Hant)
            // while rejecting private-use x-* custom tags.
            if (code.StartsWith("x-", StringComparison.OrdinalIgnoreCase))
                return false;
            int dash = code.IndexOf('-');
            if (dash < 0)
                return code.Length == 2 || code.Length == 3;
            return dash == 2 || dash == 3;
        }

        internal static string SystemLanguageToCode(SystemLanguage language)
        {
            switch (language)
            {
                case SystemLanguage.Afrikaans: return "af";
                case SystemLanguage.Arabic: return "ar";
                case SystemLanguage.Basque: return "eu";
                case SystemLanguage.Belarusian: return "be";
                case SystemLanguage.Bulgarian: return "bg";
                case SystemLanguage.Catalan: return "ca";
                case SystemLanguage.Chinese: return "zh";
                case SystemLanguage.ChineseSimplified: return "zh-Hans";
                case SystemLanguage.ChineseTraditional: return "zh-Hant";
                case SystemLanguage.Czech: return "cs";
                case SystemLanguage.Danish: return "da";
                case SystemLanguage.Dutch: return "nl";
                case SystemLanguage.English: return "en";
                case SystemLanguage.Estonian: return "et";
                case SystemLanguage.Faroese: return "fo";
                case SystemLanguage.Finnish: return "fi";
                case SystemLanguage.French: return "fr";
                case SystemLanguage.German: return "de";
                case SystemLanguage.Greek: return "el";
                case SystemLanguage.Hebrew: return "he";
                case SystemLanguage.Hindi: return "hi";
                case SystemLanguage.Hungarian: return "hu";
                case SystemLanguage.Icelandic: return "is";
                case SystemLanguage.Indonesian: return "id";
                case SystemLanguage.Italian: return "it";
                case SystemLanguage.Japanese: return "ja";
                case SystemLanguage.Korean: return "ko";
                case SystemLanguage.Latvian: return "lv";
                case SystemLanguage.Lithuanian: return "lt";
                case SystemLanguage.Norwegian: return "nb";
                case SystemLanguage.Polish: return "pl";
                case SystemLanguage.Portuguese: return "pt";
                case SystemLanguage.Romanian: return "ro";
                case SystemLanguage.Russian: return "ru";
                case SystemLanguage.SerboCroatian: return "sh";
                case SystemLanguage.Slovak: return "sk";
                case SystemLanguage.Slovenian: return "sl";
                case SystemLanguage.Spanish: return "es";
                case SystemLanguage.Swedish: return "sv";
                case SystemLanguage.Thai: return "th";
                case SystemLanguage.Turkish: return "tr";
                case SystemLanguage.Ukrainian: return "uk";
                case SystemLanguage.Vietnamese: return "vi";
                default: return string.Empty;
            }
        }

        public int CompareTo(LocaleIdentifier other)
        {
            var c1 = CultureInfo;
            var c2 = other.CultureInfo;
            if (c1 == null || c2 == null)
                return 1;
            return string.CompareOrdinal(c1.EnglishName, c2.EnglishName);
        }

        public bool Equals(LocaleIdentifier other)
        {
            return string.Equals(m_Code ?? string.Empty, other.m_Code ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        }

        public override bool Equals(object obj)
        {
            return obj is LocaleIdentifier other && Equals(other);
        }

        public override int GetHashCode()
        {
            return string.IsNullOrEmpty(m_Code) ? 0 : StringComparer.OrdinalIgnoreCase.GetHashCode(m_Code);
        }

        public override string ToString()
        {
            if (string.IsNullOrEmpty(m_Code))
                return string.Empty;
            var ci = CultureInfo;
            if (ci != null)
                return $"{ci.EnglishName} ({m_Code})";
            return m_Code;
        }

        public static bool operator ==(LocaleIdentifier l1, LocaleIdentifier l2) => l1.Equals(l2);
        public static bool operator !=(LocaleIdentifier l1, LocaleIdentifier l2) => !l1.Equals(l2);
        public static implicit operator LocaleIdentifier(CultureInfo culture) => new LocaleIdentifier(culture);
        public static implicit operator LocaleIdentifier(string code) => new LocaleIdentifier(code);
        public static implicit operator LocaleIdentifier(SystemLanguage systemLanguage) => new LocaleIdentifier(systemLanguage);
    }

    [Serializable]
    [UxmlObject]
    public abstract partial class LocalizedAssetBase : LocalizedReference
    {
        public abstract AsyncOperationHandle<Object> LoadAssetAsObjectAsync();
        public abstract AsyncOperationHandle<TObject> LoadAssetAsync<TObject>() where TObject : Object;
    }

    [Serializable]
    [UxmlObject]
    public partial class LocalizedAudioClip : LocalizedAsset<AudioClip>
    {
        public LocalizedAudioClip() { }
    }

    [Serializable]
    [UxmlObject]
    public partial class LocalizedFont : LocalizedAsset<Font>
    {
        public LocalizedFont() { }
    }

    [Serializable]
    [UxmlObject]
    public partial class LocalizedGameObject : LocalizedAsset<GameObject>
    {
        public LocalizedGameObject() { }
    }

    public delegate void LocalizedListChangeHandler(System.Collections.Generic.List<string> newList);

    [Serializable]
    [UxmlObject]
    public partial class LocalizedMaterial : LocalizedAsset<Material>
    {
        public LocalizedMaterial() { }
    }

    [Serializable]
    [UxmlObject]
    public partial class LocalizedMesh : LocalizedAsset<Mesh>
    {
        public LocalizedMesh() { }
    }

    [Serializable]
    [UxmlObject]
    public partial class LocalizedObject : LocalizedAsset<Object>
    {
        public LocalizedObject() { }
    }

    [Serializable]
    [UxmlObject]
    public partial class LocalizedSprite : LocalizedAsset<Sprite>
    {
        public LocalizedSprite() { }
    }

    [Serializable]
    [UxmlObject]
    public partial class LocalizedTextCoreFontAsset : LocalizedAsset<TextCore.Text.FontAsset>
    {
        public LocalizedTextCoreFontAsset() { }
    }

    [Serializable]
    [UxmlObject]
    public partial class LocalizedTexture : LocalizedAsset<Texture>
    {
        public LocalizedTexture() { }

        protected override BindingResult ApplyDataBindingValue(in BindingContext context, Texture value)
        {
            return new BindingResult(BindingStatus.Success);
        }
    }

    [Serializable]
    [UxmlObject]
    public partial class LocalizedTmpFont : LocalizedAsset<TMPro.TMP_FontAsset>
    {
        public LocalizedTmpFont() { }
    }
}
