// Clean-room Unbound implementation of Unity.Purchasing.Editor.Shared (MIT License)

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace Unity.Purchasing.Editor.Shared.Analytics
{
    internal interface ICommonAnalytics
    {
        [Serializable]
        internal class CommonEventPayload
        {
            public string action;
            public long duration;
            public int count;
            public string context;
            public string environment;
            public string exception;
            public string package;
            public string package_ver;
        }
    }
}

namespace Unity.Purchasing.Editor.Shared.WebApi
{
    public enum ApiErrorType
    {
        None = 0,
        Canceled = 1,
        InvalidParameters = 2,
        Network = 3,
        Http = 4,
        Deserialization = 5,
    }

    internal sealed class ApiObjectConverter : JsonConverter
    {
        public override bool CanConvert(Type objectType) => objectType == typeof(ApiObject);

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            return new ApiObject(serializer.Deserialize(reader));
        }

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            var apiObj = value as ApiObject;
            serializer.Serialize(writer, apiObj?.RawObject);
        }
    }

    [JsonConverter(typeof(ApiObjectConverter))]
    public class ApiObject
    {
        internal object RawObject { get; }

        public ApiObject(object obj)
        {
            RawObject = obj;
        }

        public string GetAsString(Formatting formatting = Formatting.None)
        {
            if (RawObject == null) return string.Empty;
            if (RawObject is string s) return s;
            return JsonConvert.SerializeObject(RawObject, formatting);
        }

        public T GetAs<T>(JsonSerializerSettings settings = null)
        {
            if (RawObject is T typed)
                return typed;
            string json = GetAsString();
            if (string.IsNullOrEmpty(json))
                return default;
            return JsonConvert.DeserializeObject<T>(json, settings);
        }
    }

    public class ApiResponse
    {
        public int StatusCode { get; internal set; }
        public string Content { get; internal set; }
        public string ErrorText { get; internal set; }
        public ApiErrorType ErrorType { get; internal set; }
        public Dictionary<string, string> Headers { get; internal set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public bool IsSuccessful => ErrorType == ApiErrorType.None && StatusCode >= 200 && StatusCode < 300;
        public string Url { get; internal set; }

        public ApiResponse() { }

        public void EnsureSuccessful()
        {
            if (!IsSuccessful)
                throw new InvalidOperationException($"API request failed ({ErrorType}, HTTP {StatusCode}): {ErrorText}");
        }

        public T GetContentAs<T>()
        {
            if (string.IsNullOrEmpty(Content))
                return default;
            return JsonConvert.DeserializeObject<T>(Content);
        }
    }

    public class ApiResponse<T> : ApiResponse
    {
        public T Data { get; internal set; }

        public ApiResponse() { }
    }

    public class ApiOperation
    {
        private readonly TaskCompletionSource<ApiResponse> m_Tcs = new TaskCompletionSource<ApiResponse>();

        public Task<ApiResponse> AsTask => m_Tcs.Task;
        public bool IsCompleted { get; protected set; }
        public ApiResponse Response { get; protected set; }
        public event Action<ApiResponse> Completed;

        internal ApiOperation() { }

        internal void Complete(ApiResponse response)
        {
            Response = response;
            IsCompleted = true;
            m_Tcs.TrySetResult(response);
            Completed?.Invoke(response);
        }

        public TaskAwaiter<ApiResponse> GetAwaiter() => AsTask.GetAwaiter();

        public IEnumerator WaitForCompletion()
        {
            while (!IsCompleted)
                yield return null;
        }
    }

    public class ApiOperation<T> : ApiOperation
    {
        private readonly TaskCompletionSource<ApiResponse<T>> m_TypedTcs = new TaskCompletionSource<ApiResponse<T>>();

        public new Task<ApiResponse<T>> AsTask => m_TypedTcs.Task;
        public new ApiResponse<T> Response => base.Response as ApiResponse<T>;
        public new event Action<ApiResponse<T>> Completed;

        internal ApiOperation() { }

        internal void Complete(ApiResponse<T> response)
        {
            base.Complete(response);
            m_TypedTcs.TrySetResult(response);
            Completed?.Invoke(response);
        }

        public new TaskAwaiter<ApiResponse<T>> GetAwaiter() => AsTask.GetAwaiter();
    }

    public class Multimap<TKey, TValue> : IDictionary<TKey, IList<TValue>>
    {
        private readonly Dictionary<TKey, IList<TValue>> m_Dictionary;

        public Multimap()
        {
            m_Dictionary = new Dictionary<TKey, IList<TValue>>();
        }

        public Multimap(IEqualityComparer<TKey> comparer)
        {
            m_Dictionary = new Dictionary<TKey, IList<TValue>>(comparer);
        }

        public IList<TValue> this[TKey key]
        {
            get => m_Dictionary[key];
            set => m_Dictionary[key] = value;
        }

        public ICollection<TKey> Keys => m_Dictionary.Keys;
        public ICollection<IList<TValue>> Values => m_Dictionary.Values;
        public int Count => m_Dictionary.Count;
        public bool IsReadOnly => false;

        public void Add(TKey key, IList<TValue> value) => m_Dictionary.Add(key, value);

        public void Add(TKey key, TValue value)
        {
            if (!m_Dictionary.TryGetValue(key, out IList<TValue> list))
            {
                list = new List<TValue>();
                m_Dictionary[key] = list;
            }
            list.Add(value);
        }

        public void Add(KeyValuePair<TKey, IList<TValue>> item) => Add(item.Key, item.Value);

        public void Add(Multimap<TKey, TValue> multimap)
        {
            if (multimap == null) return;
            foreach (var kv in multimap)
            {
                if (kv.Value == null) continue;
                for (int i = 0; i < kv.Value.Count; i++)
                    Add(kv.Key, kv.Value[i]);
            }
        }

        public void Clear() => m_Dictionary.Clear();
        public bool Contains(KeyValuePair<TKey, IList<TValue>> item) => ((ICollection<KeyValuePair<TKey, IList<TValue>>>)m_Dictionary).Contains(item);
        public bool ContainsKey(TKey key) => m_Dictionary.ContainsKey(key);
        public void CopyTo(KeyValuePair<TKey, IList<TValue>>[] array, int arrayIndex) => ((ICollection<KeyValuePair<TKey, IList<TValue>>>)m_Dictionary).CopyTo(array, arrayIndex);
        public void CopyTo(Array array, int index) => ((ICollection)m_Dictionary).CopyTo(array, index);
        public IEnumerator<KeyValuePair<TKey, IList<TValue>>> GetEnumerator() => m_Dictionary.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => m_Dictionary.GetEnumerator();
        public bool Remove(TKey key) => m_Dictionary.Remove(key);
        public bool Remove(KeyValuePair<TKey, IList<TValue>> item) => ((ICollection<KeyValuePair<TKey, IList<TValue>>>)m_Dictionary).Remove(item);
        public bool TryGetValue(TKey key, out IList<TValue> value) => m_Dictionary.TryGetValue(key, out value);
    }

    public class ApiRequestOptions
    {
        public Dictionary<string, string> PathParameters { get; set; } = new Dictionary<string, string>();
        public Multimap<string, string> QueryParameters { get; set; } = new Multimap<string, string>();
        public Multimap<string, string> HeaderParameters { get; set; } = new Multimap<string, string>();
        public Dictionary<string, string> FormParameters { get; set; } = new Dictionary<string, string>();
        public Multimap<string, Stream> FileParameters { get; set; } = new Multimap<string, Stream>();
        public object Data { get; set; }
        public string Operation { get; set; }

        public ApiRequestOptions() { }
    }

    public interface IApiConfiguration
    {
        string BasePath { get; set; }
        IDictionary<string, string> DefaultHeaders { get; set; }
        int Timeout { get; set; }
        string UserAgent { get; set; }
        string Username { get; set; }
        string Password { get; set; }
        string AccessToken { get; set; }
        IDictionary<string, string> ApiKey { get; set; }
        IDictionary<string, string> ApiKeyPrefix { get; set; }
        string DateTimeFormat { get; set; }
        string GetApiKeyWithPrefix(string apiKeyIdentifier);
    }

    public interface IApiAccessor
    {
        IApiConfiguration Configuration { get; }
        string GetBasePath();
    }

    public interface IApiClient
    {
        ApiOperation Get(string path, ApiRequestOptions options, IApiConfiguration configuration, CancellationToken cancellationToken = default);
        ApiOperation<T> Get<T>(string path, ApiRequestOptions options, IApiConfiguration configuration, CancellationToken cancellationToken = default);
        ApiOperation Post(string path, ApiRequestOptions options, IApiConfiguration configuration, CancellationToken cancellationToken = default);
        ApiOperation<T> Post<T>(string path, ApiRequestOptions options, IApiConfiguration configuration, CancellationToken cancellationToken = default);
        ApiOperation Put(string path, ApiRequestOptions options, IApiConfiguration configuration, CancellationToken cancellationToken = default);
        ApiOperation<T> Put<T>(string path, ApiRequestOptions options, IApiConfiguration configuration, CancellationToken cancellationToken = default);
        ApiOperation Delete(string path, ApiRequestOptions options, IApiConfiguration configuration, CancellationToken cancellationToken = default);
        ApiOperation<T> Delete<T>(string path, ApiRequestOptions options, IApiConfiguration configuration, CancellationToken cancellationToken = default);
        ApiOperation Head(string path, ApiRequestOptions options, IApiConfiguration configuration, CancellationToken cancellationToken = default);
        ApiOperation<T> Head<T>(string path, ApiRequestOptions options, IApiConfiguration configuration, CancellationToken cancellationToken = default);
        ApiOperation Options(string path, ApiRequestOptions options, IApiConfiguration configuration, CancellationToken cancellationToken = default);
        ApiOperation<T> Options<T>(string path, ApiRequestOptions options, IApiConfiguration configuration, CancellationToken cancellationToken = default);
        ApiOperation Patch(string path, ApiRequestOptions options, IApiConfiguration configuration, CancellationToken cancellationToken = default);
        ApiOperation<T> Patch<T>(string path, ApiRequestOptions options, IApiConfiguration configuration, CancellationToken cancellationToken = default);
    }
}
