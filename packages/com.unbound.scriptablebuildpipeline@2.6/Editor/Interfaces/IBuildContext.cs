using System;

namespace UnityEditor.Build.Pipeline.Interfaces
{
    public interface IContextObject
    {
    }

    public interface IBuildContext
    {
        bool ContainsContextObject(Type type);
        bool ContainsContextObject<T>() where T : IContextObject;
        IContextObject GetContextObject(Type type);
        T GetContextObject<T>() where T : IContextObject;
        void SetContextObject(Type type, IContextObject contextObject);
        void SetContextObject(IContextObject contextObject);
        void SetContextObject<T>(IContextObject contextObject) where T : IContextObject;
        bool TryGetContextObject(Type type, out IContextObject contextObject);
        bool TryGetContextObject<T>(out T contextObject) where T : IContextObject;
    }
}
