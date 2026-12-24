// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    public static partial class MaterialQualityUtilities
    {
        public static string[] EnumNames = new[] { "Low", "Medium", "High" };
        public static string[] KeywordNames = new[] { "MATERIAL_QUALITY_LOW", "MATERIAL_QUALITY_MEDIUM", "MATERIAL_QUALITY_HIGH" };
        public static global::UnityEngine.Rendering.ShaderKeyword[] Keywords = new[]
        {
            new global::UnityEngine.Rendering.ShaderKeyword(KeywordNames[0]),
            new global::UnityEngine.Rendering.ShaderKeyword(KeywordNames[1]),
            new global::UnityEngine.Rendering.ShaderKeyword(KeywordNames[2]),
        };

        public static global::UnityEngine.Rendering.MaterialQuality FromIndex(int index)
        {
            return (global::UnityEngine.Rendering.MaterialQuality)(1 << index);
        }

        public static global::UnityEngine.Rendering.MaterialQuality GetHighestQuality(this global::UnityEngine.Rendering.MaterialQuality levels)
        {
            for (int i = Keywords.Length - 1; i >= 0; --i)
            {
                var q = FromIndex(i);
                if ((levels & q) != 0)
                    return q;
            }
            return (global::UnityEngine.Rendering.MaterialQuality)0;
        }

        public static global::UnityEngine.Rendering.MaterialQuality GetClosestQuality(this global::UnityEngine.Rendering.MaterialQuality availableLevels, global::UnityEngine.Rendering.MaterialQuality requestedLevel)
        {
            if (availableLevels == 0)
                return global::UnityEngine.Rendering.MaterialQuality.Low;
            int reqIdx = requestedLevel.ToFirstIndex();
            var chosen = (global::UnityEngine.Rendering.MaterialQuality)0;
            for (int i = reqIdx; i >= 0; --i)
            {
                var q = FromIndex(i);
                if ((availableLevels & q) != 0) { chosen = q; break; }
            }
            if (chosen != 0)
                return chosen;
            for (int i = reqIdx + 1; i < Keywords.Length; ++i)
            {
                var q = FromIndex(i);
                if ((availableLevels & q) != 0) { chosen = q; break; }
            }
            return chosen;
        }

        public static void SetGlobalShaderKeywords(this global::UnityEngine.Rendering.MaterialQuality level)
        {
            for (int i = 0; i < KeywordNames.Length; ++i)
            {
                if ((level & FromIndex(i)) != 0)
                    global::UnityEngine.Shader.EnableKeyword(KeywordNames[i]);
                else
                    global::UnityEngine.Shader.DisableKeyword(KeywordNames[i]);
            }
        }

        public static void SetGlobalShaderKeywords(this global::UnityEngine.Rendering.MaterialQuality level, global::UnityEngine.Rendering.CommandBuffer cmd)
        {
            if (cmd == null) return;
            for (int i = 0; i < KeywordNames.Length; ++i)
            {
                if ((level & FromIndex(i)) != 0)
                    cmd.EnableShaderKeyword(KeywordNames[i]);
                else
                    cmd.DisableShaderKeyword(KeywordNames[i]);
            }
        }

        public static int ToFirstIndex(this global::UnityEngine.Rendering.MaterialQuality level)
        {
            for (int i = 0; i < KeywordNames.Length; ++i)
            {
                if (((int)level & (1 << i)) != 0)
                    return i;
            }
            return -1;
        }
    }
}
