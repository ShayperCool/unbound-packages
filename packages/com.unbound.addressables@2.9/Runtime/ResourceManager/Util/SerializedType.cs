using System;
using UnityEngine;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.Serialization;

namespace UnityEngine.ResourceManagement.Util
{
    public interface IInitializableObject
    {
        bool Initialize(string id, string data);
        AsyncOperationHandle<bool> InitializeAsync(ResourceManager rm, string id, string data);
    }

    public interface IObjectInitializationDataProvider
    {
        string Name { get; }
        ObjectInitializationData CreateObjectInitializationData();
    }

    public class SerializedTypeRestrictionAttribute : Attribute
    {
        public Type type;
    }

    [Serializable]
    public struct SerializedType
    {
        [FormerlySerializedAs("m_assemblyName")]
        [SerializeField]
        private string m_AssemblyName;

        [FormerlySerializedAs("m_className")]
        [SerializeField]
        private string m_ClassName;

        [NonSerialized]
        private Type m_CachedType;

        [NonSerialized]
        private bool m_ValueChanged;

        public string AssemblyName => m_AssemblyName;
        public string ClassName => m_ClassName;

        public bool ValueChanged
        {
            readonly get => m_ValueChanged;
            set => m_ValueChanged = value;
        }

        public Type Value
        {
            get
            {
                try
                {
                    if (string.IsNullOrEmpty(m_AssemblyName) || string.IsNullOrEmpty(m_ClassName))
                        return null;
                    if (m_CachedType == null)
                    {
                        m_CachedType = ResolveType(m_AssemblyName, m_ClassName);
                    }
                    return m_CachedType;
                }
                catch (Exception ex)
                {
                    if (ex.GetType() != typeof(TypeLoadException))
                        Debug.LogException(ex);
                    return null;
                }
            }
            set
            {
                if (value != null)
                {
                    m_AssemblyName = value.Assembly.FullName;
                    m_ClassName = value.FullName;
                    m_CachedType = value;
                }
                else
                {
                    m_AssemblyName = null;
                    m_ClassName = null;
                    m_CachedType = null;
                }
                m_ValueChanged = true;
            }
        }

        internal static Type ResolveType(string assemblyName, string className)
        {
            if (string.IsNullOrEmpty(className))
                return null;
            if (!string.IsNullOrEmpty(assemblyName))
            {
                var t = Type.GetType($"{className}, {assemblyName}", false);
                if (t != null)
                    return t;
                int commaIdx = assemblyName.IndexOf(',');
                if (commaIdx > 0)
                {
                    var shortName = assemblyName.Substring(0, commaIdx).Trim();
                    t = Type.GetType($"{className}, {shortName}", false);
                    if (t != null)
                        return t;
                }
            }
            var direct = Type.GetType(className, false);
            if (direct != null)
                return direct;
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                var t = assemblies[i].GetType(className, false);
                if (t != null)
                    return t;
            }
            return null;
        }

        public override string ToString()
        {
            return Value == null ? "<none>" : Value.Name;
        }
    }

    [Serializable]
    public struct ObjectInitializationData
    {
        [FormerlySerializedAs("m_id")]
        [SerializeField]
        private string m_Id;

        [FormerlySerializedAs("m_objectType")]
        [SerializeField]
        private SerializedType m_ObjectType;

        [FormerlySerializedAs("m_data")]
        [SerializeField]
        private string m_Data;

        public string Id => m_Id;
        public SerializedType ObjectType => m_ObjectType;
        public string Data => m_Data;

        public override string ToString()
        {
            return $"ObjectInitializationData: id={m_Id}, type={m_ObjectType}";
        }

        public TObject CreateInstance<TObject>(string idOverride = null)
        {
            try
            {
                var t = m_ObjectType.Value;
                if (t == null)
                    return default;
                var o = Activator.CreateInstance(t, true);
                if (o is IInitializableObject initObj)
                {
                    if (!initObj.Initialize(idOverride ?? m_Id, m_Data))
                        return default;
                }
                return (TObject)o;
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                return default;
            }
        }

        public AsyncOperationHandle GetAsyncInitHandle(ResourceManager rm, string idOverride = null)
        {
            try
            {
                var t = m_ObjectType.Value;
                if (t == null)
                    return rm.CreateCompletedOperation(true, string.Empty);
                var o = Activator.CreateInstance(t, true);
                if (o is IInitializableObject initObj)
                    return initObj.InitializeAsync(rm, idOverride ?? m_Id, m_Data);
                return rm.CreateCompletedOperation(true, string.Empty);
            }
            catch (Exception ex)
            {
                return rm.CreateCompletedOperationWithException(false, ex);
            }
        }

        public static ObjectInitializationData CreateSerializedInitializationData(Type objectType, string id = null, object dataObject = null)
        {
            var st = new SerializedType { Value = objectType };
            string data = null;
            if (dataObject != null)
            {
                data = dataObject is string s ? s : JsonUtility.ToJson(dataObject);
            }
            return new ObjectInitializationData
            {
                m_Id = string.IsNullOrEmpty(id) ? (objectType?.FullName ?? string.Empty) : id,
                m_ObjectType = st,
                m_Data = data
            };
        }

        public static ObjectInitializationData CreateSerializedInitializationData<T>(string id = null, object dataObject = null)
        {
            return CreateSerializedInitializationData(typeof(T), id, dataObject);
        }

        public Type[] GetRuntimeTypes()
        {
            var t = m_ObjectType.Value;
            return t == null ? Array.Empty<Type>() : new[] { t };
        }
    }
}
