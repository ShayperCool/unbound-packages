// Clean-room Unbound implementation of Unity.Purchasing.LiveContentAdapterService (MIT License)

using System;
using System.Runtime.Serialization;

namespace UnityEngine.Purchasing.LiveContentAdapterService.Http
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
