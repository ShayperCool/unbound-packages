#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.U2D;

namespace UnityEditor.U2D.Sprites
{
    public interface ISpriteEditorDataProvider
    {
        SpriteImportMode spriteImportMode { get; }
        float pixelsPerUnit { get; }
        UnityEngine.Object targetObject { get; }
        SpriteRect[] GetSpriteRects();
        void SetSpriteRects(SpriteRect[] spriteRects);
        void Apply();
        void InitSpriteEditorDataProvider();
        T GetDataProvider<T>() where T : class;
        bool HasDataProvider(Type type);

        void RegisterDataChangeCallback(Action<ISpriteEditorDataProvider> action)
        {
        }

        void UnregisterDataChangeCallback(Action<ISpriteEditorDataProvider> action)
        {
        }
    }

    public interface ISpriteNameFileIdDataProvider
    {
        IEnumerable<SpriteNameFileIdPair> GetNameFileIdPairs();
        void SetNameFileIdPairs(IEnumerable<SpriteNameFileIdPair> nameFileIdPairs);
    }

    public interface ISpriteBoneDataProvider
    {
        List<SpriteBone> GetBones(GUID guid);
        void SetBones(GUID guid, List<SpriteBone> bones);
    }

    [Serializable]
    public struct Vertex2DMetaData
    {
        public Vector2 position;
        public BoneWeight boneWeight;
    }

    public interface ISpriteMeshDataProvider
    {
        Vertex2DMetaData[] GetVertices(GUID guid);
        void SetVertices(GUID guid, Vertex2DMetaData[] vertices);
        int[] GetIndices(GUID guid);
        void SetIndices(GUID guid, int[] indices);
        Vector2Int[] GetEdges(GUID guid);
        void SetEdges(GUID guid, Vector2Int[] edges);
    }

    public interface ISpriteOutlineDataProvider
    {
        List<Vector2[]> GetOutlines(GUID guid);
        void SetOutlines(GUID guid, List<Vector2[]> data);
        float GetTessellationDetail(GUID guid);
        void SetTessellationDetail(GUID guid, float value);
    }

    public interface ISpritePhysicsOutlineDataProvider
    {
        List<Vector2[]> GetOutlines(GUID guid);
        void SetOutlines(GUID guid, List<Vector2[]> data);
        float GetTessellationDetail(GUID guid);
        void SetTessellationDetail(GUID guid, float value);
    }

    public interface ITextureDataProvider
    {
        Texture2D texture { get; }
        Texture2D previewTexture { get; }
        void GetTextureActualWidthAndHeight(out int width, out int height);
        Texture2D GetReadableTexture2D();

        bool OverrideTextures(Texture2D mainTexture, Texture2D previewTexture, int width, int height)
        {
            return false;
        }

        void RegisterSourceTextureOverride(Action<string> action)
        {
        }

        void UnregisterSourceTextureOverride(Action<string> action)
        {
        }

        void RegisterDataChangeCallback(Action<ITextureDataProvider> action)
        {
        }

        void UnregisterDataChangeCallback(Action<ITextureDataProvider> action)
        {
        }
    }

    public interface ISecondaryTextureDataProvider
    {
        SecondarySpriteTexture[] textures { get; set; }
    }

    internal interface ISpriteCustomDataProvider
    {
        IEnumerable<string> GetKeys();
        void SetData(string key, string data);
        void RemoveData(string key);
        bool GetData(string key, out string data);
    }

    public interface ISpriteDataProviderFactory<T>
    {
        ISpriteEditorDataProvider CreateDataProvider(T obj);
    }

    [AttributeUsage(AttributeTargets.Method)]
    internal class SpriteEditorAssetPathProviderAttribute : Attribute
    {
    }

    [AttributeUsage(AttributeTargets.Method)]
    internal class SpriteObjectProviderAttribute : Attribute
    {
    }

    public class SpriteDataProviderFactories
    {
        private readonly struct FactoryInvoker
        {
            public readonly Func<UnityEngine.Object, ISpriteEditorDataProvider> invoke;

            public FactoryInvoker(Func<UnityEngine.Object, ISpriteEditorDataProvider> invoke)
            {
                this.invoke = invoke;
            }
        }

        private static Dictionary<Type, List<FactoryInvoker>> s_FactoriesByType;
        private static MethodInfo[] s_AssetPathProviders;
        private static MethodInfo[] s_SpriteObjectProviders;
        private static bool s_Initialized;

        private static readonly MethodInfo s_CreateTypedInvokerMethod =
            typeof(SpriteDataProviderFactories).GetMethod(
                nameof(CreateTypedInvoker),
                BindingFlags.NonPublic | BindingFlags.Static);

        public SpriteDataProviderFactories()
        {
        }

        public void Init()
        {
            if (s_Initialized)
                return;

            var factories = new Dictionary<Type, List<FactoryInvoker>>();
            var factoryTypes = TypeCache.GetTypesDerivedFrom(typeof(ISpriteDataProviderFactory<>));
            for (int i = 0; i < factoryTypes.Count; i++)
            {
                Type type = factoryTypes[i];
                if (type == null || type.IsAbstract || type.IsInterface || type.ContainsGenericParameters)
                    continue;

                object instance;
                try
                {
                    instance = Activator.CreateInstance(type);
                }
                catch (Exception ex)
                {
                    Debug.LogAssertion($"Failed to instantiate ISpriteDataProviderFactory '{type.FullName}': {ex.Message}");
                    continue;
                }

                if (instance == null)
                    continue;

                Type[] interfaces = type.GetInterfaces();
                for (int j = 0; j < interfaces.Length; j++)
                {
                    Type iface = interfaces[j];
                    if (!iface.IsGenericType || iface.GetGenericTypeDefinition() != typeof(ISpriteDataProviderFactory<>))
                        continue;

                    Type targetType = iface.GetGenericArguments()[0];
                    try
                    {
                        var closed = s_CreateTypedInvokerMethod.MakeGenericMethod(targetType);
                        var invoker = (Func<UnityEngine.Object, ISpriteEditorDataProvider>)closed.Invoke(null, new[] { instance });
                        if (!factories.TryGetValue(targetType, out var list))
                        {
                            list = new List<FactoryInvoker>(2);
                            factories[targetType] = list;
                        }
                        list.Add(new FactoryInvoker(invoker));
                    }
                    catch (Exception ex)
                    {
                        Debug.LogAssertion($"Failed to bind ISpriteDataProviderFactory<{targetType.Name}> on '{type.FullName}': {ex.Message}");
                    }
                }
            }

            var pathMethods = TypeCache.GetMethodsWithAttribute<SpriteEditorAssetPathProviderAttribute>();
            var validPathMethods = new List<MethodInfo>(pathMethods.Count);
            for (int i = 0; i < pathMethods.Count; i++)
            {
                MethodInfo m = pathMethods[i];
                if (m.IsStatic && m.ReturnType == typeof(string))
                {
                    ParameterInfo[] p = m.GetParameters();
                    if (p.Length == 1 && p[0].ParameterType == typeof(UnityEngine.Object))
                        validPathMethods.Add(m);
                }
            }

            var spriteObjMethods = TypeCache.GetMethodsWithAttribute<SpriteObjectProviderAttribute>();
            var validSpriteMethods = new List<MethodInfo>(spriteObjMethods.Count);
            for (int i = 0; i < spriteObjMethods.Count; i++)
            {
                MethodInfo m = spriteObjMethods[i];
                if (m.IsStatic && m.ReturnType == typeof(Sprite))
                {
                    ParameterInfo[] p = m.GetParameters();
                    if (p.Length == 1 && p[0].ParameterType == typeof(UnityEngine.Object))
                        validSpriteMethods.Add(m);
                }
            }

            s_FactoriesByType = factories;
            s_AssetPathProviders = validPathMethods.ToArray();
            s_SpriteObjectProviders = validSpriteMethods.ToArray();
            s_Initialized = true;
        }

        private static Func<UnityEngine.Object, ISpriteEditorDataProvider> CreateTypedInvoker<T>(object factoryInstance)
        {
            var typedFactory = (ISpriteDataProviderFactory<T>)factoryInstance;
            return obj => typedFactory.CreateDataProvider((T)(object)obj);
        }

        public ISpriteEditorDataProvider GetSpriteEditorDataProviderFromObject(UnityEngine.Object obj)
        {
            if (obj == null)
                return null;

            if (!s_Initialized)
                Init();

            Type objType = obj.GetType();
            if (s_FactoriesByType != null && s_FactoriesByType.TryGetValue(objType, out var list))
            {
                for (int i = 0; i < list.Count; i++)
                {
                    try
                    {
                        ISpriteEditorDataProvider provider = list[i].invoke(obj);
                        if (provider != null && !provider.Equals(null))
                            return provider;
                    }
                    catch (Exception ex)
                    {
                        Debug.LogAssertion($"ISpriteDataProviderFactory threw while creating data provider for '{objType.FullName}': {ex.Message}");
                    }
                }
            }

            if (obj is ISpriteEditorDataProvider directProvider)
                return directProvider;

            string assetPath = AssetDatabase.GetAssetPath(obj);
            if (!string.IsNullOrEmpty(assetPath))
            {
                AssetImporter importer = AssetImporter.GetAtPath(assetPath);
                if (importer is ISpriteEditorDataProvider importerProvider)
                    return importerProvider;
            }

            return null;
        }

        internal static string GetAssetPathFromObject(UnityEngine.Object obj)
        {
            if (obj == null)
                return string.Empty;

            if (!s_Initialized)
                new SpriteDataProviderFactories().Init();

            if (s_AssetPathProviders != null)
            {
                for (int i = 0; i < s_AssetPathProviders.Length; i++)
                {
                    try
                    {
                        string path = s_AssetPathProviders[i].Invoke(null, new object[] { obj }) as string;
                        if (!string.IsNullOrEmpty(path))
                            return path;
                    }
                    catch (Exception ex)
                    {
                        Debug.LogAssertion($"SpriteEditorAssetPathProvider failed: {ex.Message}");
                    }
                }
            }

            return AssetDatabase.GetAssetPath(obj);
        }

        internal static Sprite GetSpriteObjectFromObject(UnityEngine.Object obj)
        {
            if (obj == null)
                return null;

            if (!s_Initialized)
                new SpriteDataProviderFactories().Init();

            if (obj is Sprite sprite)
                return sprite;

            if (s_SpriteObjectProviders != null)
            {
                for (int i = 0; i < s_SpriteObjectProviders.Length; i++)
                {
                    try
                    {
                        Sprite resolved = s_SpriteObjectProviders[i].Invoke(null, new object[] { obj }) as Sprite;
                        if (resolved != null)
                            return resolved;
                    }
                    catch (Exception ex)
                    {
                        Debug.LogAssertion($"SpriteObjectProvider failed: {ex.Message}");
                    }
                }
            }

            if (obj is GameObject go)
            {
                var sr = go.GetComponent<SpriteRenderer>();
                if (sr != null)
                    return sr.sprite;
            }

            return null;
        }
    }
}
#endif
