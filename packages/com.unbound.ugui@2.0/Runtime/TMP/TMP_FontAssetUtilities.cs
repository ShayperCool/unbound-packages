// Clean-room Unbound TMP_FontAssetUtilities (MIT License)
using System.Collections.Generic;

namespace TMPro
{
    public partial class TMP_FontAssetUtilities
    {
        private static readonly TMP_FontAssetUtilities s_Instance = new TMP_FontAssetUtilities();
        private static HashSet<int> k_SearchedAssets;

        public static TMP_FontAssetUtilities instance => s_Instance;

        public static TMP_Character GetCharacterFromFontAsset(uint unicode, TMP_FontAsset sourceFontAsset, bool includeFallbacks, FontStyles fontStyle, FontWeight fontWeight, out bool isAlternativeTypeface)
        {
            isAlternativeTypeface = false;
            if (sourceFontAsset == null) return null;

            TMP_FontAsset weightFont = sourceFontAsset.GetTypefaceForWeight(fontStyle, fontWeight);
            if (weightFont != null && !ReferenceEquals(weightFont, sourceFontAsset))
            {
                if (weightFont.TryGetOrAddCharacterFast(unicode, out var altChar))
                {
                    isAlternativeTypeface = true;
                    return altChar;
                }
            }

            if (sourceFontAsset.TryGetOrAddCharacterFast(unicode, out var ch))
                return ch;

            if (includeFallbacks)
            {
                var localFallbacks = sourceFontAsset.fallbackFontAssetTable;
                var globalFallbacks = TMP_Settings.fallbackFontAssets;
                bool hasLocal = localFallbacks != null && localFallbacks.Count > 0;
                bool hasGlobal = globalFallbacks != null && globalFallbacks.Count > 0;
                if (hasLocal || hasGlobal)
                {
                    if (k_SearchedAssets == null) k_SearchedAssets = new HashSet<int>();
                    k_SearchedAssets.Clear();
                    k_SearchedAssets.Add(sourceFontAsset.instanceID);
                    if (weightFont != null)
                        k_SearchedAssets.Add(weightFont.instanceID);

                    TMP_Character found = null;
                    if (hasLocal)
                        found = SearchFallbacks(unicode, localFallbacks, fontStyle, fontWeight, out isAlternativeTypeface);
                    if (found == null && hasGlobal)
                        found = SearchFallbacks(unicode, globalFallbacks, fontStyle, fontWeight, out isAlternativeTypeface);
                    return found;
                }
            }
            return null;
        }

        private static TMP_Character SearchFallbacks(uint unicode, List<TMP_FontAsset> fallbacks, FontStyles fontStyle, FontWeight fontWeight, out bool isAlternativeTypeface)
        {
            isAlternativeTypeface = false;
            if (fallbacks == null) return null;
            for (int i = 0; i < fallbacks.Count; i++)
            {
                var fb = fallbacks[i];
                if (fb == null || !k_SearchedAssets.Add(fb.instanceID)) continue;

                TMP_FontAsset fbWeight = fb.GetTypefaceForWeight(fontStyle, fontWeight);
                if (fbWeight != null && !ReferenceEquals(fbWeight, fb) && fbWeight.TryGetOrAddCharacterFast(unicode, out var altCh))
                {
                    isAlternativeTypeface = true;
                    return altCh;
                }

                if (fb.TryGetOrAddCharacterFast(unicode, out var ch))
                    return ch;

                var nested = SearchFallbacks(unicode, fb.fallbackFontAssetTable, fontStyle, fontWeight, out isAlternativeTypeface);
                if (nested != null) return nested;
            }
            return null;
        }

        public static TMP_Character GetCharacterFromFontAssets(uint unicode, TMP_FontAsset sourceFontAsset, List<TMP_FontAsset> fontAssets, bool includeFallbacks, FontStyles fontStyle, FontWeight fontWeight, out bool isAlternativeTypeface)
        {
            isAlternativeTypeface = false;
            if (fontAssets == null || fontAssets.Count == 0) return null;
            if (k_SearchedAssets == null) k_SearchedAssets = new HashSet<int>();
            k_SearchedAssets.Clear();
            return SearchFallbacks(unicode, fontAssets, fontStyle, fontWeight, out isAlternativeTypeface);
        }

        public static TMP_SpriteCharacter GetSpriteCharacterFromSpriteAsset(uint unicode, TMP_SpriteAsset spriteAsset, bool includeFallbacks)
        {
            if (spriteAsset == null) return null;
            if (spriteAsset.spriteCharacterLookupTable != null && spriteAsset.spriteCharacterLookupTable.TryGetValue(unicode, out var ch))
                return ch;
            if (includeFallbacks && spriteAsset.fallbackSpriteAssets != null)
            {
                for (int i = 0; i < spriteAsset.fallbackSpriteAssets.Count; i++)
                {
                    var found = GetSpriteCharacterFromSpriteAsset(unicode, spriteAsset.fallbackSpriteAssets[i], true);
                    if (found != null) return found;
                }
            }
            return null;
        }
    }
}
