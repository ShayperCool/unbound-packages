// Clean-room Unbound implementation of Unity.Purchasing.TransactionVerifier (MIT License)

using System;
using System.Runtime.Serialization;
using System.Threading.Tasks;
using UnityEngine.Scripting;

namespace Purchasing.TransactionVerifier
{
    public class VerificationResponse
    {
        private readonly string m_Identifier;

        internal VerificationResponse(string identifier)
        {
            m_Identifier = identifier ?? string.Empty;
        }

        public string GetIdentifier() => m_Identifier;
    }
}

namespace UnityEngine.Purchasing.TransactionVerifier
{
    public enum Store
    {
        Apple = 0,
        Google = 1,
        Unknown = 2,
    }

    public interface ITransactionVerifier
    {
        Task<global::Purchasing.TransactionVerifier.VerificationResponse> VerifyPendingOrder(string transactionRepresentation);
    }

    [Preserve]
    public class TransactionVerifier : ITransactionVerifier
    {
        private readonly string m_StoreName;
        private readonly string m_ProjectId;
        private readonly string m_EnvironmentId;

        public TransactionVerifier(string storeName, string projectId, string environmentId)
        {
            m_StoreName = storeName ?? string.Empty;
            m_ProjectId = projectId ?? string.Empty;
            m_EnvironmentId = environmentId ?? string.Empty;
        }

        public Task<global::Purchasing.TransactionVerifier.VerificationResponse> VerifyPendingOrder(string transactionRepresentation)
        {
            return Task.FromResult(new global::Purchasing.TransactionVerifier.VerificationResponse(transactionRepresentation ?? string.Empty));
        }
    }
}

namespace UnityEngine.Purchasing.TransactionVerifier.Http
{
    [Serializable]
    internal class HttpException : Exception
    {
        [NonSerialized]
        public object Response;

        public HttpException() { }
        public HttpException(string message) : base(message) { }
        protected HttpException(SerializationInfo info, StreamingContext context) : base(info, context) { }
    }

    [Serializable]
    internal class HttpException<T> : HttpException
    {
        [NonSerialized]
        public T ActualError;

        public HttpException() { }
        public HttpException(string message) : base(message) { }
        protected HttpException(SerializationInfo info, StreamingContext context) : base(info, context) { }
    }

    [Serializable]
    internal class DeserializationException : Exception
    {
        public DeserializationException() { }
        public DeserializationException(string message) : base(message) { }
        protected DeserializationException(SerializationInfo info, StreamingContext context) : base(info, context) { }
    }

    [Serializable]
    internal class ResponseDeserializationException : Exception
    {
        [NonSerialized]
        public object response;

        public ResponseDeserializationException() { }
        public ResponseDeserializationException(string message) : base(message) { }
        protected ResponseDeserializationException(SerializationInfo info, StreamingContext context) : base(info, context) { }
    }
}
