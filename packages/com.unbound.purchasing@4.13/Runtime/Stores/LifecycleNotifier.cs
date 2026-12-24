// Clean-room Unbound implementation of LifecycleNotifier (MIT License)

using System;

namespace UnityEngine.Purchasing
{
    internal class LifecycleNotifier : MonoBehaviour
    {
        public Action OnDestroyCallback;

        private void OnDestroy()
        {
            OnDestroyCallback?.Invoke();
        }
    }
}
