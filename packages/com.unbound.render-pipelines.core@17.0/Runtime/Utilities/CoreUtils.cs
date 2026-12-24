// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    public static partial class CoreUtils
    {
        public const int assetCreateMenuPriority1 = 230;
        public const int assetCreateMenuPriority2 = 241;
        public const int assetCreateMenuPriority3 = 300;
        public const int editMenuPriority1 = 320;
        public const int editMenuPriority2 = 331;
        public const int editMenuPriority3 = 342;
        public const int editMenuPriority4 = 353;
        public const int gameObjectMenuPriority = 10;
        public static bool AreAnimatedMaterialsEnabled(global::UnityEngine.Camera camera) { return true; }
        public static bool ArePostProcessesEnabled(global::UnityEngine.Camera camera) { return true; }
        public static global::UnityEngine.Vector3[] CalculateViewSpaceCorners(global::UnityEngine.Matrix4x4 proj, float z)
        {
            var invProj = proj.inverse;
            var corners = new global::UnityEngine.Vector3[4];
            var clip = new global::UnityEngine.Vector4[]
            {
                new global::UnityEngine.Vector4(-1f, -1f, z, 1f),
                new global::UnityEngine.Vector4(-1f,  1f, z, 1f),
                new global::UnityEngine.Vector4( 1f,  1f, z, 1f),
                new global::UnityEngine.Vector4( 1f, -1f, z, 1f),
            };
            for (int i = 0; i < 4; i++)
            {
                var p = invProj * clip[i];
                float invW = global::System.Math.Abs(p.w) > 1e-6f ? (1f / p.w) : 1f;
                corners[i] = new global::UnityEngine.Vector3(p.x * invW, p.y * invW, p.z * invW);
            }
            return corners;
        }
        public static void ClearCubemap(global::UnityEngine.Rendering.CommandBuffer cmd, global::UnityEngine.RenderTexture renderTexture, global::UnityEngine.Color clearColor, bool clearMips = false)
        {
            if (cmd == null || renderTexture == null) return;
            int mipCount = clearMips ? renderTexture.mipmapCount : 1;
            if (mipCount < 1) mipCount = 1;
            for (int mip = 0; mip < mipCount; mip++)
            {
                for (int face = 0; face < 6; face++)
                {
                    cmd.SetRenderTarget(renderTexture, mip, (global::UnityEngine.CubemapFace)face);
                    cmd.ClearRenderTarget(false, true, clearColor);
                }
            }
        }
        public static global::UnityEngine.Mesh CreateCubeMesh(global::UnityEngine.Vector3 min, global::UnityEngine.Vector3 max)
        {
            var mesh = new global::UnityEngine.Mesh();
            mesh.vertices = new global::UnityEngine.Vector3[]
            {
                new global::UnityEngine.Vector3(min.x, min.y, min.z),
                new global::UnityEngine.Vector3(max.x, min.y, min.z),
                new global::UnityEngine.Vector3(max.x, max.y, min.z),
                new global::UnityEngine.Vector3(min.x, max.y, min.z),
                new global::UnityEngine.Vector3(min.x, max.y, max.z),
                new global::UnityEngine.Vector3(max.x, max.y, max.z),
                new global::UnityEngine.Vector3(max.x, min.y, max.z),
                new global::UnityEngine.Vector3(min.x, min.y, max.z),
            };
            mesh.triangles = new int[]
            {
                0, 2, 1, 0, 3, 2,
                2, 3, 4, 2, 4, 5,
                1, 2, 5, 1, 5, 6,
                0, 7, 4, 0, 4, 3,
                5, 4, 7, 5, 7, 6,
                0, 6, 7, 0, 1, 6,
            };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
        public static void EnsureFolderTreeInAssetFilePath(string filePath)
        {
#if UNITY_EDITOR
            if (string.IsNullOrEmpty(filePath)) return;
            string dir = global::System.IO.Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir) && !global::System.IO.Directory.Exists(dir))
                global::System.IO.Directory.CreateDirectory(dir);
#endif
        }
        public static global::System.Collections.Generic.IEnumerable<global::System.Type> GetAllAssemblyTypes()
        {
            var result = new global::System.Collections.Generic.List<global::System.Type>();
            var assemblies = global::System.AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                global::System.Type[] types;
                try { types = assemblies[i].GetTypes(); }
                catch (global::System.Reflection.ReflectionTypeLoadException e) { types = e.Types; }
                catch { continue; }
                if (types == null) continue;
                for (int j = 0; j < types.Length; j++)
                {
                    if (types[j] != null)
                        result.Add(types[j]);
                }
            }
            return result;
        }
        public static T GetLastEnumValue<T>() where T : global::System.Enum { var vals = (T[])global::System.Enum.GetValues(typeof(T)); return vals.Length > 0 ? vals[vals.Length - 1] : default; }
        public static string GetRenderTargetAutoName(int width, int height, int depth, global::UnityEngine.Experimental.Rendering.GraphicsFormat format, string name, bool mips = false, bool enableMSAA = false, global::UnityEngine.Rendering.MSAASamples msaaSamples = (global::UnityEngine.Rendering.MSAASamples)(1)) { return string.IsNullOrEmpty(name) ? $"{width}x{height}_{format}" : name; }
        public static string GetRenderTargetAutoName(int width, int height, int depth, global::UnityEngine.Experimental.Rendering.GraphicsFormat format, global::UnityEngine.Rendering.TextureDimension dim, string name, bool mips = false, bool enableMSAA = false, global::UnityEngine.Rendering.MSAASamples msaaSamples = (global::UnityEngine.Rendering.MSAASamples)(1), bool dynamicRes = false, bool dynamicResExplicit = false) { return string.IsNullOrEmpty(name) ? $"{width}x{height}_{format}" : name; }
        public static string GetRenderTargetAutoName(int width, int height, int depth, global::UnityEngine.RenderTextureFormat format, string name, bool mips = false, bool enableMSAA = false, global::UnityEngine.Rendering.MSAASamples msaaSamples = (global::UnityEngine.Rendering.MSAASamples)(1)) { return string.IsNullOrEmpty(name) ? $"{width}x{height}_{format}" : name; }
        public static string GetTextureAutoName(int width, int height, global::UnityEngine.Experimental.Rendering.GraphicsFormat format, global::UnityEngine.Rendering.TextureDimension dim = (global::UnityEngine.Rendering.TextureDimension)(0), string name = "", bool mips = false, int depth = 0) { return string.IsNullOrEmpty(name) ? $"{width}x{height}_{format}" : name; }
        public static string GetTextureAutoName(int width, int height, global::UnityEngine.TextureFormat format, global::UnityEngine.Rendering.TextureDimension dim = (global::UnityEngine.Rendering.TextureDimension)(0), string name = "", bool mips = false, int depth = 0) { return string.IsNullOrEmpty(name) ? $"{width}x{height}_{format}" : name; }
        public static int GetTextureHash(global::UnityEngine.Texture texture) { return texture != null ? texture.GetHashCode() : 0; }
        public static bool IsLightOverlapDebugEnabled(global::UnityEngine.Camera camera) { return false; }
        public static bool IsSceneFilteringEnabled() { return false; }
        public static bool IsSceneLightingDisabled(global::UnityEngine.Camera camera) { return false; }
        public static bool IsSceneViewFogEnabled(global::UnityEngine.Camera camera) { return true; }
        public static bool IsSceneViewPrefabStageContextHidden() { return false; }
        public static global::System.Collections.Generic.IEnumerable<T> LoadAllAssets<T>(string extension = "asset", bool allowSubTypes = true) where T : class
        {
            var results = new global::System.Collections.Generic.List<T>();
#if UNITY_EDITOR
            var guids = global::UnityEditor.AssetDatabase.FindAssets($"t:{typeof(T).Name}");
            if (guids != null)
            {
                for (int i = 0; i < guids.Length; i++)
                {
                    var path = global::UnityEditor.AssetDatabase.GUIDToAssetPath(guids[i]);
                    if (!string.IsNullOrEmpty(extension) && !path.EndsWith(extension, global::System.StringComparison.OrdinalIgnoreCase))
                        continue;
                    var asset = global::UnityEditor.AssetDatabase.LoadAssetAtPath<global::UnityEngine.Object>(path) as T;
                    if (asset != null && (allowSubTypes || asset.GetType() == typeof(T)))
                        results.Add(asset);
                }
            }
#endif
            return results;
        }
        public static void PopulateNullFieldsFrom<T>(T source, T target) where T : class
        {
            if (source == null || target == null) return;
            var flags = global::System.Reflection.BindingFlags.Instance | global::System.Reflection.BindingFlags.Public | global::System.Reflection.BindingFlags.NonPublic;
            for (var type = typeof(T); type != null && type != typeof(object); type = type.BaseType)
            {
                var fields = type.GetFields(flags | global::System.Reflection.BindingFlags.DeclaredOnly);
                for (int i = 0; i < fields.Length; i++)
                {
                    var f = fields[i];
                    if (f.IsInitOnly || f.FieldType.IsValueType) continue;
                    var cur = f.GetValue(target);
                    bool isNull = cur == null || (cur is global::UnityEngine.Object uo && uo == null);
                    if (isNull)
                    {
                        var srcVal = f.GetValue(source);
                        if (srcVal != null)
                            f.SetValue(target, srcVal);
                    }
                }
            }
        }
        public static partial class Priorities
        {
            public const int assetsCreateRenderingMenuPriority = 308;
            public const int assetsCreateShaderMenuPriority = 83;
            public const int editMenuPriority = 320;
            public const int gameObjectMenuPriority = 10;
            public const int srpLensFlareMenuPriority = 303;
        }
        public static partial class Sections
        {
            public const int section1 = 10000;
            public const int section2 = 20000;
            public const int section3 = 30000;
            public const int section4 = 40000;
            public const int section5 = 50000;
            public const int section6 = 60000;
            public const int section7 = 70000;
            public const int section8 = 80000;
        }
    }
}
