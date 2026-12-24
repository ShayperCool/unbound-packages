// Clean-room Unbound TMP MaterialReferenceManager (MIT License)
using System.Collections.Generic;
using UnityEngine;

namespace TMPro
{
    public partial class MaterialReferenceManager
    {
        private static MaterialReferenceManager s_Instance;

        private readonly Dictionary<int, Material> m_FontMaterialReferenceLookup = new Dictionary<int, Material>();
        private readonly Dictionary<int, TMP_FontAsset> m_FontAssetReferenceLookup = new Dictionary<int, TMP_FontAsset>();
        private readonly Dictionary<int, TMP_SpriteAsset> m_SpriteAssetReferenceLookup = new Dictionary<int, TMP_SpriteAsset>();
        private readonly Dictionary<int, TMP_ColorGradient> m_ColorGradientReferenceLookup = new Dictionary<int, TMP_ColorGradient>();

        public static MaterialReferenceManager instance => s_Instance ?? (s_Instance = new MaterialReferenceManager());

        public static void AddFontAsset(TMP_FontAsset fontAsset) => instance.AddFontAssetInternal(fontAsset);
        private void AddFontAssetInternal(TMP_FontAsset fontAsset)
        {
            if (fontAsset == null) return;
            m_FontAssetReferenceLookup[fontAsset.hashCode] = fontAsset;
        }

        public static void AddSpriteAsset(TMP_SpriteAsset spriteAsset) => instance.AddSpriteAssetInternal(spriteAsset);
        public static void AddSpriteAsset(int hashCode, TMP_SpriteAsset spriteAsset) => instance.AddSpriteAssetInternal(hashCode, spriteAsset);
        private void AddSpriteAssetInternal(TMP_SpriteAsset spriteAsset)
        {
            if (spriteAsset == null) return;
            m_SpriteAssetReferenceLookup[spriteAsset.hashCode] = spriteAsset;
        }
        private void AddSpriteAssetInternal(int hashCode, TMP_SpriteAsset spriteAsset)
        {
            if (spriteAsset == null) return;
            m_SpriteAssetReferenceLookup[hashCode] = spriteAsset;
        }

        public static void AddFontMaterial(int hashCode, Material material) => instance.AddFontMaterialInternal(hashCode, material);
        private void AddFontMaterialInternal(int hashCode, Material material)
        {
            if (material != null) m_FontMaterialReferenceLookup[hashCode] = material;
        }

        public static void AddColorGradientPreset(int hashCode, TMP_ColorGradient spriteAsset) => instance.AddColorGradientPreset_Internal(hashCode, spriteAsset);
        private void AddColorGradientPreset_Internal(int hashCode, TMP_ColorGradient spriteAsset)
        {
            if (spriteAsset != null) m_ColorGradientReferenceLookup[hashCode] = spriteAsset;
        }

        public bool Contains(TMP_FontAsset font) => font != null && m_FontAssetReferenceLookup.ContainsKey(font.hashCode);
        public bool Contains(TMP_SpriteAsset sprite) => sprite != null && m_SpriteAssetReferenceLookup.ContainsKey(sprite.hashCode);

        public static bool TryGetFontAsset(int hashCode, out TMP_FontAsset fontAsset) => instance.TryGetFontAssetInternal(hashCode, out fontAsset);
        private bool TryGetFontAssetInternal(int hashCode, out TMP_FontAsset fontAsset) => m_FontAssetReferenceLookup.TryGetValue(hashCode, out fontAsset);

        public static bool TryGetSpriteAsset(int hashCode, out TMP_SpriteAsset spriteAsset) => instance.TryGetSpriteAssetInternal(hashCode, out spriteAsset);
        private bool TryGetSpriteAssetInternal(int hashCode, out TMP_SpriteAsset spriteAsset) => m_SpriteAssetReferenceLookup.TryGetValue(hashCode, out spriteAsset);

        public static bool TryGetColorGradientPreset(int hashCode, out TMP_ColorGradient gradientPreset) => instance.TryGetColorGradientPresetInternal(hashCode, out gradientPreset);
        private bool TryGetColorGradientPresetInternal(int hashCode, out TMP_ColorGradient gradientPreset) => m_ColorGradientReferenceLookup.TryGetValue(hashCode, out gradientPreset);

        public static bool TryGetMaterial(int hashCode, out Material material) => instance.TryGetMaterialInternal(hashCode, out material);
        private bool TryGetMaterialInternal(int hashCode, out Material material) => m_FontMaterialReferenceLookup.TryGetValue(hashCode, out material);

        internal static void ResetStaticsForDomainReload()
        {
            s_Instance = null;
        }
    }
}
