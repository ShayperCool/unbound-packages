using System;
using System.Collections.Generic;

namespace Unity.Services.Core.Editor.Environments.Analytics
{
    [Serializable]
    internal class EnvironmentChangedParameters
    {
        public string action;
        public string component;
        public string package;
    }
}

namespace Unity.Services.Core.Environments.Client.Http
{
    internal class HttpClientResponse
    {
        public Dictionary<string, string> Headers;
        public long StatusCode;
        public bool IsHttpError;
        public bool IsNetworkError;
        public byte[] Data;
        public string ErrorMessage;
    }

    [Serializable]
    internal class DeserializationException : Exception
    {
        public DeserializationException()
        {
        }

        public DeserializationException(string message)
            : base(message)
        {
        }
    }

    [Serializable]
    internal class HttpException : Exception
    {
        [NonSerialized]
        public HttpClientResponse Response;

        public HttpException()
        {
        }

        public HttpException(HttpClientResponse response)
        {
            Response = response;
        }
    }

    [Serializable]
    internal class HttpException<T> : HttpException
    {
        [NonSerialized]
        public T ActualError;

        public HttpException()
        {
        }

        public HttpException(HttpClientResponse response, T actualError)
            : base(response)
        {
            ActualError = actualError;
        }
    }

    [Serializable]
    internal class ResponseDeserializationException : Exception
    {
        [NonSerialized]
        public HttpClientResponse response;

        public ResponseDeserializationException()
        {
        }

        public ResponseDeserializationException(HttpClientResponse httpResponse)
        {
            response = httpResponse;
        }
    }
}
