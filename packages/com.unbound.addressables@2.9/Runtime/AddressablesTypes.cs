using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.Serialization;
using System.Text;
using UnityEngine;
using UnityEngine.AddressableAssets.ResourceLocators;
using UnityEngine.ResourceManagement;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;
using UnityEngine.ResourceManagement.Util;
using UnityEngine.Serialization;

namespace UnityEngine.AddressableAssets
{
    public enum AddressablesPlatform
    {
        Unknown = 0,
        Windows = 1,
        OSX = 2,
        Linux = 3,
        PS4 = 4,
        Switch = 5,
        XboxOne = 6,
        WebGL = 7,
        iOS = 8,
        Android = 9,
        WindowsUniversal = 10
    }

    public class PlatformMappingService
    {
        public static string GetPlatformPathSubFolder()
        {
#if UNITY_EDITOR
            switch (UnityEditor.EditorUserBuildSettings.activeBuildTarget)
            {
                case UnityEditor.BuildTarget.Android:
                    return "Android";
                case UnityEditor.BuildTarget.iOS:
                    return "iOS";
                case UnityEditor.BuildTarget.WebGL:
                    return "WebGL";
                case UnityEditor.BuildTarget.StandaloneWindows:
                case UnityEditor.BuildTarget.StandaloneWindows64:
                    return "StandaloneWindows64";
                case UnityEditor.BuildTarget.StandaloneOSX:
                    return "StandaloneOSX";
                case UnityEditor.BuildTarget.StandaloneLinux64:
                    return "StandaloneLinux64";
                default:
                    var activeTarget = UnityEditor.EditorUserBuildSettings.activeBuildTarget;
                    if (activeTarget != UnityEditor.BuildTarget.NoTarget)
                        return activeTarget.ToString();
                    break;
            }
#endif
            switch (Application.platform)
            {
                case RuntimePlatform.WindowsPlayer:
                case RuntimePlatform.WindowsEditor:
                    return "StandaloneWindows64";
                case RuntimePlatform.OSXPlayer:
                case RuntimePlatform.OSXEditor:
                    return "StandaloneOSX";
                case RuntimePlatform.LinuxPlayer:
                case RuntimePlatform.LinuxEditor:
                    return "StandaloneLinux64";
                case RuntimePlatform.Android:
                    return "Android";
                case RuntimePlatform.IPhonePlayer:
                    return "iOS";
                case RuntimePlatform.WebGLPlayer:
                    return "WebGL";
                default:
                    return Application.platform.ToString();
            }
        }
    }

    public class ResourceLocatorInfo
    {
        public IResourceLocator Locator { get; private set; }
        public string LocalHash { get; private set; }
        public IResourceLocation CatalogLocation { get; private set; }

        public IResourceLocation HashLocation
        {
            get
            {
                if (CatalogLocation != null && CatalogLocation.HasDependencies && CatalogLocation.Dependencies.Count > 0)
                    return CatalogLocation.Dependencies[0];
                return null;
            }
        }

        public bool CanUpdateContent => !string.IsNullOrEmpty(LocalHash) && HashLocation != null;

        public ResourceLocatorInfo(IResourceLocator loc, string localHash, IResourceLocation remoteCatalogLocation)
        {
            Locator = loc;
            LocalHash = localHash;
            CatalogLocation = remoteCatalogLocation;
        }

        internal void UpdateContent(IResourceLocator locator, string hash, IResourceLocation loc)
        {
            Locator = locator;
            LocalHash = hash;
            CatalogLocation = loc;
        }
    }

    public class InvalidKeyException : Exception
    {
        public object Key { get; private set; }
        public Type Type { get; private set; }
        public Addressables.MergeMode? MergeMode { get; }

        public InvalidKeyException() { }

        public InvalidKeyException(object key) : this(key, typeof(object)) { }

        public InvalidKeyException(object key, Type type)
        {
            Key = key;
            Type = type;
        }

        public InvalidKeyException(object key, Type type, Addressables.MergeMode mergeMode)
        {
            Key = key;
            Type = type;
            MergeMode = mergeMode;
        }

        public InvalidKeyException(string message) : base(message) { }

        public InvalidKeyException(string message, Exception innerException) : base(message, innerException) { }

        protected InvalidKeyException(SerializationInfo message, StreamingContext context) : base(message, context) { }

        public override string Message
        {
            get
            {
                string baseMsg = base.Message;
                if (Key == null && Type == null)
                    return baseMsg;
                return $"{baseMsg}, Key={Key}, Type={Type}";
            }
        }
    }
}

namespace UnityEngine.AddressableAssets.Utility
{
    public static class AssemblyUtility
    {
        public static IEnumerable<Assembly> GetAssemblies()
        {
            return AppDomain.CurrentDomain.GetAssemblies();
        }
    }
}

namespace UnityEngine.AddressableAssets.Initialization
{
    public static class AddressablesRuntimeProperties
    {
        private static readonly Dictionary<string, string> s_CachedValues = new Dictionary<string, string>();

        public static void SetPropertyValue(string name, string val)
        {
            s_CachedValues[name] = val;
        }

        public static void ClearCachedPropertyValues()
        {
            s_CachedValues.Clear();
        }

        public static string EvaluateProperty(string name)
        {
            if (string.IsNullOrEmpty(name))
                return string.Empty;

            if (s_CachedValues.TryGetValue(name, out var cached))
                return cached;

            int lastDot = name.LastIndexOf('.');
            if (lastDot < 0)
                return name;

            string typeName = name.Substring(0, lastDot);
            string memberName = name.Substring(lastDot + 1);
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                var type = assemblies[i].GetType(typeName, false, false);
                if (type == null)
                    continue;
                var prop = type.GetProperty(memberName, BindingFlags.Static | BindingFlags.Public | BindingFlags.FlattenHierarchy);
                if (prop != null)
                {
                    object val = prop.GetValue(null, null);
                    if (val != null)
                        return val.ToString();
                }
                var field = type.GetField(memberName, BindingFlags.Static | BindingFlags.Public | BindingFlags.FlattenHierarchy);
                if (field != null)
                {
                    object val = field.GetValue(null);
                    if (val != null)
                        return val.ToString();
                }
            }
            return name;
        }

        public static string EvaluateString(string inputString)
        {
            return EvaluateString(inputString, '{', '}', EvaluateProperty);
        }

        public static string EvaluateString(string inputString, char startDelimiter, char endDelimiter, Func<string, string> varFunc)
        {
            if (string.IsNullOrEmpty(inputString))
                return string.Empty;

            var sb = new StringBuilder(inputString.Length);
            int i = 0;
            while (i < inputString.Length)
            {
                char c = inputString[i];
                if (c == startDelimiter)
                {
                    int end = inputString.IndexOf(endDelimiter, i + 1);
                    if (end > i)
                    {
                        string token = inputString.Substring(i + 1, end - i - 1);
                        string val = varFunc != null ? varFunc(token) : token;
                        sb.Append(val);
                        i = end + 1;
                        continue;
                    }
                }
                sb.Append(c);
                i++;
            }
            return sb.ToString();
        }
    }

    [Serializable]
    public class CacheInitializationData
    {
        [FormerlySerializedAs("m_compressionEnabled")]
        [SerializeField]
        private bool m_CompressionEnabled = true;

        [FormerlySerializedAs("m_cacheDirectoryOverride")]
        [SerializeField]
        private string m_CacheDirectoryOverride = "";

        [FormerlySerializedAs("m_limitCacheSize")]
        [SerializeField]
        private bool m_LimitCacheSize = false;

        [FormerlySerializedAs("m_maximumCacheSize")]
        [SerializeField]
        private long m_MaximumCacheSize = long.MaxValue;

        public bool CompressionEnabled { get => m_CompressionEnabled; set => m_CompressionEnabled = value; }
        public string CacheDirectoryOverride { get => m_CacheDirectoryOverride; set => m_CacheDirectoryOverride = value; }
        public bool LimitCacheSize { get => m_LimitCacheSize; set => m_LimitCacheSize = value; }
        public long MaximumCacheSize { get => m_MaximumCacheSize; set => m_MaximumCacheSize = value; }
    }

    [Serializable]
    public class CacheInitialization : IInitializableObject
    {
        public bool Initialize(string id, string dataStr)
        {
            if (!string.IsNullOrEmpty(dataStr))
            {
                var data = JsonUtility.FromJson<CacheInitializationData>(dataStr);
                if (data != null)
                {
                    Caching.compressionEnabled = data.CompressionEnabled;
                }
            }
            return true;
        }

        public virtual AsyncOperationHandle<bool> InitializeAsync(ResourceManager rm, string id, string data)
        {
            return rm.CreateCompletedOperation(Initialize(id, data), string.Empty);
        }
    }

    [Serializable]
    public class ResourceManagerRuntimeData
    {
        public const string kCatalogAddress = "AddressablesMainContentCatalog";
        public const string kTypeTreeDataAddress = "AddressablesTypeTreeData";

        [SerializeField]
        private string m_buildTarget;

        [FormerlySerializedAs("m_settingsHash")]
        [SerializeField]
        private string m_SettingsHash;

        [FormerlySerializedAs("m_catalogLocations")]
        [SerializeField]
        private List<ResourceLocationData> m_CatalogLocations = new List<ResourceLocationData>();

        [FormerlySerializedAs("m_logResourceManagerExceptions")]
        [SerializeField]
        private bool m_LogResourceManagerExceptions = true;

        [FormerlySerializedAs("m_extraInitializationData")]
        [SerializeField]
        private List<ObjectInitializationData> m_ExtraInitializationData = new List<ObjectInitializationData>();

        [SerializeField]
        private bool m_DisableCatalogUpdateOnStart = false;

        [SerializeField]
        private bool m_IsLocalCatalogInBundle = false;

        [SerializeField]
        private SerializedType m_CertificateHandlerType;

        [SerializeField]
        private string m_AddressablesVersion;

        [SerializeField]
        private int m_maxConcurrentWebRequests = 500;

        [SerializeField]
        private int m_CatalogRequestsTimeout = 0;

        public string BuildTarget { get => m_buildTarget; set => m_buildTarget = value; }
        public string SettingsHash { get => m_SettingsHash; set => m_SettingsHash = value; }
        public List<ResourceLocationData> CatalogLocations => m_CatalogLocations;
        public bool LogResourceManagerExceptions { get => m_LogResourceManagerExceptions; set => m_LogResourceManagerExceptions = value; }
        public List<ObjectInitializationData> InitializationObjects => m_ExtraInitializationData;
        public bool DisableCatalogUpdateOnStartup { get => m_DisableCatalogUpdateOnStart; set => m_DisableCatalogUpdateOnStart = value; }
        public bool IsLocalCatalogInBundle { get => m_IsLocalCatalogInBundle; set => m_IsLocalCatalogInBundle = value; }
        public Type CertificateHandlerType { get => m_CertificateHandlerType.Value; set => m_CertificateHandlerType.Value = value; }
        public string AddressablesVersion { get => m_AddressablesVersion; set => m_AddressablesVersion = value; }
        public int MaxConcurrentWebRequests { get => m_maxConcurrentWebRequests; set => m_maxConcurrentWebRequests = Math.Clamp(value, 1, 1024); }
        public int CatalogRequestsTimeout { get => m_CatalogRequestsTimeout; set => m_CatalogRequestsTimeout = Math.Max(0, value); }
    }
}
