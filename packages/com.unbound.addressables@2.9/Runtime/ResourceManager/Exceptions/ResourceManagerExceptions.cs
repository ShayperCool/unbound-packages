using System;
using System.Runtime.Serialization;
using UnityEngine.ResourceManagement.ResourceLocations;
using UnityEngine.ResourceManagement.Util;

namespace UnityEngine.ResourceManagement.Exceptions
{
    public class ResourceManagerException : Exception
    {
        public ResourceManagerException() { }
        public ResourceManagerException(string message) : base(message) { }
        public ResourceManagerException(string message, Exception innerException) : base(message, innerException) { }
        protected ResourceManagerException(SerializationInfo message, StreamingContext context) : base(message, context) { }

        public override string ToString()
        {
            return $"{GetType().Name} : {base.ToString()}";
        }
    }

    public class OperationException : Exception
    {
        public OperationException(string message, Exception innerException = null) : base(message, innerException) { }

        public override string ToString()
        {
            return $"{GetType().Name} : {base.ToString()}";
        }
    }

    public class ProviderException : OperationException
    {
        public IResourceLocation Location { get; }

        public ProviderException(string message, IResourceLocation location = null, Exception innerException = null)
            : base(message, innerException)
        {
            Location = location;
        }
    }

    public class RemoteProviderException : ProviderException
    {
        public UnityWebRequestResult WebRequestResult { get; }

        public RemoteProviderException(string message, IResourceLocation location = null, UnityWebRequestResult uwrResult = null, Exception innerException = null)
            : base(message, location, innerException)
        {
            WebRequestResult = uwrResult;
        }

        public override string Message => ToString();

        public override string ToString()
        {
            if (WebRequestResult != null)
                return $"{GetType().Name} : {base.Message}\n{WebRequestResult}";
            if (InnerException != null)
                return $"{GetType().Name} : {base.Message} ---> {InnerException}";
            return $"{GetType().Name} : {base.Message}";
        }
    }

    public class UnknownResourceProviderException : ResourceManagerException
    {
        public IResourceLocation Location { get; }

        public UnknownResourceProviderException() { }
        public UnknownResourceProviderException(string message) : base(message) { }
        public UnknownResourceProviderException(string message, Exception innerException) : base(message, innerException) { }
        protected UnknownResourceProviderException(SerializationInfo message, StreamingContext context) : base(message, context) { }

        public UnknownResourceProviderException(IResourceLocation location)
        {
            Location = location;
        }

        public override string Message
        {
            get
            {
                if (Location == null)
                    return base.Message;
                return $"{GetType().Name} : Unable to load from location {Location.InternalId} using provider {Location.ProviderId}.";
            }
        }

        public override string ToString() => Message;
    }
}
