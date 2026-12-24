// Clean-room Unbound TMP_ResourceManager & TMP_MaterialManager (MIT License)
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TMPro
{
    public partial class TMP_ResourceManager
    {
        private static TMP_Settings s_TextSettings;
        private static readonly Dictionary<int, TMP_FontAsset> s_FontAssetReferenceLookup = new Dictionary<int, TMP_FontAsset>();

        internal static TMP_Settings GetTextSettings()
        {
            if (s_TextSettings == null)
                s_TextSettings = Resources.Load<TMP_Settings>("TMP Settings");
            return s_TextSettings;
        }

        public static void AddFontAsset(TMP_FontAsset fontAsset)
        {
            if (fontAsset == null) return;
            int hash = fontAsset.hashCode;
            if (!s_FontAssetReferenceLookup.ContainsKey(hash))
                s_FontAssetReferenceLookup[hash] = fontAsset;
        }

        public static bool TryGetFontAsset(int hashcode, out TMP_FontAsset fontAsset)
        {
            return s_FontAssetReferenceLookup.TryGetValue(hashcode, out fontAsset);
        }

        public static void RemoveFontAsset(TMP_FontAsset fontAsset)
        {
            if (fontAsset == null) return;
            s_FontAssetReferenceLookup.Remove(fontAsset.hashCode);
        }

        public static void ClearFontAssetGlyphCache()
        {
            foreach (var kv in s_FontAssetReferenceLookup)
                kv.Value?.ClearFontAssetData();
        }

        internal static void RebuildFontAssetCache(int instanceID) { }

        internal static void ResetStaticsForDomainReload()
        {
            s_TextSettings = null;
            s_FontAssetReferenceLookup.Clear();
        }
    }

    public static partial class TMP_MaterialManager
    {
        private struct StencilKey : System.IEquatable<StencilKey>
        {
            public int BaseId;
            public int StencilId;
            public bool Equals(StencilKey other) => BaseId == other.BaseId && StencilId == other.StencilId;
            public override bool Equals(object obj) => obj is StencilKey other && Equals(other);
            public override int GetHashCode() => (BaseId * 397) ^ StencilId;
        }

        private sealed class StencilEntry
        {
            public StencilKey Key;
            public Material BaseMat;
            public Material StencilMat;
            public int Count;
        }

        private struct AtlasFallbackKey : System.IEquatable<AtlasFallbackKey>
        {
            public int SourceMatId;
            public int FontId;
            public int AtlasTexId;
            public int AtlasIndex;

            public bool Equals(AtlasFallbackKey other) =>
                SourceMatId == other.SourceMatId &&
                FontId == other.FontId &&
                AtlasTexId == other.AtlasTexId &&
                AtlasIndex == other.AtlasIndex;

            public override bool Equals(object obj) => obj is AtlasFallbackKey other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    int h = SourceMatId;
                    h = (h * 397) ^ FontId;
                    h = (h * 397) ^ AtlasTexId;
                    h = (h * 397) ^ AtlasIndex;
                    return h;
                }
            }
        }

        private struct AtlasFallbackEntry
        {
            public Material SourceMat;
            public TMP_FontAsset Font;
            public Texture2D AtlasTex;
            public Material FallbackMat;
        }

        private static readonly Dictionary<long, Material> s_FallbackMaterials = new Dictionary<long, Material>();
        private static readonly Dictionary<AtlasFallbackKey, AtlasFallbackEntry> s_AtlasFallbackMaterials = new Dictionary<AtlasFallbackKey, AtlasFallbackEntry>();
        private static readonly List<AtlasFallbackKey> s_DeadAtlasFallbackKeys = new List<AtlasFallbackKey>();
        private static readonly Dictionary<StencilKey, StencilEntry> s_StencilByKey = new Dictionary<StencilKey, StencilEntry>();
        private static readonly Dictionary<int, StencilEntry> s_StencilByMatId = new Dictionary<int, StencilEntry>();

        public static Material GetStencilMaterial(Material baseMaterial, int stencilID)
        {
            if (baseMaterial == null) return null;
            if (!baseMaterial.HasProperty(ShaderUtilities.ID_StencilID))
                return baseMaterial;

            var key = new StencilKey { BaseId = baseMaterial.GetInstanceID(), StencilId = stencilID };
            if (s_StencilByKey.TryGetValue(key, out var existing) && existing.StencilMat != null)
            {
                existing.Count++;
                return existing.StencilMat;
            }

            var mat = new Material(baseMaterial) { hideFlags = HideFlags.HideAndDontSave };
            mat.SetFloat(ShaderUtilities.ID_StencilID, stencilID);
            mat.SetFloat(ShaderUtilities.ID_StencilComp, 3);
            var entry = new StencilEntry { Key = key, BaseMat = baseMaterial, StencilMat = mat, Count = 1 };
            s_StencilByKey[key] = entry;
            s_StencilByMatId[mat.GetInstanceID()] = entry;
            return mat;
        }

        public static void ReleaseStencilMaterial(Material stencilMaterial)
        {
            if (stencilMaterial == null) return;
            int id = stencilMaterial.GetInstanceID();
            if (s_StencilByMatId.TryGetValue(id, out var entry))
            {
                if (--entry.Count <= 0)
                {
                    s_StencilByMatId.Remove(id);
                    s_StencilByKey.Remove(entry.Key);
                    if (entry.StencilMat != null)
                        Object.DestroyImmediate(entry.StencilMat);
                }
            }
        }

        public static Material GetBaseMaterial(Material stencilMaterial)
        {
            if (stencilMaterial != null && s_StencilByMatId.TryGetValue(stencilMaterial.GetInstanceID(), out var entry))
                return entry.BaseMat;
            return stencilMaterial;
        }
        public static Material SetStencil(Material material, int stencilID)
        {
            if (material != null && material.HasProperty(ShaderUtilities.ID_StencilID))
                material.SetFloat(ShaderUtilities.ID_StencilID, stencilID);
            return material;
        }

        public static void AddMaskingMaterial(Material baseMaterial, Material stencilMaterial, int stencilID) { }
        public static void RemoveStencilMaterial(Material stencilMaterial) => ReleaseStencilMaterial(stencilMaterial);
        public static void ReleaseBaseMaterial(Material baseMaterial) { }
        public static void ClearMaterials()
        {
            foreach (var kv in s_FallbackMaterials)
                if (kv.Value != null) Object.DestroyImmediate(kv.Value);
            s_FallbackMaterials.Clear();
            foreach (var kv in s_AtlasFallbackMaterials)
                if (kv.Value.FallbackMat != null) Object.DestroyImmediate(kv.Value.FallbackMat);
            s_AtlasFallbackMaterials.Clear();
            s_DeadAtlasFallbackKeys.Clear();
            foreach (var kv in s_StencilByMatId)
                if (kv.Value.StencilMat != null) Object.DestroyImmediate(kv.Value.StencilMat);
            s_StencilByMatId.Clear();
            s_StencilByKey.Clear();
        }

        public static int GetStencilID(GameObject obj)
        {
            if (obj == null) return 0;
            var root = MaskUtilities.FindRootSortOverrideCanvas(obj.transform);
            int depth = MaskUtilities.GetStencilDepth(obj.transform, root);
            return depth > 0 ? (1 << depth) - 1 : 0;
        }

        public static Material GetMaterialForRendering(MaskableGraphic graphic, Material baseMaterial)
        {
            if (graphic == null || baseMaterial == null) return baseMaterial;
            return baseMaterial;
        }

        public static Material GetFallbackMaterial(Material sourceMaterial, Material targetMaterial)
        {
            if (sourceMaterial == null) return targetMaterial;
            if (targetMaterial == null) return sourceMaterial;
            long key = ((long)sourceMaterial.GetInstanceID() << 32) | (uint)targetMaterial.GetInstanceID();
            if (!s_FallbackMaterials.TryGetValue(key, out var mat) || mat == null)
            {
                mat = new Material(targetMaterial) { hideFlags = HideFlags.HideAndDontSave };
                s_FallbackMaterials[key] = mat;
            }
            return mat;
        }

        public static Material GetFallbackMaterial(TMP_FontAsset fontAsset, Material sourceMaterial, int atlasIndex)
        {
            if (fontAsset == null)
                return sourceMaterial;

            Texture2D targetTex = fontAsset.GetAtlasTexture(atlasIndex);
            Material templateMat = sourceMaterial ?? fontAsset.material;
            if (templateMat == null)
                return null;

            if (targetTex == null)
                return templateMat;

            ShaderUtilities.GetShaderPropertyIDs();
            bool hasMainTex = templateMat.HasProperty(ShaderUtilities.ID_MainTex);
            if (atlasIndex == 0 && (!hasMainTex || ReferenceEquals(templateMat.GetTexture(ShaderUtilities.ID_MainTex), targetTex)))
                return templateMat;

            var key = new AtlasFallbackKey
            {
                SourceMatId = templateMat.GetInstanceID(),
                FontId = fontAsset.GetInstanceID(),
                AtlasTexId = targetTex.GetInstanceID(),
                AtlasIndex = atlasIndex
            };

            if (s_AtlasFallbackMaterials.TryGetValue(key, out AtlasFallbackEntry cached) && cached.FallbackMat != null)
                return cached.FallbackMat;

            CleanupFallbackMaterials();

            var mat = new Material(templateMat)
            {
                hideFlags = HideFlags.HideAndDontSave,
                name = templateMat.name + " (Atlas " + atlasIndex + ")"
            };
            if (hasMainTex)
                mat.SetTexture(ShaderUtilities.ID_MainTex, targetTex);
            int texW = fontAsset.atlasWidth > 0 ? fontAsset.atlasWidth : targetTex.width;
            int texH = fontAsset.atlasHeight > 0 ? fontAsset.atlasHeight : targetTex.height;
            if (texW > 0 && mat.HasProperty(ShaderUtilities.ID_TextureWidth))
                mat.SetFloat(ShaderUtilities.ID_TextureWidth, texW);
            if (texH > 0 && mat.HasProperty(ShaderUtilities.ID_TextureHeight))
                mat.SetFloat(ShaderUtilities.ID_TextureHeight, texH);
            if (fontAsset.material == null && fontAsset.atlasPadding > 0 && mat.HasProperty(ShaderUtilities.ID_GradientScale))
                mat.SetFloat(ShaderUtilities.ID_GradientScale, fontAsset.atlasPadding + 1);

            s_AtlasFallbackMaterials[key] = new AtlasFallbackEntry
            {
                SourceMat = templateMat,
                Font = fontAsset,
                AtlasTex = targetTex,
                FallbackMat = mat
            };
            return mat;
        }

        public static void AddFallbackMaterialReference(Material targetMaterial) { }
        public static void RemoveFallbackMaterialReference(Material targetMaterial) { }
        public static void CleanupFallbackMaterials()
        {
            if (s_AtlasFallbackMaterials.Count == 0)
                return;

            s_DeadAtlasFallbackKeys.Clear();
            foreach (var kv in s_AtlasFallbackMaterials)
            {
                var entry = kv.Value;
                if (entry.FallbackMat == null || entry.SourceMat == null || entry.Font == null || entry.AtlasTex == null)
                    s_DeadAtlasFallbackKeys.Add(kv.Key);
            }

            for (int i = 0; i < s_DeadAtlasFallbackKeys.Count; i++)
            {
                var k = s_DeadAtlasFallbackKeys[i];
                if (s_AtlasFallbackMaterials.TryGetValue(k, out var entry))
                {
                    if (entry.FallbackMat != null)
                    {
                        if (Application.isPlaying) Object.Destroy(entry.FallbackMat);
                        else Object.DestroyImmediate(entry.FallbackMat);
                    }
                    s_AtlasFallbackMaterials.Remove(k);
                }
            }
            s_DeadAtlasFallbackKeys.Clear();
        }

        internal static void ReleaseFallbackMaterialsForTexture(Texture2D atlasTex)
        {
            if (atlasTex == null || s_AtlasFallbackMaterials.Count == 0)
                return;

            int texId = atlasTex.GetInstanceID();
            s_DeadAtlasFallbackKeys.Clear();
            foreach (var kv in s_AtlasFallbackMaterials)
            {
                if (kv.Key.AtlasTexId == texId || ReferenceEquals(kv.Value.AtlasTex, atlasTex))
                    s_DeadAtlasFallbackKeys.Add(kv.Key);
            }

            for (int i = 0; i < s_DeadAtlasFallbackKeys.Count; i++)
            {
                var k = s_DeadAtlasFallbackKeys[i];
                if (s_AtlasFallbackMaterials.TryGetValue(k, out var entry))
                {
                    if (entry.FallbackMat != null)
                    {
                        if (Application.isPlaying) Object.Destroy(entry.FallbackMat);
                        else Object.DestroyImmediate(entry.FallbackMat);
                    }
                    s_AtlasFallbackMaterials.Remove(k);
                }
            }
            s_DeadAtlasFallbackKeys.Clear();
        }

        public static void ReleaseFallbackMaterial(Material fallbackMaterial)
        {
            if (fallbackMaterial == null)
                return;

            if (s_AtlasFallbackMaterials.Count > 0)
            {
                bool found = false;
                AtlasFallbackKey matchKey = default;
                foreach (var kv in s_AtlasFallbackMaterials)
                {
                    if (ReferenceEquals(kv.Value.FallbackMat, fallbackMaterial))
                    {
                        matchKey = kv.Key;
                        found = true;
                        break;
                    }
                }
                if (found)
                {
                    s_AtlasFallbackMaterials.Remove(matchKey);
                    if (Application.isPlaying) Object.Destroy(fallbackMaterial);
                    else Object.DestroyImmediate(fallbackMaterial);
                    return;
                }
            }

            if (s_FallbackMaterials.Count > 0)
            {
                bool found = false;
                long matchKey = 0;
                foreach (var kv in s_FallbackMaterials)
                {
                    if (ReferenceEquals(kv.Value, fallbackMaterial))
                    {
                        matchKey = kv.Key;
                        found = true;
                        break;
                    }
                }
                if (found)
                {
                    s_FallbackMaterials.Remove(matchKey);
                    if (Application.isPlaying) Object.Destroy(fallbackMaterial);
                    else Object.DestroyImmediate(fallbackMaterial);
                }
            }
        }

        public static void CopyMaterialPresetProperties(Material source, Material destination)
        {
            if (source == null || destination == null) return;
            if (source.HasProperty(ShaderUtilities.ID_FaceColor) && destination.HasProperty(ShaderUtilities.ID_FaceColor))
                destination.SetColor(ShaderUtilities.ID_FaceColor, source.GetColor(ShaderUtilities.ID_FaceColor));
        }

        internal static void ResetStaticsForDomainReload()
        {
            ClearMaterials();
        }
    }
}
