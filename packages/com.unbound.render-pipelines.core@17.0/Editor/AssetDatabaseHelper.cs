// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering
{
    public static partial class AssetDatabaseHelper
    {
        public static global::System.Collections.Generic.IEnumerable<string> FindAssetPaths<T>(string extension = default) where T : global::UnityEngine.Object
        {
            var guids = global::UnityEditor.AssetDatabase.FindAssets($"t:{typeof(T).Name}");
            var paths = new global::System.Collections.Generic.List<string>();
            if (guids != null)
            {
                for (int i = 0; i < guids.Length; i++)
                {
                    var path = global::UnityEditor.AssetDatabase.GUIDToAssetPath(guids[i]);
                    if (string.IsNullOrEmpty(path)) continue;
                    if (!string.IsNullOrEmpty(extension) && !path.EndsWith(extension, global::System.StringComparison.OrdinalIgnoreCase))
                        continue;
                    paths.Add(path);
                }
            }
            return paths;
        }

        public static global::System.Collections.Generic.IEnumerable<T> FindAssets<T>(string extension = default) where T : global::UnityEngine.Object
        {
            var assets = new global::System.Collections.Generic.List<T>();
            foreach (var path in FindAssetPaths<T>(extension))
            {
                var obj = global::UnityEditor.AssetDatabase.LoadAssetAtPath<T>(path);
                if (obj != null)
                    assets.Add(obj);
            }
            return assets;
        }
    }
}
