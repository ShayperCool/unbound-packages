// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace TMPro
{
    public partial struct MaterialReference
    {
        public global::UnityEngine.Material fallbackMaterial;
        public global::TMPro.TMP_FontAsset fontAsset;
        public int index;
        public bool isDefaultMaterial;
        public bool isFallbackMaterial;
        public global::UnityEngine.Material material;
        public float padding;
        public int referenceCount;
        public global::TMPro.TMP_SpriteAsset spriteAsset;
        public MaterialReference(int index, global::TMPro.TMP_FontAsset fontAsset, global::TMPro.TMP_SpriteAsset spriteAsset, global::UnityEngine.Material material, float padding)
        {
            this.index = index;
            this.fontAsset = fontAsset;
            this.spriteAsset = spriteAsset;
            this.material = material;
            this.isDefaultMaterial = material != null && fontAsset != null && material.GetInstanceID() == (fontAsset.material != null ? fontAsset.material.GetInstanceID() : 0);
            this.isFallbackMaterial = false;
            this.fallbackMaterial = null;
            this.padding = padding;
            this.referenceCount = 0;
        }
        public static int AddMaterialReference(global::UnityEngine.Material material, global::TMPro.TMP_FontAsset fontAsset, ref global::TMPro.MaterialReference[] materialReferences, global::System.Collections.Generic.Dictionary<int, int> materialReferenceIndexLookup)
        {
            if (material == null) return 0;
            int id = material.GetInstanceID();
            if (materialReferenceIndexLookup != null && materialReferenceIndexLookup.TryGetValue(id, out int existing))
                return existing;
            int idx = materialReferenceIndexLookup != null ? materialReferenceIndexLookup.Count : 0;
            if (materialReferences == null)
                materialReferences = new global::TMPro.MaterialReference[global::UnityEngine.Mathf.Max(4, idx + 1)];
            else if (idx >= materialReferences.Length)
                global::System.Array.Resize(ref materialReferences, global::UnityEngine.Mathf.NextPowerOfTwo(idx + 1));
            if (materialReferenceIndexLookup != null)
                materialReferenceIndexLookup[id] = idx;
            materialReferences[idx] = new global::TMPro.MaterialReference(idx, fontAsset, null, material, 0f);
            return idx;
        }
        public static int AddMaterialReference(global::UnityEngine.Material material, global::TMPro.TMP_SpriteAsset spriteAsset, ref global::TMPro.MaterialReference[] materialReferences, global::System.Collections.Generic.Dictionary<int, int> materialReferenceIndexLookup)
        {
            if (material == null) return 0;
            int id = material.GetInstanceID();
            if (materialReferenceIndexLookup != null && materialReferenceIndexLookup.TryGetValue(id, out int existing))
                return existing;
            int idx = materialReferenceIndexLookup != null ? materialReferenceIndexLookup.Count : 0;
            if (materialReferences == null)
                materialReferences = new global::TMPro.MaterialReference[global::UnityEngine.Mathf.Max(4, idx + 1)];
            else if (idx >= materialReferences.Length)
                global::System.Array.Resize(ref materialReferences, global::UnityEngine.Mathf.NextPowerOfTwo(idx + 1));
            if (materialReferenceIndexLookup != null)
                materialReferenceIndexLookup[id] = idx;
            materialReferences[idx] = new global::TMPro.MaterialReference(idx, null, spriteAsset, material, 0f);
            return idx;
        }
        public static bool Contains(global::TMPro.MaterialReference[] materialReferences, global::TMPro.TMP_FontAsset fontAsset)
        {
            if (materialReferences == null || fontAsset == null) return false;
            int id = fontAsset.GetInstanceID();
            for (int i = 0; i < materialReferences.Length; i++)
            {
                if (materialReferences[i].fontAsset != null && materialReferences[i].fontAsset.GetInstanceID() == id)
                    return true;
            }
            return false;
        }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
