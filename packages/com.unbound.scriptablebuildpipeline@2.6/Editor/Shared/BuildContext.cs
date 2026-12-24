using System;
using System.Collections.Generic;
using UnityEditor.Build.Pipeline.Interfaces;

namespace UnityEditor.Build.Pipeline
{
    public class BuildContext : IBuildContext
    {
        private readonly Dictionary<Type, IContextObject> m_ContextObjects = new Dictionary<Type, IContextObject>();

        public BuildContext()
        {
        }

        public BuildContext(params IContextObject[] buildParams)
        {
            if (buildParams == null)
                return;

            for (int i = 0; i < buildParams.Length; i++)
            {
                if (buildParams[i] != null)
                    SetContextObject(buildParams[i]);
            }
        }

        public bool ContainsContextObject(Type type)
        {
            return type != null && m_ContextObjects.ContainsKey(type);
        }

        public bool ContainsContextObject<T>() where T : IContextObject
        {
            return m_ContextObjects.ContainsKey(typeof(T));
        }

        public IContextObject GetContextObject(Type type)
        {
            if (type != null && m_ContextObjects.TryGetValue(type, out var obj))
                return obj;
            throw new Exception($"Context object of type '{type?.FullName ?? "<null>"}' was not found in BuildContext.");
        }

        public T GetContextObject<T>() where T : IContextObject
        {
            if (m_ContextObjects.TryGetValue(typeof(T), out var obj))
                return (T)obj;
            throw new Exception($"Context object of type '{typeof(T).FullName}' was not found in BuildContext.");
        }

        public bool TryGetContextObject(Type type, out IContextObject contextObject)
        {
            if (type != null && m_ContextObjects.TryGetValue(type, out contextObject))
                return true;
            contextObject = null;
            return false;
        }

        public bool TryGetContextObject<T>(out T contextObject) where T : IContextObject
        {
            if (m_ContextObjects.TryGetValue(typeof(T), out var obj))
            {
                contextObject = (T)obj;
                return true;
            }
            contextObject = default;
            return false;
        }

        public void SetContextObject(IContextObject contextObject)
        {
            if (contextObject == null)
                throw new ArgumentNullException(nameof(contextObject));

            Type concreteType = contextObject.GetType();
            m_ContextObjects[concreteType] = contextObject;

            Type[] interfaces = concreteType.GetInterfaces();
            for (int i = 0; i < interfaces.Length; i++)
            {
                Type iface = interfaces[i];
                if (iface != typeof(IContextObject) && typeof(IContextObject).IsAssignableFrom(iface))
                    m_ContextObjects[iface] = contextObject;
            }
        }

        public void SetContextObject(Type type, IContextObject contextObject)
        {
            if (contextObject == null)
                throw new ArgumentNullException(nameof(contextObject));
            if (type == null)
                throw new ArgumentNullException(nameof(type));
            if (!type.IsInterface)
                throw new InvalidOperationException($"Type '{type.FullName}' must be an interface.");
            if (!type.IsInstanceOfType(contextObject))
                throw new InvalidOperationException($"Context object of type '{contextObject.GetType().FullName}' does not implement interface '{type.FullName}'.");

            m_ContextObjects[type] = contextObject;
        }

        public void SetContextObject<T>(IContextObject contextObject) where T : IContextObject
        {
            SetContextObject(typeof(T), contextObject);
        }
    }
}
