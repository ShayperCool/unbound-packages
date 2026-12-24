using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

namespace UnityEditor.ShaderGraph.Serialization
{
    [Serializable]
    public struct JsonData<T> : ISerializationCallbackReceiver where T : JsonObject
    {
        [SerializeField] private string m_Id;
        [NonSerialized] private T m_Value;

        public T value => m_Value;

        public static implicit operator T(JsonData<T> jsonRef) => jsonRef.m_Value;

        public static implicit operator JsonData<T>(T value)
        {
            return new JsonData<T>
            {
                m_Value = value,
                m_Id = value != null ? value.objectId : null,
            };
        }

        public void OnBeforeSerialize()
        {
            if (m_Value != null)
                m_Id = m_Value.objectId;
        }

        public void OnAfterDeserialize()
        {
        }

        public bool Equals(JsonData<T> other) => Equals(m_Value, other.m_Value);
        public bool Equals(T other) => Equals(m_Value, other);
        public override bool Equals(object obj)
        {
            if (obj is JsonData<T> jd) return Equals(jd);
            if (obj is T t) return Equals(t);
            return false;
        }

        public override int GetHashCode() => m_Value != null ? m_Value.GetHashCode() : 0;

        public static bool operator ==(JsonData<T> left, JsonData<T> right) => Equals(left.m_Value, right.m_Value);
        public static bool operator !=(JsonData<T> left, JsonData<T> right) => !Equals(left.m_Value, right.m_Value);
        public static bool operator ==(JsonData<T> left, T right) => Equals(left.m_Value, right);
        public static bool operator !=(JsonData<T> left, T right) => !Equals(left.m_Value, right);
        public static bool operator ==(T left, JsonData<T> right) => Equals(left, right.m_Value);
        public static bool operator !=(T left, JsonData<T> right) => !Equals(left, right.m_Value);
        public static bool operator ==(JsonData<T> left, JsonRef<T> right) => Equals(left.m_Value, right.value);
        public static bool operator !=(JsonData<T> left, JsonRef<T> right) => !Equals(left.m_Value, right.value);
        public static bool operator ==(JsonRef<T> left, JsonData<T> right) => Equals(left.value, right.m_Value);
        public static bool operator !=(JsonRef<T> left, JsonData<T> right) => !Equals(left.value, right.m_Value);
    }

    [Serializable]
    public struct JsonRef<T> : ISerializationCallbackReceiver where T : JsonObject
    {
        [SerializeField] private string m_Id;
        [NonSerialized] private T m_Value;

        public T value => m_Value;

        public static implicit operator T(JsonRef<T> jsonRef) => jsonRef.m_Value;

        public static implicit operator JsonRef<T>(T value)
        {
            return new JsonRef<T>
            {
                m_Value = value,
                m_Id = value != null ? value.objectId : null,
            };
        }

        public void OnBeforeSerialize()
        {
            if (m_Value != null)
                m_Id = m_Value.objectId;
        }

        public void OnAfterDeserialize()
        {
        }
    }

    public struct DataValueEnumerable<T> : IEnumerable<T> where T : JsonObject
    {
        private readonly List<JsonData<T>> m_List;

        public DataValueEnumerable(List<JsonData<T>> list)
        {
            m_List = list;
        }

        public Enumerator GetEnumerator()
        {
            return m_List != null
                ? new Enumerator(m_List.GetEnumerator())
                : default;
        }

        IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public void Sort(Comparison<T> comparison)
        {
            if (m_List == null || comparison == null)
                return;
            m_List.Sort((a, b) => comparison(a.value, b.value));
        }

        public struct Enumerator : IEnumerator<T>
        {
            private List<JsonData<T>>.Enumerator m_Enumerator;
            private readonly bool m_HasEnumerator;

            public Enumerator(List<JsonData<T>>.Enumerator enumerator)
            {
                m_Enumerator = enumerator;
                m_HasEnumerator = true;
            }

            public T Current => m_HasEnumerator ? m_Enumerator.Current.value : null;
            object IEnumerator.Current => Current;
            public bool MoveNext() => m_HasEnumerator && m_Enumerator.MoveNext();
            void IEnumerator.Reset() { }
            public void Dispose()
            {
                if (m_HasEnumerator)
                    m_Enumerator.Dispose();
            }
        }
    }

    public static class SerializationExtensions
    {
        public static DataValueEnumerable<T> SelectValue<T>(this List<JsonData<T>> list) where T : JsonObject
            => new DataValueEnumerable<T>(list);

        public static RefValueEnumerable<T> SelectValue<T>(this List<JsonRef<T>> list) where T : JsonObject
            => new RefValueEnumerable<T>(list);

        public static void AddRange<T>(this List<T> list, List<JsonRef<T>> enumerable) where T : JsonObject
        {
            if (list == null || enumerable == null)
                return;
            for (int i = 0; i < enumerable.Count; i++)
                list.Add(enumerable[i].value);
        }

        public static void AddRange<T>(this List<JsonRef<T>> list, IEnumerable<T> enumerable) where T : JsonObject
        {
            if (list == null || enumerable == null)
                return;
            foreach (var item in enumerable)
                list.Add(item);
        }

        public static void AddRange<T>(this List<JsonRef<T>> list, List<T> enumerable) where T : JsonObject
        {
            if (list == null || enumerable == null)
                return;
            for (int i = 0; i < enumerable.Count; i++)
                list.Add(enumerable[i]);
        }
    }

    internal static class MultiJson
    {
        private static readonly Regex s_TypeRegex = new Regex("\"m_Type\"\\s*:\\s*\"([^\"]+)\"", RegexOptions.Compiled);
        private static readonly Regex s_ObjectIdRegex = new Regex("\"m_ObjectId\"\\s*:\\s*\"([^\"]+)\"", RegexOptions.Compiled);
        private static Dictionary<string, Type> s_TypeCache;

        private static Type ResolveJsonObjectType(string typeName)
        {
            if (string.IsNullOrEmpty(typeName))
                return null;

            if (s_TypeCache == null)
            {
                s_TypeCache = new Dictionary<string, Type>(StringComparer.Ordinal);
                var assemblies = AppDomain.CurrentDomain.GetAssemblies();
                for (int a = 0; a < assemblies.Length; a++)
                {
                    Type[] types;
                    try { types = assemblies[a].GetTypes(); }
                    catch (ReflectionTypeLoadException ex) { types = ex.Types; }
                    catch { continue; }
                    if (types == null) continue;
                    for (int t = 0; t < types.Length; t++)
                    {
                        var type = types[t];
                        if (type == null || type.IsAbstract || !typeof(JsonObject).IsAssignableFrom(type))
                            continue;
                        if (!string.IsNullOrEmpty(type.FullName) && !s_TypeCache.ContainsKey(type.FullName))
                            s_TypeCache[type.FullName] = type;
                        var formerAttrs = type.GetCustomAttributes(typeof(FormerNameAttribute), false);
                        for (int f = 0; f < formerAttrs.Length; f++)
                        {
                            var fn = ((FormerNameAttribute)formerAttrs[f]).fullName;
                            if (!string.IsNullOrEmpty(fn) && !s_TypeCache.ContainsKey(fn))
                                s_TypeCache[fn] = type;
                        }
                    }
                }
            }

            s_TypeCache.TryGetValue(typeName, out var resolved);
            return resolved;
        }

        private static object BindJsonWrapper(object wrapper, Dictionary<string, JsonObject> byId)
        {
            if (wrapper == null)
                return null;
            var wrapperType = wrapper.GetType();
            if (!wrapperType.IsGenericType)
                return wrapper;
            var genDef = wrapperType.GetGenericTypeDefinition();
            if (genDef != typeof(JsonData<>) && genDef != typeof(JsonRef<>))
                return wrapper;

            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            var idField = wrapperType.GetField("m_Id", flags);
            var valField = wrapperType.GetField("m_Value", flags);
            if (idField == null || valField == null)
                return wrapper;

            var id = idField.GetValue(wrapper) as string;
            if (!string.IsNullOrEmpty(id) && byId.TryGetValue(id, out var target) && valField.FieldType.IsInstanceOfType(target))
            {
                valField.SetValue(wrapper, target);
            }
            return wrapper;
        }

        private static void BindReferences(object obj, Dictionary<string, JsonObject> byId)
        {
            if (obj == null)
                return;
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            for (var type = obj.GetType(); type != null && type != typeof(object); type = type.BaseType)
            {
                var fields = type.GetFields(flags | BindingFlags.DeclaredOnly);
                for (int i = 0; i < fields.Length; i++)
                {
                    var field = fields[i];
                    if (field.IsStatic || field.IsNotSerialized)
                        continue;
                    var ft = field.FieldType;
                    if (ft.IsGenericType)
                    {
                        var gd = ft.GetGenericTypeDefinition();
                        if (gd == typeof(JsonData<>) || gd == typeof(JsonRef<>))
                        {
                            var val = field.GetValue(obj);
                            var updated = BindJsonWrapper(val, byId);
                            field.SetValue(obj, updated);
                        }
                        else if (gd == typeof(List<>))
                        {
                            var elem = ft.GetGenericArguments()[0];
                            if (elem.IsGenericType && (elem.GetGenericTypeDefinition() == typeof(JsonData<>) || elem.GetGenericTypeDefinition() == typeof(JsonRef<>)))
                            {
                                var list = field.GetValue(obj) as IList;
                                if (list != null)
                                {
                                    for (int j = 0; j < list.Count; j++)
                                        list[j] = BindJsonWrapper(list[j], byId);
                                }
                            }
                        }
                    }
                }
            }
        }

        public static void Deserialize<T>(T root, string text, string assetPath = null, bool rewriteIds = false) where T : JsonObject
        {
            if (root == null || string.IsNullOrWhiteSpace(text))
                return;

            var objects = ShaderGraphImporter.SplitMultiJsonObjects(text);
            if (objects.Count == 0)
                return;

            var byId = new Dictionary<string, JsonObject>(StringComparer.Ordinal);
            var extras = new List<JsonObject>(objects.Count);

            JsonUtility.FromJsonOverwrite(objects[0], root);
            if (!string.IsNullOrEmpty(root.objectId))
                byId[root.objectId] = root;

            for (int i = 1; i < objects.Count; i++)
            {
                string chunk = objects[i];
                var idMatch = s_ObjectIdRegex.Match(chunk);
                var typeMatch = s_TypeRegex.Match(chunk);
                if (!idMatch.Success || !typeMatch.Success)
                    continue;
                var type = ResolveJsonObjectType(typeMatch.Groups[1].Value);
                if (type == null)
                    continue;
                try
                {
                    var instance = Activator.CreateInstance(type, nonPublic: true) as JsonObject;
                    if (instance == null)
                        continue;
                    JsonUtility.FromJsonOverwrite(chunk, instance);
                    string id = idMatch.Groups[1].Value;
                    if (!string.IsNullOrEmpty(id))
                        byId[id] = instance;
                    extras.Add(instance);
                }
                catch
                {
                }
            }

            BindReferences(root, byId);
            for (int i = 0; i < extras.Count; i++)
                BindReferences(extras[i], byId);

            if (rewriteIds)
            {
                root.OverrideObjectId(Guid.NewGuid().ToString("N"));
                for (int i = 0; i < extras.Count; i++)
                    extras[i].OverrideObjectId(Guid.NewGuid().ToString("N"));
            }
        }

        public static string Serialize(JsonObject root)
        {
            return root != null ? JsonUtility.ToJson(root, true) : string.Empty;
        }
    }
}

namespace UnityEditor.ShaderGraph
{
    [Serializable]
    public class GroupData : Serialization.JsonObject, IRectInterface
    {
        [SerializeField] private string m_Title;
        [SerializeField] private Vector2 m_Position;

        public GroupData()
        {
            m_Title = string.Empty;
        }

        public GroupData(string title, Vector2 position)
        {
            m_Title = title;
            m_Position = position;
        }

        public string title
        {
            get => m_Title;
            set => m_Title = value;
        }

        public Vector2 position
        {
            get => m_Position;
            set => m_Position = value;
        }

        Rect IRectInterface.rect
        {
            get => new Rect(m_Position, Vector2.zero);
            set => m_Position = value.position;
        }
    }

    public partial class MinimalGraphData
    {
        private static readonly Regex s_GuidRegex = new Regex("\"guid\"\\s*:\\s*\"([0-9a-fA-F]{32})\"", RegexOptions.Compiled);

        internal static string[] GatherMinimalDependenciesFromFile(string assetPath)
        {
            var collection = new AssetCollection();
            GatherMinimalDependenciesFromFile(assetPath, collection);
            var paths = new List<string>();
            foreach (var item in collection.assets)
            {
                string p = AssetDatabase.GUIDToAssetPath(item.Key.ToString());
                if (!string.IsNullOrEmpty(p))
                    paths.Add(p);
            }
            return paths.ToArray();
        }

        internal static void GatherMinimalDependenciesFromFile(string assetPath, AssetCollection assetCollection)
        {
            if (assetCollection == null || string.IsNullOrEmpty(assetPath))
                return;

            try
            {
                if (!File.Exists(assetPath))
                    return;
                string raw = File.ReadAllText(assetPath);
                var matches = s_GuidRegex.Matches(raw);
                for (int i = 0; i < matches.Count; i++)
                {
                    if (GUID.TryParse(matches[i].Groups[1].Value, out GUID depGuid))
                        assetCollection.AddAssetDependency(depGuid, AssetCollection.Flags.SourceDependency);
                }
            }
            catch
            {
            }
        }
    }
}
