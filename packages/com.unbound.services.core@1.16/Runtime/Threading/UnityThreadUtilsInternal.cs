using System;
using System.Threading.Tasks;

namespace Unity.Services.Core.Threading.Internal
{
    internal sealed class UnityThreadUtilsInternal : IUnityThreadUtils
    {
        public bool IsRunningOnUnityThread => UnityThreadUtils.IsRunningOnUnityThread;

        public Task PostAsync(Action action) => UnityThreadUtils.PostAsync(action);
        public Task PostAsync(Action<object> action, object state) => UnityThreadUtils.PostAsync(action, state);
        public Task<T> PostAsync<T>(Func<T> action) => UnityThreadUtils.PostAsync(action);
        public Task<T> PostAsync<T>(Func<object, T> action, object state) => UnityThreadUtils.PostAsync(action, state);

        public void Send(Action action) => UnityThreadUtils.Send(action);
        public void Send(Action<object> action, object state) => UnityThreadUtils.Send(action, state);
        public T Send<T>(Func<T> action) => UnityThreadUtils.Send(action);
        public T Send<T>(Func<object, T> action, object state) => UnityThreadUtils.Send(action, state);
    }
}
